using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using RisottoDesktop.Modules.Ai.Models;
using RisottoDesktop.Modules.Core.Helpers;

namespace RisottoDesktop.Modules.Ai.Providers;

/// <summary>
/// OpenAI-compatible Chat Completions provider (/v1/chat/completions with stream=true). Works with
/// OpenAI, Ollama, LM Studio, vLLM, OpenRouter — anything speaking the OpenAI wire format. Raw
/// HttpClient + SSE parsing, no SDK dependency.
/// </summary>
public class OpenAiCompatibleProvider : ILlmProvider
{
    public string ProviderKind => AiProviderKinds.OpenAiCompatible;

    private readonly HttpClient _http;
    private readonly ILogHelper _logger;

    public OpenAiCompatibleProvider(ILogHelper logger)
    {
        _logger = logger;
        _http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    }

    public async IAsyncEnumerable<LlmDelta> StreamAsync(
        AiEndpoint endpoint, string apiKey, IReadOnlyList<ChatMessage> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var url = endpoint.BaseUrl.TrimEnd('/') + "/chat/completions";
        var body = new
        {
            model = endpoint.Model,
            stream = true,
            messages = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray(),
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
        };
        if (!string.IsNullOrEmpty(apiKey))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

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
            if (data == "[DONE]") break;

            string? text = null;
            try
            {
                using var doc = JsonDocument.Parse(data);
                var delta = doc.RootElement.GetProperty("choices")[0].GetProperty("delta");
                if (delta.TryGetProperty("content", out var c)) text = c.GetString();
            }
            catch (Exception ex)
            {
                _logger.Verbose($"Skipping unparsable SSE chunk: {ex.Message}", "OpenAiCompatibleProvider");
                continue;
            }

            if (!string.IsNullOrEmpty(text))
                yield return new LlmDelta { Text = text };
        }

        yield return new LlmDelta { Done = true };
    }
}
