using System.Text;
using RisottoDesktop.Modules.Ai.Models;
using RisottoDesktop.Modules.Ai.Providers;
using RisottoDesktop.Modules.Core.Constants;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Utilities;

namespace RisottoDesktop.Modules.Ai.Services;

/// <summary>
/// A non-streaming, robustness-focused wrapper over the <see cref="ILlmProvider"/> transport — the
/// "do one LLM call and get a usable result" path that every AI feature otherwise re-implements.
///
/// On top of raw streaming it adds:
/// <list type="bullet">
///   <item>a per-call <b>timeout</b> (a hung provider throws <c>AI_TIMEOUT</c>, distinct from caller cancel);</item>
///   <item><b>structured output</b> — <see cref="GenerateStructuredAsync{T}"/> extracts the first JSON value
///   from the (often chatty) model reply and deserializes it, retrying once with a corrective nudge before
///   giving up with <c>AI_STRUCTURED_PARSE_FAILED</c>.</item>
/// </list>
/// Streaming chat for the UI stays in <see cref="AiService"/>; this is for programmatic calls.
/// </summary>
public interface IStructuredLlmClient
{
    /// <summary>Run a completion to the end and return the full text. Honors a per-call timeout.</summary>
    Task<string> GenerateAsync(
        string endpointId,
        IReadOnlyList<ChatMessage> messages,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Run a completion and deserialize its first JSON object/array into <typeparamref name="T"/>.
    /// Retries once with a corrective instruction if the first reply isn't parseable.
    /// </summary>
    Task<T> GenerateStructuredAsync<T>(
        string endpointId,
        IReadOnlyList<ChatMessage> messages,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default);
}

public sealed class StructuredLlmClient : IStructuredLlmClient
{
    /// <summary>Default per-call ceiling when the caller doesn't specify one.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    private readonly IReadOnlyList<ILlmProvider> _providers;
    private readonly IAiEndpointStore _endpoints;
    private readonly ILogHelper _logger;

    public StructuredLlmClient(
        IEnumerable<ILlmProvider> providers,
        IAiEndpointStore endpoints,
        ILogHelper logger)
    {
        _providers = providers.ToList();
        _endpoints = endpoints;
        _logger = logger;
    }

    public async Task<string> GenerateAsync(
        string endpointId,
        IReadOnlyList<ChatMessage> messages,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await _endpoints.GetAsync(endpointId).ConfigureAwait(false)
                       ?? throw new OperationException(ErrorCodes.AI_ENDPOINT_NOT_FOUND, "id", endpointId);

        var provider = _providers.FirstOrDefault(p =>
            string.Equals(p.ProviderKind, endpoint.ProviderKind, StringComparison.OrdinalIgnoreCase))
            ?? throw new OperationException(ErrorCodes.AI_PROVIDER_NOT_FOUND, "kind", endpoint.ProviderKind);

        var apiKey = await _endpoints.GetApiKeyAsync(endpoint.Id).ConfigureAwait(false);

        // Linked CTS: caller cancellation OR our timeout, but keep them distinguishable — a timeout
        // is a provider problem we surface as AI_TIMEOUT, whereas caller cancel propagates as-is.
        using var timeoutCts = new CancellationTokenSource(timeout ?? DefaultTimeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        var sb = new StringBuilder();
        try
        {
            await foreach (var delta in provider
                               .StreamAsync(endpoint, apiKey, messages, linked.Token)
                               .ConfigureAwait(false))
            {
                if (delta.Done) break;
                if (!string.IsNullOrEmpty(delta.Text)) sb.Append(delta.Text);
            }
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new OperationException(ErrorCodes.AI_TIMEOUT, "seconds",
                ((int)(timeout ?? DefaultTimeout).TotalSeconds).ToString());
        }

        return sb.ToString();
    }

    public async Task<T> GenerateStructuredAsync<T>(
        string endpointId,
        IReadOnlyList<ChatMessage> messages,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var raw = await GenerateAsync(endpointId, messages, timeout, cancellationToken).ConfigureAwait(false);
        if (TryParse<T>(raw, out var first)) return first!;

        // One corrective retry: tell the model exactly what went wrong and demand bare JSON.
        _logger.Warn("Structured LLM reply was not parseable JSON; retrying once", "StructuredLlmClient");
        var retryMessages = new List<ChatMessage>(messages)
        {
            new() { Role = ChatRoles.Assistant, Content = raw },
            new()
            {
                Role = ChatRoles.User,
                Content = "That was not valid JSON. Reply with ONLY a single JSON value — " +
                          "no prose, no explanation, no markdown code fences."
            }
        };

        var retry = await GenerateAsync(endpointId, retryMessages, timeout, cancellationToken).ConfigureAwait(false);
        if (TryParse<T>(retry, out var second)) return second!;

        throw new OperationException(ErrorCodes.AI_STRUCTURED_PARSE_FAILED, "type", typeof(T).Name);
    }

    private static bool TryParse<T>(string raw, out T? result)
    {
        result = default;
        var json = JsonExtractor.ExtractFirstJsonValue(raw);
        if (json == null) return false;
        try
        {
            result = JsonHelper.Deserialize<T>(json);
            return result != null;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// Pulls the first balanced JSON object/array out of a larger string (models love to wrap JSON in
/// prose or ```json fences). Pure + allocation-light so it can be unit-tested without a model.
/// </summary>
public static class JsonExtractor
{
    /// <summary>
    /// Return the substring of the first complete, brace/bracket-balanced JSON object or array in
    /// <paramref name="text"/>, or null if there is none. String literals (and their escapes) are
    /// respected so braces inside strings don't confuse the depth counter.
    /// </summary>
    public static string? ExtractFirstJsonValue(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;

        var start = text.IndexOfAny(new[] { '{', '[' });
        if (start < 0) return null;

        var open = text[start];
        var close = open == '{' ? '}' : ']';
        var depth = 0;
        var inString = false;
        var escaped = false;

        for (var i = start; i < text.Length; i++)
        {
            var c = text[i];

            if (inString)
            {
                if (escaped) escaped = false;
                else if (c == '\\') escaped = true;
                else if (c == '"') inString = false;
                continue;
            }

            if (c == '"') { inString = true; continue; }
            if (c == open) depth++;
            else if (c == close)
            {
                depth--;
                if (depth == 0) return text.Substring(start, i - start + 1);
            }
        }

        return null; // unbalanced — no complete value
    }
}
