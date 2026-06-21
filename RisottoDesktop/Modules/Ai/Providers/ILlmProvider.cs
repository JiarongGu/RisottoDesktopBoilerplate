using RisottoDesktop.Modules.Ai.Models;

namespace RisottoDesktop.Modules.Ai.Providers;

/// <summary>
/// A streaming LLM transport. Each provider implements one wire protocol; the AiService picks the
/// provider whose <see cref="ProviderKind"/> matches the configured endpoint and streams its deltas.
///
/// This is the extension seam: add a LocalGgufProvider (LLamaSharp), an embeddings provider, an
/// MCP-tool-aware agent loop, etc., by adding implementations — nothing else changes.
/// </summary>
public interface ILlmProvider
{
    /// <summary>One of <see cref="AiProviderKinds"/>.</summary>
    string ProviderKind { get; }

    /// <summary>
    /// Stream a completion for <paramref name="messages"/> against <paramref name="endpoint"/>. Yields
    /// text deltas as they arrive, then a final <see cref="LlmDelta.Done"/>. <paramref name="apiKey"/>
    /// is the decrypted key (may be empty for local endpoints).
    /// </summary>
    IAsyncEnumerable<LlmDelta> StreamAsync(
        AiEndpoint endpoint,
        string apiKey,
        IReadOnlyList<ChatMessage> messages,
        CancellationToken cancellationToken);
}
