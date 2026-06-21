using Microsoft.Extensions.DependencyInjection;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Update.Services;

namespace RisottoDesktop.Modules.Update;

/// <summary>
/// DI registration + message-pipeline wiring for the Update module (two-phase staged auto-update).
/// </summary>
public static class UpdateServiceExtensions
{
    public static IServiceCollection AddUpdateServices(this IServiceCollection services)
    {
        services.AddSingleton<IUpdateService, UpdateService>();
        services.AddSingleton<IUpdateFacade, UpdateFacade>();
        return services;
    }

    public static MessageDispatcher UseUpdateFacade(this MessageDispatcher dispatcher, ServiceProvider serviceProvider)
    {
        var facade = serviceProvider.GetService<IUpdateFacade>();
        if (facade == null)
        {
            Console.WriteLine("[UpdateFacade] Warning: UpdateFacade not registered in service container");
            return dispatcher;
        }

        dispatcher.UseModule(ModuleNames.UPDATE, facade.HandleMessageAsync);
        return dispatcher;
    }
}
