namespace RisottoDesktop.Modules.Ai.Models;

/// <summary>Provider transport for a configured endpoint. camelCase on the wire.</summary>
public static class AiProviderKinds
{
    /// <summary>Anthropic native Messages API (/v1/messages).</summary>
    public const string Anthropic = "anthropic";
    /// <summary>OpenAI-compatible Chat Completions (/v1/chat/completions) — OpenAI, Ollama, LM Studio, vLLM.</summary>
    public const string OpenAiCompatible = "openAiCompatible";
}

/// <summary>Chat roles. camelCase to match the frontend union (see enum-serialization rule).</summary>
public static class ChatRoles
{
    public const string System = "system";
    public const string User = "user";
    public const string Assistant = "assistant";
}

/// <summary>One message in a conversation.</summary>
public class ChatMessage
{
    public string Role { get; set; } = ChatRoles.User;
    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// A configured model endpoint. The API key is stored encrypted at rest (DPAPI) and never returned
/// to the frontend — <see cref="HasApiKey"/> tells the UI whether one is set.
/// </summary>
public class AiEndpoint
{
    public string Id { get; set; } = string.Empty;
    /// <summary>Display name (e.g. "Claude", "Local Ollama").</summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>One of <see cref="AiProviderKinds"/>.</summary>
    public string ProviderKind { get; set; } = AiProviderKinds.OpenAiCompatible;
    /// <summary>Base URL (e.g. "https://api.anthropic.com" or "http://localhost:11434/v1").</summary>
    public string BaseUrl { get; set; } = string.Empty;
    /// <summary>Default model id for this endpoint (e.g. "claude-opus-4-8", "llama3.1").</summary>
    public string Model { get; set; } = string.Empty;
    /// <summary>True if an API key is stored (the key itself is never serialized to the frontend).</summary>
    public bool HasApiKey { get; set; }
}

/// <summary>Request to add/update an endpoint (carries the plaintext key, inbound only).</summary>
public class SaveEndpointRequest
{
    public string? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ProviderKind { get; set; } = AiProviderKinds.OpenAiCompatible;
    public string BaseUrl { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    /// <summary>Plaintext API key; encrypted before persistence. Null/empty leaves an existing key unchanged.</summary>
    public string? ApiKey { get; set; }
}

/// <summary>A chat turn request from the frontend.</summary>
public class ChatRequest
{
    public string ConversationId { get; set; } = string.Empty;
    public string EndpointId { get; set; } = string.Empty;
    public List<ChatMessage> Messages { get; set; } = new();
}

/// <summary>Internal stream chunk yielded by a provider.</summary>
public class LlmDelta
{
    public string? Text { get; set; }
    public bool Done { get; set; }
}
