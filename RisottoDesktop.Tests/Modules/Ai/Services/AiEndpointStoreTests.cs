using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using RisottoDesktop.Modules.Ai.Models;
using RisottoDesktop.Modules.Ai.Services;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Services;

namespace RisottoDesktop.Tests.Modules.Ai.Services;

/// <summary>
/// Tests for the AI endpoint store: CRUD + API-key encryption at rest. Uses a temp settings dir.
/// (DPAPI round-trips on Windows, which is the target platform.)
/// </summary>
public class AiEndpointStoreTests : IDisposable
{
    private readonly string _settingsDir;
    private readonly Mock<IGlobalPathService> _paths = new();
    private readonly Mock<ILogHelper> _logger = new();

    public AiEndpointStoreTests()
    {
        _settingsDir = Path.Combine(Path.GetTempPath(), $"risotto_ai_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_settingsDir);
        _paths.Setup(p => p.GetGlobalSettingsFilePath(It.IsAny<string>()))
            .Returns<string>(name => Path.Combine(_settingsDir, name));
    }

    private AiEndpointStore CreateSut() => new(_paths.Object, new DpapiSecretProtector(), _logger.Object);

    private static SaveEndpointRequest NewReq(string name = "Claude") => new()
    {
        Name = name,
        ProviderKind = AiProviderKinds.Anthropic,
        BaseUrl = "https://api.anthropic.com",
        Model = "claude-opus-4-8",
        ApiKey = "secret-key-123",
    };

    [Fact]
    public async Task Save_Then_List_ReturnsEndpoint_WithoutLeakingKey()
    {
        var sut = CreateSut();

        var saved = await sut.SaveAsync(NewReq());

        saved.Id.Should().NotBeNullOrEmpty();
        saved.HasApiKey.Should().BeTrue();

        var list = await sut.ListAsync();
        list.Should().ContainSingle();
        // The public shape never carries the key.
        list[0].GetType().GetProperty("ApiKey").Should().BeNull();
        list[0].HasApiKey.Should().BeTrue();
    }

    [Fact]
    public async Task GetApiKey_RoundTripsThroughEncryption()
    {
        var sut = CreateSut();
        var saved = await sut.SaveAsync(NewReq());

        var key = await sut.GetApiKeyAsync(saved.Id);

        key.Should().Be("secret-key-123");
        // On disk it must be encrypted, not plaintext.
        var onDisk = await File.ReadAllTextAsync(Path.Combine(_settingsDir, "ai-endpoints.json"));
        onDisk.Should().NotContain("secret-key-123");
    }

    [Fact]
    public async Task Save_WithoutKey_KeepsExistingKey()
    {
        var sut = CreateSut();
        var saved = await sut.SaveAsync(NewReq());

        // Update name only, no apiKey supplied.
        await sut.SaveAsync(new SaveEndpointRequest
        {
            Id = saved.Id,
            Name = "Renamed",
            ProviderKind = AiProviderKinds.Anthropic,
            BaseUrl = "https://api.anthropic.com",
            Model = "claude-opus-4-8",
            ApiKey = null,
        });

        (await sut.GetApiKeyAsync(saved.Id)).Should().Be("secret-key-123");
        (await sut.GetAsync(saved.Id))!.Name.Should().Be("Renamed");
    }

    [Fact]
    public async Task Delete_RemovesEndpoint()
    {
        var sut = CreateSut();
        var saved = await sut.SaveAsync(NewReq());

        (await sut.DeleteAsync(saved.Id)).Should().BeTrue();
        (await sut.ListAsync()).Should().BeEmpty();
    }

    public void Dispose()
    {
        try { Directory.Delete(_settingsDir, recursive: true); } catch { /* best effort */ }
    }
}
