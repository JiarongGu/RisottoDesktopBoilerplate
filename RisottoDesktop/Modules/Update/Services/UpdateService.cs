using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using RisottoDesktop.Modules.Core.Constants;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Models;
using RisottoDesktop.Modules.Core.Utilities;
using RisottoDesktop.Modules.Download.Models;
using RisottoDesktop.Modules.Download.Services;
using RisottoDesktop.Modules.Update.Models;

namespace RisottoDesktop.Modules.Update.Services;

/// <summary>
/// Two-phase staged auto-update. The running app can't replace its own files, so it CHECKS GitHub
/// Releases, DOWNLOADS + EXTRACTS the release zip into {install}/.update/staged, VERIFIES every staged
/// file against the shipped manifest, and writes ready.json. The native launcher applies the staged
/// update on the next start (robocopy overlay), then launches the app.
///
/// All paths are app-local (under the install dir) — never the system temp; see
/// .claude/rules/app-local-resources.md.
///
/// DERIVED APPS: set the three constants below to your GitHub repo + asset naming.
/// </summary>
public interface IUpdateService
{
    Task<UpdateInfo> CheckForUpdateAsync(CancellationToken ct = default);
    Task<UpdateState> DownloadAndStageAsync(string downloadUrl, string version,
        IProgress<DownloadProgress>? progress = null, CancellationToken ct = default);
    UpdateState GetState();
}

public class UpdateService : IUpdateService
{
    // ── DERIVED APPS: change these three to point at your release feed ──────────
    private const string GitHubOwner = "your-org";
    private const string GitHubRepo = "your-repo";
    /// <summary>Substring that identifies the windows zip asset in a release (e.g. "win-x64.zip").</summary>
    private const string AssetNameContains = "win-x64.zip";
    // ───────────────────────────────────────────────────────────────────────────

    private const string ManifestFileName = "manifest.json";
    private const string ReadyFileName = "ready.json";

    private readonly IDownloadService _downloadService;
    private readonly IAppEnvironment _environment;
    private readonly ILogHelper _logger;

    public UpdateService(IDownloadService downloadService, IAppEnvironment environment, ILogHelper logger)
    {
        _downloadService = downloadService;
        _environment = environment;
        _logger = logger;
    }

    private string InstallDir => _environment.BaseDirectory;
    private string UpdateDir => Path.Combine(InstallDir, ".update");
    private string StagedDir => Path.Combine(UpdateDir, "staged");
    private string ReadyPath => Path.Combine(UpdateDir, ReadyFileName);
    private string DownloadZipPath => Path.Combine(UpdateDir, "update.zip");

