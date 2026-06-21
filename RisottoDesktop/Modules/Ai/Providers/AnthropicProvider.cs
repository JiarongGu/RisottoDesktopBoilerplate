using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using RisottoDesktop.Modules.Ai.Models;
using RisottoDesktop.Modules.Core.Helpers;

namespace RisottoDesktop.Modules.Ai.Providers;

/// <summary>
/// Anthropic native Messages API provider (/v1/messages with stream=true). Raw HttpClient + SSE,
/// no SDK dependency. System messages are hoisted into the top-level "system" field (Anthropic keeps
/// them out of the messages array).
/// </summary>
public class AnthropicProvider : ILlmProvider
{
    private const string AnthropicVersion = "2023-06-01";
    private const int MaxTokens = 4096;

    public string ProviderKind => AiProviderKinds.Anthropic;

    private readonly HttpClient _http;
    private readonly ILogHelper _logger;

    public AnthropicProvider(ILogHelper logger)
    {
        _logger = logger;
        _http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    }

    public async IAsyncEnumerable<LlmDelta> StreamAsync(
        AiEndpoint endpoint, string apiKey, IReadOnlyList<ChatMessage> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var url = endpoint.BaseUrl.TrimEnd('/') + "/v1/messages";

        var system = string.Join("\n\n", messages.Where(m => m.Role == ChatRoles.System).Select(m => m.Content));
        var turns = messages
            .Where(m => m.Role != ChatRoles.System)
            .Select(m => new { role = m.Role, content = m.Content })
            .ToArray();

        var body = new
        {
            model = endpoint.Model,
            max_tokens = MaxTokens,
            stream = true,
            system = string.IsNullOrEmpty(system) ? null : system,
            messages = turns,
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
        };
        req.Headers.TryAddWithoutValidation("x-api-key", apiKey);
        req.Headers.TryAddWithoutValidation("anthropic-version", AnthropicVersion);

        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();

        await using var stream = await resp.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var reader = new StreamReader(stream);

        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false)) != null)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;
            var data = line["data:".Length..].Trim();
            if (data.Length == 0) continue;

            string? text = null;
            bool done = false;
            try
            {
                using var doc = JsonDocument.Parse(data);
                var root = doc.RootElement;
                var type = root.TryGetProperty("type", out var t) ? t.GetString() : null;
                if (type == "content_block_delta" &&
                    root.TryGetProperty("delta", out var delta) &&
                    delta.TryGetProperty("text", out var txt))
                {
                    text = txt.GetString();
                }
                else if (type == "message_stop")
                {
                    done = true;
                }
            }
            catch (Exception ex)
            {
                _logger.Verbose($"Skipping unparsable SSE chunk: {ex.Message}", "AnthropicProvider");
                continue;
            }

            if (!string.IsNullOrEmpty(text)) yield return new LlmDelta { Text = text };
            if (done) break;
        }

        yield return new LlmDelta { Done = true };
    }
}
