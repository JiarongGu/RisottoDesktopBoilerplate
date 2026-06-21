using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace RisottoDesktop.Modules.Ai.Services;

/// <summary>
/// Named prompt templates with <c>{placeholder}</c> substitution. Keeps prompt text out of business
/// logic and in one editable place, so prompts can be tuned (or overridden per app) without touching
/// the services that use them.
///
/// Templates use <c>{name}</c> tokens; <see cref="Render"/> replaces them from the supplied variables.
/// Unknown tokens are left intact (so literal braces in output are preserved unless explicitly filled).
/// Registering an existing name overwrites it — that is the override seam for derived apps.
/// </summary>
public interface IPromptRegistry
{
    /// <summary>Register or replace a template.</summary>
    void Register(string name, string template);

    /// <summary>True if a template with this name exists.</summary>
    bool Has(string name);

    /// <summary>
    /// Render the named template, substituting <c>{key}</c> tokens from <paramref name="variables"/>.
    /// Throws <see cref="KeyNotFoundException"/> if the template is not registered.
    /// </summary>
    string Render(string name, IReadOnlyDictionary<string, string>? variables = null);
}

public sealed class PromptRegistry : IPromptRegistry
{
    private static readonly Regex TokenPattern = new(@"\{(\w+)\}", RegexOptions.Compiled);
    private readonly ConcurrentDictionary<string, string> _templates = new(StringComparer.OrdinalIgnoreCase);

    public PromptRegistry()
    {
        // Seed examples — demonstrate the pattern; replace with your app's prompts.
        Register("summarize",
            "Summarize the following text in {sentences} sentences. Be concise and factual.\n\n{text}");
        Register("extractJson",
            "Extract the requested fields from the input and reply with ONLY a JSON object — no prose, " +
            "no markdown fences. Schema: {schema}\n\nInput:\n{input}");
    }

    public void Register(string name, string template)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Template name is required", nameof(name));
        _templates[name] = template ?? string.Empty;
    }

    public bool Has(string name) => _templates.ContainsKey(name);

    public string Render(string name, IReadOnlyDictionary<string, string>? variables = null)
    {
        if (!_templates.TryGetValue(name, out var template))
            throw new KeyNotFoundException($"Prompt template '{name}' is not registered");

        if (variables == null || variables.Count == 0) return template;

        return TokenPattern.Replace(template, match =>
        {
            var key = match.Groups[1].Value;
            return variables.TryGetValue(key, out var value) ? value : match.Value;
        });
    }
}