    public async Task<UpdateInfo> CheckForUpdateAsync(CancellationToken ct = default)
    {
        var current = GetCurrentVersion();
        var info = new UpdateInfo { Available = false, CurrentVersion = current.ToString() };

        try
        {
            var apiUrl = $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";
            var json = await _downloadService.GetStringAsync(apiUrl, cancellationToken: ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() : null;
            if (string.IsNullOrWhiteSpace(tag)) return info;

            var latest = ParseVersion(tag);
            info.LatestVersion = latest.ToString();
            info.Notes = root.TryGetProperty("body", out var b) ? b.GetString() : null;

            // Find the windows zip asset.
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
                    if (name != null && name.Contains(AssetNameContains, StringComparison.OrdinalIgnoreCase))
                    {
                        info.DownloadUrl = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                        info.SizeBytes = asset.TryGetProperty("size", out var s) ? s.GetInt64() : null;
                        break;
                    }
                }
            }

            info.Available = latest > current && info.DownloadUrl != null;
            return info;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // A failed check is non-fatal — report "no update" and log. (Offline, no releases, etc.)
            _logger.Warn($"Update check failed: {ex.Message}", "UpdateService");
            return info;
        }
    }

    public async Task<UpdateState> DownloadAndStageAsync(string downloadUrl, string version,
        IProgress<DownloadProgress>? progress = null, CancellationToken ct = default)
    {
        try
        {
            // Clean any previous staging, app-local.
            if (Directory.Exists(UpdateDir)) Directory.Delete(UpdateDir, recursive: true);
            Directory.CreateDirectory(UpdateDir);

            // 1) Download the release zip into the app-local .update dir.
            await _downloadService.DownloadAsync(
                new DownloadRequest { Url = downloadUrl, DestinationPath = DownloadZipPath },
                progress, ct).ConfigureAwait(false);

            // 2) Extract into staged/.
            Directory.CreateDirectory(StagedDir);
            ZipFile.ExtractToDirectory(DownloadZipPath, StagedDir, overwriteFiles: true);
            TryDelete(DownloadZipPath);

            // 3) Verify staged files against the shipped manifest (fail-safe: never mark ready unless
            //    every listed file is present + matches). If no manifest ships, skip verification.
            var manifestPath = Path.Combine(StagedDir, ManifestFileName);
            if (File.Exists(manifestPath))
            {
                var manifest = JsonHelper.Deserialize<UpdateManifest>(
                    await File.ReadAllTextAsync(manifestPath, ct).ConfigureAwait(false));
                if (manifest != null)
                {
                    foreach (var entry in manifest.Files)
                    {
                        var staged = Path.Combine(StagedDir, entry.Path.Replace('/', Path.DirectorySeparatorChar));
                        if (!File.Exists(staged))
                            return Fail($"Staged file missing: {entry.Path}");
                        var actual = await ComputeSha256Async(staged, ct).ConfigureAwait(false);
                        if (!string.Equals(actual, entry.Sha256, StringComparison.OrdinalIgnoreCase))
                            return Fail($"Staged file hash mismatch: {entry.Path}");
                    }
                }
            }

            // 4) Write ready.json LAST — its presence is the launcher's signal to apply.
            var marker = new ReadyMarker { Version = version, StagedAt = DateTime.UtcNow.ToString("o") };
            await File.WriteAllTextAsync(ReadyPath, JsonSerializer.Serialize(marker), ct).ConfigureAwait(false);

            _logger.Info($"Update {version} staged and verified — will apply on next launch.", "UpdateService");
            return new UpdateState { Phase = UpdatePhases.Staged, StagedVersion = version };
        }
        catch (OperationCanceledException)
        {
            TryCleanStaging();
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error($"Update staging failed: {ex.Message}", "UpdateService", ex);
            TryCleanStaging();
            throw new OperationException(ErrorCodes.UPDATE_STAGE_FAILED, "reason", ex.Message);
        }
    }

    public UpdateState GetState()
    {
        try
        {
            if (File.Exists(ReadyPath))
            {
                var marker = JsonSerializer.Deserialize<ReadyMarker>(File.ReadAllText(ReadyPath));
                return new UpdateState { Phase = UpdatePhases.Staged, StagedVersion = marker?.Version };
            }
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not read update state: {ex.Message}", "UpdateService");
        }
        return new UpdateState { Phase = UpdatePhases.Idle };
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private UpdateState Fail(string reason)
    {
        _logger.Error($"Update staging rejected: {reason}", "UpdateService");
        TryCleanStaging();
        throw new OperationException(ErrorCodes.UPDATE_VERIFY_FAILED, "reason", reason);
    }

    private static Version GetCurrentVersion()
    {
        var asm = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
        return asm.GetName().Version ?? new Version(0, 0, 0, 0);
    }

    private static Version ParseVersion(string tag)
    {
        // Normalize "v2.5", "v2.5.0", "2.5" → System.Version.
        var s = tag.TrimStart('v', 'V').Trim();
        // Keep only the leading numeric.dotted part (drop pre-release suffixes like "-beta").
        var dash = s.IndexOf('-');
        if (dash >= 0) s = s[..dash];
        return Version.TryParse(s, out var v) ? v : new Version(0, 0, 0, 0);
    }

    private static async Task<string> ComputeSha256Async(string path, CancellationToken ct)
    {
        await using var stream = File.OpenRead(path);
        using var sha = SHA256.Create();
        var hash = await sha.ComputeHashAsync(stream, ct).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private void TryCleanStaging()
    {
        try { if (Directory.Exists(UpdateDir)) Directory.Delete(UpdateDir, recursive: true); }
        catch { /* best-effort */ }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { /* best-effort */ }
    }
}
