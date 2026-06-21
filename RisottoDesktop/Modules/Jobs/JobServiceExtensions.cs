using Microsoft.Extensions.DependencyInjection;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Jobs.Services;

namespace RisottoDesktop.Modules.Jobs;

/// <summary>
/// DI registration + message-pipeline wiring for the Jobs module (the durable job queue that backs
/// the Process Manager). Job handlers are contributed by feature modules via
/// <see cref="AddJobHandler{THandler}"/> and discovered by JobService through <c>IEnumerable&lt;IJobHandler&gt;</c>.
/// </summary>
public static class JobServiceExtensions
{
    public static IServiceCollection AddJobServices(this IServiceCollection services)
    {
        services.AddSingleton<IJobRepository, JobRepository>();
        services.AddSingleton<IJobService, JobService>();
        services.AddSingleton<IJobFacade, JobFacade>();
        return services;
    }

    /// <summary>Register an <see cref="IJobHandler"/> so the JobService can dispatch its job type.
    /// Call from a feature module's own AddXxxServices (e.g. the Download module registers its handler).</summary>
    public static IServiceCollection AddJobHandler<THandler>(this IServiceCollection services)
        where THandler : class, IJobHandler
    {
        services.AddSingleton<IJobHandler, THandler>();
        return services;
    }

    public static MessageDispatcher UseJobFacade(this MessageDispatcher dispatcher, ServiceProvider serviceProvider)
    {
        var facade = serviceProvider.GetService<IJobFacade>();
        if (facade == null)
        {
            Console.WriteLine("[JobFacade] Warning: JobFacade not registered in service container");
            return dispatcher;
        }

        dispatcher.UseModule(ModuleNames.JOBS, facade.HandleMessageAsync);
        return dispatcher;
    }
}
