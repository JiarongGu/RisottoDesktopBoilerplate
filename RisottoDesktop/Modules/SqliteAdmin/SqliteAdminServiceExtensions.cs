using Microsoft.Extensions.DependencyInjection;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.SqliteAdmin.Services;

namespace RisottoDesktop.Modules.SqliteAdmin;

/// <summary>
/// DI registration + message-pipeline wiring for the SQLite management UI module.
/// </summary>
public static class SqliteAdminServiceExtensions
{
    public static IServiceCollection AddSqliteAdminServices(this IServiceCollection services)
    {
        services.AddSingleton<ISqliteAdminService, SqliteAdminService>();
        services.AddSingleton<ISqliteAdminFacade, SqliteAdminFacade>();
        return services;
    }

    public static MessageDispatcher UseSqliteAdminFacade(this MessageDispatcher dispatcher, ServiceProvider serviceProvider)
    {
        var facade = serviceProvider.GetService<ISqliteAdminFacade>();
        if (facade == null)
        {
            Console.WriteLine("[SqliteAdminFacade] Warning: SqliteAdminFacade not registered in service container");
            return dispatcher;
        }

        dispatcher.UseModule(ModuleNames.SQLITE_ADMIN, facade.HandleMessageAsync);
        return dispatcher;
    }
}
