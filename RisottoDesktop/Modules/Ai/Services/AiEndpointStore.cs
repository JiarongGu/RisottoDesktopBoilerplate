using RisottoDesktop.Modules.Ai.Models;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Core.Utilities;

namespace RisottoDesktop.Modules.Ai.Services;

/// <summary>
/// Persists configured AI endpoints as JSON under data/settings (app-local). API keys are encrypted
/// at rest with Windows DPAPI (per-user) and NEVER returned to the frontend — callers get endpoints
/// with <see cref="AiEndpoint.HasApiKey"/> set, and the service fetches the decrypted key only when it
/// needs to call the provider.
/// </summary>
public interface IAiEndpointStore
{
    Task<List<AiEndpoint>> ListAsync();
    Task<AiEndpoint?> GetAsync(string id);
    Task<AiEndpoint> SaveAsync(SaveEndpointRequest request);
    Task<bool> DeleteAsync(string id);
    /// <summary>The decrypted API key for an endpoint (empty if none). For provider calls only.</summary>
    Task<string> GetApiKeyAsync(string id);
}

public class AiEndpointStore : IAiEndpointStore
{
    private const string FileName = "ai-endpoints.json";

    /// <summary>On-disk row: like AiEndpoint but holds the encrypted key (base64 of DPAPI blob).</summary>
    private class StoredEndpoint
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ProviderKind { get; set; } = AiProviderKinds.OpenAiCompatible;
        public string BaseUrl { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string? EncryptedApiKey { get; set; }
    }

    private readonly IGlobalPathService _paths;
    private readonly ISecretProtector _protector;
    private readonly ILogHelper _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public AiEndpointStore(IGlobalPathService paths, ISecretProtector protector, ILogHelper logger)
    {
        _paths = paths;
        _protector = protector;
        _logger = logger;
    }

    private string FilePath => _paths.GetGlobalSettingsFilePath(FileName);

    public async Task<List<AiEndpoint>> ListAsync()
    {
        var rows = await LoadAsync().ConfigureAwait(false);
        return rows.Select(ToPublic).ToList();
    }

    public async Task<AiEndpoint?> GetAsync(string id)
    {
        var rows = await LoadAsync().ConfigureAwait(false);
        var row = rows.FirstOrDefault(r => r.Id == id);
        return row == null ? null : ToPublic(row);
    }

    public async Task<AiEndpoint> SaveAsync(SaveEndpointRequest request)
    {
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            var rows = await LoadAsync().ConfigureAwait(false);
            var row = rows.FirstOrDefault(r => r.Id == request.Id);
            if (row == null)
            {
                row = new StoredEndpoint { Id = Guid.NewGuid().ToString() };
                rows.Add(row);
            }

            row.Name = request.Name;
            row.ProviderKind = request.ProviderKind;
            row.BaseUrl = request.BaseUrl;
            row.Model = request.Model;
            // Only replace the key when a new one is supplied (empty = keep existing).
            if (!string.IsNullOrEmpty(request.ApiKey))
                row.EncryptedApiKey = _protector.Protect(request.ApiKey);

            await SaveAllAsync(rows).ConfigureAwait(false);
            return ToPublic(row);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteAsync(string id)
    {
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            var rows = await LoadAsync().ConfigureAwait(false);
            var removed = rows.RemoveAll(r => r.Id == id) > 0;
            if (removed) await SaveAllAsync(rows).ConfigureAwait(false);
            return removed;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<string> GetApiKeyAsync(string id)
    {
        var rows = await LoadAsync().ConfigureAwait(false);
        var row = rows.FirstOrDefault(r => r.Id == id);
        if (row?.EncryptedApiKey == null) return string.Empty;
        return _protector.Unprotect(row.EncryptedApiKey);
    }

    // ── persistence ────────────────────────────────────────────────────────────

    private async Task<List<StoredEndpoint>> LoadAsync()
    {
        try
        {
            if (!File.Exists(FilePath)) return new List<StoredEndpoint>();
            var json = await File.ReadAllTextAsync(FilePath).ConfigureAwait(false);
            return JsonHelper.Deserialize<List<StoredEndpoint>>(json) ?? new List<StoredEndpoint>();
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not read AI endpoints: {ex.Message}", "AiEndpointStore");
            return new List<StoredEndpoint>();
        }
    }

    private async Task SaveAllAsync(List<StoredEndpoint> rows)
    {
        var dir = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(FilePath, JsonHelper.Serialize(rows)).ConfigureAwait(false);
    }

    private static AiEndpoint ToPublic(StoredEndpoint r) => new()
    {
        Id = r.Id,
        Name = r.Name,
        ProviderKind = r.ProviderKind,
        BaseUrl = r.BaseUrl,
        Model = r.Model,
        HasApiKey = !string.IsNullOrEmpty(r.EncryptedApiKey),
    };
}
