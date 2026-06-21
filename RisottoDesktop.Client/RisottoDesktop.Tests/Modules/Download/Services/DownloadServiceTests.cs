using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Download.Models;
using RisottoDesktop.Modules.Download.Services;

namespace RisottoDesktop.Tests.Modules.Download.Services;

/// <summary>
/// Unit tests for the HTTP download primitive. Uses a stub HttpMessageHandler (via the service's
/// test constructor) to fake responses — no network. Verifies streaming-to-disk, SHA-256, integrity
/// verification, and managed-directory placement. Temp paths are test scratch only.
/// </summary>
public class DownloadServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly Mock<ILogHelper> _logger = new();
    private readonly Mock<IGlobalPathService> _paths = new();

    public DownloadServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"risotto_dl_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _paths.Setup(p => p.DownloadsDirectory).Returns(_tempDir);
    }

    /// <summary>A stub handler that returns a fixed body for any request.</summary>
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly byte[] _body;
        private readonly HttpStatusCode _status;
        public StubHandler(byte[] body, HttpStatusCode status = HttpStatusCode.OK) { _body = body; _status = status; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage(_status) { Content = new ByteArrayContent(_body) });
    }

    private DownloadService CreateSut(byte[] body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(_logger.Object, _paths.Object, new StubHandler(body, status));

    // sha256("hello world") lowercase hex
    private const string HelloWorldSha256 = "b94d27b9934d3e08a52e52d7da7dabfac484efe37a5380ee9088f7ace2efcde9";

    [Fact]
    public async Task DownloadAsync_StreamsToDisk_AndComputesSha256()
    {
        var body = System.Text.Encoding.UTF8.GetBytes("hello world");
        var sut = CreateSut(body);
        var dest = Path.Combine(_tempDir, "file.bin");

        var result = await sut.DownloadAsync(new DownloadRequest { Url = "https://example/x", DestinationPath = dest });

        File.Exists(dest).Should().BeTrue();
        (await File.ReadAllBytesAsync(dest)).Should().Equal(body);
        result.Bytes.Should().Be(body.Length);
        result.Sha256.Should().Be(HelloWorldSha256);
    }

    [Fact]
    public async Task DownloadAsync_WithMatchingExpectedHash_Succeeds()
    {
        var body = System.Text.Encoding.UTF8.GetBytes("hello world");
        var sut = CreateSut(body);
        var dest = Path.Combine(_tempDir, "verified.bin");

        var result = await sut.DownloadAsync(new DownloadRequest
        {
            Url = "https://example/x",
            DestinationPath = dest,
            ExpectedSha256 = HelloWorldSha256,
        });

        result.Sha256.Should().Be(HelloWorldSha256);
        File.Exists(dest).Should().BeTrue();
    }

    [Fact]
    public async Task DownloadAsync_WithWrongExpectedHash_ThrowsAndDeletesFile()
    {
        var body = System.Text.Encoding.UTF8.GetBytes("hello world");
        var sut = CreateSut(body);
        var dest = Path.Combine(_tempDir, "bad.bin");

        var act = () => sut.DownloadAsync(new DownloadRequest
        {
            Url = "https://example/x",
            DestinationPath = dest,
            ExpectedSha256 = "deadbeef",
        });

        var ex = await act.Should().ThrowAsync<OperationException>();
        ex.Which.Code.Should().Be("DOWNLOAD_HASH_MISMATCH");
        File.Exists(dest).Should().BeFalse(); // partial file removed
    }

    [Fact]
    public async Task DownloadAsync_OnHttpError_ThrowsDownloadFailed_AndLeavesNoFile()
    {
        var sut = CreateSut(Array.Empty<byte>(), HttpStatusCode.NotFound);
        var dest = Path.Combine(_tempDir, "missing.bin");

        var act = () => sut.DownloadAsync(new DownloadRequest { Url = "https://example/404", DestinationPath = dest });

        var ex = await act.Should().ThrowAsync<OperationException>();
        ex.Which.Code.Should().Be("DOWNLOAD_FAILED");
        File.Exists(dest).Should().BeFalse();
    }

    [Fact]
    public async Task DownloadToManagedAsync_PlacesFileInManagedDirectory()
    {
        var body = System.Text.Encoding.UTF8.GetBytes("payload");
        var sut = CreateSut(body);

        var result = await sut.DownloadToManagedAsync("https://example/x", "asset.zip");

        result.FilePath.Should().Be(Path.Combine(_tempDir, "asset.zip"));
        File.Exists(result.FilePath).Should().BeTrue();
    }

    [Fact]
    public async Task DownloadToManagedAsync_StripsPathTraversal()
    {
        var body = System.Text.Encoding.UTF8.GetBytes("payload");
        var sut = CreateSut(body);

        // A traversal attempt collapses to the bare file name inside the managed dir.
        var result = await sut.DownloadToManagedAsync("https://example/x", "..\\..\\evil.zip");

        Path.GetDirectoryName(result.FilePath).Should().Be(_tempDir);
        Path.GetFileName(result.FilePath).Should().Be("evil.zip");
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { /* best effort */ }
    }
}
