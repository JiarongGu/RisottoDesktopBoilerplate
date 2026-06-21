using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Utilities;

namespace RisottoDesktop.Modules.Core.Services;

/// <summary>
/// General-purpose encrypted key/value store for secrets, keyed by (scope, id). Values are encrypted
/// at rest via <see cref="ISecretProtector"/> (DPAPI) and persisted to an app-local JSON file under
/// data/settings — never %APPDATA% or the OS temp (see app-local-resources rule).
///
/// Use this instead of hand-rolling DPAPI per feature: a module that needs to stash an OAuth token, a
/// license key, etc. calls <see cref="SetAsync"/>/<see cref="GetAsync"/> with its own <c>scope</c>
/// (e.g. "github", "license"). The generic schema means new secret kinds need no new storage code.
/// </summary>
public interface ISecretStore
{
    /// <summary>Store (or replace) the secret for (scope, id). Encrypted before it touches disk.</summary>
    Task SetAsync(string scope, string id, string value);

    /// <summary>Decrypted secret for (scope, id), or null if absent.</summary>
    Task<string?> GetAsync(string scope, string id);

    /// <summary>Remove the secret for (scope, id). Returns true if one existed.</summary>
    Task<bool> DeleteAsync(string scope, string id);

    /// <summary>The ids that have a secret stored under <paramref name="scope"/>.</summary>
    Task<IReadOnlyList<string>> ListIdsAsync(string scope);
}

public sealed class SecretStore : ISecretStore
{
    private const string FileName = "secrets.json";

    private sealed class SecretRow
    {
        public string Scope { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public string ValueEnc { get; set; } = string.Empty;
        public string UpdatedAt { get; set; } = string.Empty;
    }

    private readonly IGlobalPathService _paths;
    private readonly ISecretProtector _protector;
    private readonly ILogHelper _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public SecretStore(IGlobalPathService paths, ISecretProtector protector, ILogHelper logger)
    {
        _paths = paths;
        _protector = protector;
        _logger = logger;
    }

    private string FilePath => _paths.GetGlobalSettingsFilePath(FileName);

    public async Task SetAsync(string scope, string id, string value)
    {
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            var rows = await LoadAsync().ConfigureAwait(false);
            var row = rows.FirstOrDefault(r => r.Scope == scope && r.Id == id);
            if (row == null)
            {
                row = new SecretRow { Scope = scope, Id = id };
                rows.Add(row);
            }
            row.ValueEnc = _protector.Protect(value);
            row.UpdatedAt = DateTimeOffset.UtcNow.ToString("O");
            await SaveAllAsync(rows).ConfigureAwait(false);
        }
        finally { _lock.Release(); }
    }

    public async Task<string?> GetAsync(string scope, string id)
    {
        var rows = await LoadAsync().ConfigureAwait(false);
        var row = rows.FirstOrDefault(r => r.Scope == scope && r.Id == id);
        if (row == null) return null;
        try
        {
            return _protector.Unprotect(row.ValueEnc);
        }
        catch (Exception ex)
        {
            // A secret that can't be decrypted (e.g. copied to another machine/user) is treated as
            // absent rather than crashing the caller — DPAPI is machine+user bound by design.
            _logger.Warn($"Could not decrypt secret {scope}/{id}: {ex.Message}", "SecretStore");
            return null;
        }
    }

    public async Task<bool> DeleteAsync(string scope, string id)
    {
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            var rows = await LoadAsync().ConfigureAwait(false);
            var removed = rows.RemoveAll(r => r.Scope == scope && r.Id == id) > 0;
            if (removed) await SaveAllAsync(rows).ConfigureAwait(false);
            return removed;
        }
        finally { _lock.Release(); }
    }

    public async Task<IReadOnlyList<string>> ListIdsAsync(string scope)
    {
        var rows = await LoadAsync().ConfigureAwait(false);
        return rows.Where(r => r.Scope == scope).Select(r => r.Id).ToList();
    }

    private async Task<List<SecretRow>> LoadAsync()
    {
        try
        {
            if (!File.Exists(FilePath)) return new List<SecretRow>();
            var json = await File.ReadAllTextAsync(FilePath).ConfigureAwait(false);
            return JsonHelper.Deserialize<List<SecretRow>>(json) ?? new List<SecretRow>();
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not read secrets: {ex.Message}", "SecretStore");
            return new List<SecretRow>();
        }
    }

    private async Task SaveAllAsync(List<SecretRow> rows)
    {
        var dir = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(FilePath, JsonHelper.Serialize(rows)).ConfigureAwait(false);
    }
}
