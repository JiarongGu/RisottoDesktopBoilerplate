using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Models;
using RisottoDesktop.Modules.Download.Models;
using RisottoDesktop.Modules.Download.Services;
using RisottoDesktop.Modules.Update.Models;
using RisottoDesktop.Modules.Update.Services;

namespace RisottoDesktop.Tests.Modules.Update.Services;

/// <summary>
/// Tests for the two-phase update staging. Uses a fake IDownloadService that writes a local zip
/// instead of hitting the network, and an app-local temp install dir. Verifies that a release is
/// extracted + staged and ready.json is written (the launcher's apply signal).
/// </summary>
public class UpdateServiceTests : IDisposable
{
    private readonly string _installDir;
    private readonly Mock<IAppEnvironment> _env = new();
    private readonly Mock<ILogHelper> _logger = new();

    public UpdateServiceTests()
    {
        _installDir = Path.Combine(Path.GetTempPath(), $"risotto_upd_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_installDir);
        _env.Setup(e => e.BaseDirectory).Returns(_installDir);
    }

    /// <summary>A fake download service: GetString returns canned JSON; Download writes a prebuilt zip.</summary>
    private sealed class FakeDownloadService : IDownloadService
    {
        private readonly byte[] _zipBytes;
        public FakeDownloadService(byte[] zipBytes) => _zipBytes = zipBytes;

        public Task<DownloadResult> DownloadAsync(DownloadRequest request, IProgress<DownloadProgress>? progress = null, CancellationToken ct = default)
        {
            File.WriteAllBytes(request.DestinationPath, _zipBytes);
            return Task.FromResult(new DownloadResult { FilePath = request.DestinationPath, Bytes = _zipBytes.Length, Sha256 = "x" });
        }

        public Task<string> GetStringAsync(string url, IReadOnlyDictionary<string, string>? headers = null, CancellationToken ct = default)
            => Task.FromResult("{}");

        public string ManagedDirectory => Path.GetTempPath();
        public Task<DownloadResult> DownloadToManagedAsync(string url, string fileName, IProgress<DownloadProgress>? progress = null, string? expectedSha256 = null, CancellationToken ct = default)
            => DownloadAsync(new DownloadRequest { Url = url, DestinationPath = Path.Combine(ManagedDirectory, fileName) }, progress, ct);
        public IReadOnlyList<ManagedDownloadInfo> ListManaged() => Array.Empty<ManagedDownloadInfo>();
        public DownloadCleanupResult CleanupManaged(TimeSpan? olderThan = null) => new();
    }

    private static byte[] BuildZip(params (string path, string content)[] entries)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (path, content) in entries)
            {
                var entry = zip.CreateEntry(path);
                using var w = new StreamWriter(entry.Open());
                w.Write(content);
            }
        }
        return ms.ToArray();
    }

    [Fact]
    public async Task DownloadAndStage_ExtractsAndWritesReadyMarker()
    {
        var zip = BuildZip(("RisottoDesktop.dll", "new-binary"), ("readme.txt", "hello"));
        var sut = new UpdateService(new FakeDownloadService(zip), _env.Object, _logger.Object);

        var state = await sut.DownloadAndStageAsync("https://example/release.zip", "2.5");

        state.Phase.Should().Be(UpdatePhases.Staged);
        state.StagedVersion.Should().Be("2.5");

        var stagedDll = Path.Combine(_installDir, ".update", "staged", "RisottoDesktop.dll");
        File.Exists(stagedDll).Should().BeTrue();
        File.Exists(Path.Combine(_installDir, ".update", "ready.json")).Should().BeTrue();
    }

    [Fact]
    public async Task GetState_ReportsStaged_AfterStaging()
    {
        var zip = BuildZip(("app.dll", "x"));
        var sut = new UpdateService(new FakeDownloadService(zip), _env.Object, _logger.Object);
        await sut.DownloadAndStageAsync("https://example/release.zip", "3.0");

        var state = sut.GetState();

        state.Phase.Should().Be(UpdatePhases.Staged);
        state.StagedVersion.Should().Be("3.0");
    }

    [Fact]
    public void GetState_IsIdle_WhenNothingStaged()
    {
        var sut = new UpdateService(new FakeDownloadService(Array.Empty<byte>()), _env.Object, _logger.Object);

        sut.GetState().Phase.Should().Be(UpdatePhases.Idle);
    }

    [Fact]
    public async Task DownloadAndStage_WithManifest_RejectsHashMismatch()
    {
        // Manifest claims a hash that won't match the staged file → staging must be rejected.
        var manifest = "{\"files\":[{\"path\":\"app.dll\",\"size\":1,\"sha256\":\"deadbeef\"}]}";
        var zip = BuildZip(("app.dll", "real-content"), ("manifest.json", manifest));
        var sut = new UpdateService(new FakeDownloadService(zip), _env.Object, _logger.Object);

        var act = () => sut.DownloadAndStageAsync("https://example/release.zip", "9.9");

        await act.Should().ThrowAsync<RisottoDesktop.Modules.Core.Exceptions.OperationException>();
        // Failed staging is cleaned up — no ready.json left behind.
        File.Exists(Path.Combine(_installDir, ".update", "ready.json")).Should().BeFalse();
    }

    public void Dispose()
    {
        try { Directory.Delete(_installDir, recursive: true); } catch { /* best effort */ }
    }
}
