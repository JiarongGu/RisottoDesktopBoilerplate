namespace RisottoDesktop.Modules.Ai;

/// <summary>Event types emitted by the AI module on the EventBus (streamed to the frontend).</summary>
public static class AiEvents
{
    /// <summary>A streamed text delta; payload <c>{ conversationId, text }</c>.</summary>
    public const string STREAM_DELTA = "STREAM_DELTA";

    /// <summary>The stream finished; payload <c>{ conversationId }</c>.</summary>
    public const string STREAM_DONE = "STREAM_DONE";

    /// <summary>The stream failed; payload <c>{ conversationId, error }</c>.</summary>
    public const string STREAM_ERROR = "STREAM_ERROR";
}
