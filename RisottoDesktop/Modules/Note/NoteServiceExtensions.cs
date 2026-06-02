using Microsoft.Extensions.DependencyInjection;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Note.Services;

namespace RisottoDesktop.Modules.Note;

/// <summary>
/// DI registration + message-pipeline wiring for the Note example feature.
/// This is the pattern every global (non-profile-scoped) feature module follows.
/// </summary>
public static class NoteServiceExtensions
{
    /// <summary>
    /// Register Note services and facade as singletons.
    /// Called from ApplicationHost.ConfigureServices().
    /// </summary>
    public static IServiceCollection AddNoteServices(this IServiceCollection services)
    {
        services.AddSingleton<INoteRepository, NoteRepository>();
        services.AddSingleton<INoteService, NoteService>();
        services.AddSingleton<INoteFacade, NoteFacade>();
        return services;
    }

    /// <summary>
    /// Register the NOTE module handler with the MessageDispatcher.
    /// Called from ApplicationHost.ConfigureMessagePipeline().
    /// </summary>
    public static MessageDispatcher UseNoteFacade(this MessageDispatcher dispatcher, ServiceProvider serviceProvider)
    {
        var facade = serviceProvider.GetService<INoteFacade>();
        if (facade == null)
        {
            Console.WriteLine("[NoteFacade] Warning: NoteFacade not registered in service container");
            return dispatcher;
        }

        dispatcher.UseModule(ModuleNames.NOTE, facade.HandleMessageAsync);
        return dispatcher;
    }
}
