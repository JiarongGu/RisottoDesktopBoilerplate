using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Services;
using Xunit;

namespace RisottoDesktop.Tests.Modules.Core.Services;

/// <summary>
/// Tests the general (scope,id)->secret store with real DPAPI encryption (Windows target).
/// </summary>
public class SecretStoreTests : IDisposable
{
    private readonly string _settingsDir;
    private readonly Mock<IGlobalPathService> _paths = new();
    private readonly Mock<ILogHelper> _logger = new();

    public SecretStoreTests()
    {
        _settingsDir = Path.Combine(Path.GetTempPath(), $"risotto_secrets_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_settingsDir);
        _paths.Setup(p => p.GetGlobalSettingsFilePath(It.IsAny<string>()))
            .Returns<string>(name => Path.Combine(_settingsDir, name));
    }

    private SecretStore CreateSut() => new(_paths.Object, new DpapiSecretProtector(), _logger.Object);

    [Fact]
    public async Task Set_Then_Get_RoundTrips()
    {
        var sut = CreateSut();
        await sut.SetAsync("github", "token", "ghp_abc123");

        (await sut.GetAsync("github", "token")).Should().Be("ghp_abc123");
    }

    [Fact]
    public async Task Value_Is_Encrypted_On_Disk()
    {
        var sut = CreateSut();
        await sut.SetAsync("svc", "key", "plaintext-secret");

        var onDisk = await File.ReadAllTextAsync(Path.Combine(_settingsDir, "secrets.json"));
        onDisk.Should().NotContain("plaintext-secret");
    }

    [Fact]
    public async Task Scopes_Are_Isolated()
    {
        var sut = CreateSut();
        await sut.SetAsync("a", "id", "one");
        await sut.SetAsync("b", "id", "two");

        (await sut.GetAsync("a", "id")).Should().Be("one");
        (await sut.GetAsync("b", "id")).Should().Be("two");
    }

    [Fact]
    public async Task Set_Replaces_Existing()
    {
        var sut = CreateSut();
        await sut.SetAsync("s", "id", "v1");
        await sut.SetAsync("s", "id", "v2");

        (await sut.GetAsync("s", "id")).Should().Be("v2");
        (await sut.ListIdsAsync("s")).Should().ContainSingle();
    }

    [Fact]
    public async Task Delete_Removes_Secret()
    {
        var sut = CreateSut();
        await sut.SetAsync("s", "id", "v");

        (await sut.DeleteAsync("s", "id")).Should().BeTrue();
        (await sut.GetAsync("s", "id")).Should().BeNull();
        (await sut.DeleteAsync("s", "id")).Should().BeFalse();
    }

    [Fact]
    public async Task ListIds_ReturnsScopedIds()
    {
        var sut = CreateSut();
        await sut.SetAsync("s", "a", "1");
        await sut.SetAsync("s", "b", "2");
        await sut.SetAsync("other", "c", "3");

        (await sut.ListIdsAsync("s")).Should().BeEquivalentTo(new[] { "a", "b" });
    }

    [Fact]
    public async Task Get_Missing_ReturnsNull()
    {
        (await CreateSut().GetAsync("nope", "nope")).Should().BeNull();
    }

    public void Dispose()
    {
        try { Directory.Delete(_settingsDir, recursive: true); } catch { /* best effort */ }
    }
}
