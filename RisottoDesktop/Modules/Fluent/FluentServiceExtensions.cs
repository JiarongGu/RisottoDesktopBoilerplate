using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RisottoDesktop.Modules.Fluent.Services;

namespace RisottoDesktop.Modules.Fluent;

/// <summary>
/// Service registration for the Fluent (FluentMigrator + SQLite) database layer.
/// The database lives at the current workspace's DatabasePath (see IWorkspaceContext),
/// so it is profile-agnostic today and can be attached to a profile later.
/// </summary>
public static class FluentServiceExtensions
{
    public static IServiceCollection AddFluentMigrationServices(this IServiceCollection services)
    {
        services.TryAddSingleton<IMigrationRunner, MigrationRunner>();
        services.TryAddSingleton<IDatabaseMigrationService, DatabaseMigrationService>();
        return services;
    }
}
