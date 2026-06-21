using RisottoDesktop.Modules.Ai.Models;
using RisottoDesktop.Modules.Ai.Providers;
using RisottoDesktop.Modules.Core.Constants;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Core.Helpers;

namespace RisottoDesktop.Modules.Ai.Services;

/// <summary>
/// Orchestrates AI chat: resolves the configured endpoint, selects the matching <see cref="ILlmProvider"/>,
/// streams the completion, and emits AI stream events to the frontend (delta/done/error). Endpoint CRUD
/// delegates to <see cref="IAiEndpointStore"/>.
///
/// Streaming model: SEND starts the stream on a background task and returns immediately; chunks arrive
/// as AI.STREAM_DELTA events keyed by conversationId. This keeps the IPC call snappy and lets the UI
/// render token-by-token. (Long agent/tool/embedding work can later run as durable Jobs — see Module Jobs.)
/// </summary>
public interface IAiService
{
    Task<List<AiEndpoint>> ListEndpointsAsync();
    Task<AiEndpoint> SaveEndpointAsync(SaveEndpointRequest request);
    Task<bool> DeleteEndpointAsync(string id);
    /// <summary>Start streaming a chat turn; returns once dispatched (deltas arrive via events).</summary>
    Task StartChatAsync(ChatRequest request);
}

public class AiService : IAiService
{
    private readonly IReadOnlyList<ILlmProvider> _providers;
    private readonly IAiEndpointStore _endpoints;
    private readonly IEventEmitter _eventEmitter;
    private readonly ILogHelper _logger;

    public AiService(
        IEnumerable<ILlmProvider> providers,
        IAiEndpointStore endpoints,
        IEventEmitter eventEmitter,
        ILogHelper logger)
    {
        _providers = providers.ToList();
        _endpoints = endpoints;
        _eventEmitter = eventEmitter;
        _logger = logger;
    }

    public Task<List<AiEndpoint>> ListEndpointsAsync() => _endpoints.ListAsync();
    public Task<AiEndpoint> SaveEndpointAsync(SaveEndpointRequest request) => _endpoints.SaveAsync(request);
    public Task<bool> DeleteEndpointAsync(string id) => _endpoints.DeleteAsync(id);

    public async Task StartChatAsync(ChatRequest request)
    {
        var endpoint = await _endpoints.GetAsync(request.EndpointId).ConfigureAwait(false)
                       ?? throw new OperationException(ErrorCodes.AI_ENDPOINT_NOT_FOUND, "id", request.EndpointId);

        var provider = _providers.FirstOrDefault(p =>
            string.Equals(p.ProviderKind, endpoint.ProviderKind, StringComparison.OrdinalIgnoreCase))
            ?? throw new OperationException(ErrorCodes.AI_PROVIDER_NOT_FOUND, "kind", endpoint.ProviderKind);

        var apiKey = await _endpoints.GetApiKeyAsync(endpoint.Id).ConfigureAwait(false);

        // Fire-and-forget the stream so the IPC SEND returns immediately; deltas flow as events.
        _ = Task.Run(() => StreamAsync(provider, endpoint, apiKey, request));
    }

    private async Task StreamAsync(ILlmProvider provider, AiEndpoint endpoint, string apiKey, ChatRequest request)
    {
        var convo = request.ConversationId;
        try
        {
            await foreach (var delta in provider.StreamAsync(endpoint, apiKey, request.Messages, CancellationToken.None)
                               .ConfigureAwait(false))
            {
                if (delta.Done) break;
                if (!string.IsNullOrEmpty(delta.Text))
                {
                    await _eventEmitter.EmitAsync(ModuleNames.AI, AiEvents.STREAM_DELTA,
                        new { conversationId = convo, text = delta.Text }).ConfigureAwait(false);
                }
            }
            await _eventEmitter.EmitAsync(ModuleNames.AI, AiEvents.STREAM_DONE,
                new { conversationId = convo }).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.Error($"AI stream failed: {ex.Message}", "AiService", ex);
            await _eventEmitter.EmitAsync(ModuleNames.AI, AiEvents.STREAM_ERROR,
                new { conversationId = convo, error = ex.Message }).ConfigureAwait(false);
        }
    }
}
