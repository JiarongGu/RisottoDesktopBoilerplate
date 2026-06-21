using Microsoft.Extensions.DependencyInjection;
using RisottoDesktop.Modules.Ai.Providers;
using RisottoDesktop.Modules.Ai.Services;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Services;

namespace RisottoDesktop.Modules.Ai;

/// <summary>
/// DI registration + message-pipeline wiring for the AI module.
///
/// Providers are registered as <see cref="ILlmProvider"/> and discovered by AiService via
/// <c>IEnumerable&lt;ILlmProvider&gt;</c> — add a LocalGgufProvider (LLamaSharp), an embeddings
/// provider, or an MCP-tool agent the same way (the extension seam; see WIRING.md / BUILTIN_MODULES).
/// </summary>
public static class AiServiceExtensions
{
    public static IServiceCollection AddAiServices(this IServiceCollection services)
    {
        // Cloud providers (fully implemented, no extra packages).
        services.AddSingleton<ILlmProvider, AnthropicProvider>();
        services.AddSingleton<ILlmProvider, OpenAiCompatibleProvider>();

        services.AddSingleton<IAiEndpointStore, AiEndpointStore>();
        services.AddSingleton<IAiService, AiService>();

        // Programmatic (non-streaming) call path: named prompt templates + a structured-output /
        // timeout / retry wrapper over the providers. Use these for AI features other than chat.
        services.AddSingleton<IPromptRegistry, PromptRegistry>();
        services.AddSingleton<IStructuredLlmClient, StructuredLlmClient>();

        services.AddSingleton<IAiFacade, AiFacade>();
        return services;
    }

    public static MessageDispatcher UseAiFacade(this MessageDispatcher dispatcher, ServiceProvider serviceProvider)
    {
        var facade = serviceProvider.GetService<IAiFacade>();
        if (facade == null)
        {
            Console.WriteLine("[AiFacade] Warning: AiFacade not registered in service container");
            return dispatcher;
        }

        dispatcher.UseModule(ModuleNames.AI, facade.HandleMessageAsync);
        return dispatcher;
    }
}
