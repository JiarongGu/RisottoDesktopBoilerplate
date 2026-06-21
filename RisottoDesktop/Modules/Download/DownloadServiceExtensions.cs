using Microsoft.Extensions.DependencyInjection;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Download.Services;
using RisottoDesktop.Modules.Jobs;

namespace RisottoDesktop.Modules.Download;

/// <summary>
/// DI registration + message-pipeline wiring for the Download module. Registers the HTTP service and
/// contributes a <see cref="DownloadJobHandler"/> to the Jobs queue (so downloads run as tracked Jobs).
/// </summary>
public static class DownloadServiceExtensions
{
    public static IServiceCollection AddDownloadServices(this IServiceCollection services)
    {
        services.AddSingleton<IDownloadService, DownloadService>();
        services.AddJobHandler<DownloadJobHandler>();
        services.AddSingleton<IDownloadFacade, DownloadFacade>();
        return services;
    }

    public static MessageDispatcher UseDownloadFacade(this MessageDispatcher dispatcher, ServiceProvider serviceProvider)
    {
        var facade = serviceProvider.GetService<IDownloadFacade>();
        if (facade == null)
        {
            Console.WriteLine("[DownloadFacade] Warning: DownloadFacade not registered in service container");
            return dispatcher;
        }

        dispatcher.UseModule(ModuleNames.DOWNLOAD, facade.HandleMessageAsync);
        return dispatcher;
    }
}
