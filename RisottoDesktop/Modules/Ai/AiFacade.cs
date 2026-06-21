using RisottoDesktop.Modules.Ai.Models;
using RisottoDesktop.Modules.Ai.Services;
using RisottoDesktop.Modules.Core;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Models;

namespace RisottoDesktop.Modules.Ai;

/// <summary>
/// IPC facade for the AI module. Thin: parse payload, delegate to the service. Chat streaming happens
/// via AI events (see AiEvents) — SEND just dispatches the turn.
/// IPC module: AI
/// </summary>
public interface IAiFacade : IModuleFacade
{
    Task<List<AiEndpoint>> ListEndpointsAsync();
}

public class AiFacade : BaseFacade, IAiFacade
{
    protected override string ModuleName => "AiFacade";

    private readonly IAiService _service;
    private readonly IPayloadHelper _payloadHelper;

    public AiFacade(IAiService service, IPayloadHelper payloadHelper, ILogHelper logger) : base(logger)
    {
        _service = service;
        _payloadHelper = payloadHelper;
    }

    protected override async Task<object?> RouteMessageAsync(IpcRequest request)
    {
        return request.Type switch
        {
            "LIST_ENDPOINTS" => await ListEndpointsAsync(),
            "SAVE_ENDPOINT" => await _service.SaveEndpointAsync(
                _payloadHelper.GetRequiredValue<SaveEndpointRequest>(request.Payload, "endpoint")),
            "DELETE_ENDPOINT" => await _service.DeleteEndpointAsync(
                _payloadHelper.GetRequiredValue<string>(request.Payload, "id")),
            "SEND" => await SendAsync(request),
            _ => throw new InvalidOperationException($"Unknown message type: {request.Type}")
        };
    }

    public Task<List<AiEndpoint>> ListEndpointsAsync() => _service.ListEndpointsAsync();

    private async Task<object> SendAsync(IpcRequest request)
    {
        var chat = _payloadHelper.GetRequiredValue<ChatRequest>(request.Payload, "request");
        await _service.StartChatAsync(chat).ConfigureAwait(false);
        return new { dispatched = true, conversationId = chat.ConversationId };
    }
}
