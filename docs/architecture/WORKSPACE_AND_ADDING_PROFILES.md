# Workspace model & adding a profile system

The boilerplate is **single-context**: there is no profile system. Every subsystem that
needs a location on disk (the SQLite database, file storage, caches) hangs off a single
**workspace root** instead of being hard-coded or profile-scoped.

This is deliberate. The workspace is the **attach/detach seam**: today it points at one
default root; later you can re-point it per-profile without touching the subsystems.

## The seam: `IWorkspaceContext`

`RisottoDesktop/Modules/Core/Services/WorkspaceContext.cs`

```csharp
public interface IWorkspaceContext
{
    string RootPath { get; }      // root directory for all app data
    string DatabasePath { get; }  // SQLite file for this workspace
}
```

- **Default** (`DefaultWorkspaceContext`): `RootPath = {baseDir}/data`, `DatabasePath = {root}/app.db`.
- Repositories never see a path directly — they depend on `IDbConnectionFactory`
  (`SqliteConnectionFactory`), which derives the connection string from `IWorkspaceContext`.
- The database schema is owned by FluentMigrator migrations in `Modules/Fluent/Migrations/`,
  run once at startup by `ApplicationHost.RunDatabaseMigrationsAsync()`.

Because everything resolves the location through `IWorkspaceContext`, moving the workspace
moves the database and files with it — automatically.

## How to add a profile system later

A profile system is just a workspace whose root is chosen at runtime, plus a way to route
IPC messages to the right one. Roughly:

1. **Profile metadata store (global).** A small global facade/service that lists profiles and
   tracks the active one (JSON file or a row in the global DB). This is a normal global module
   (copy the Note module's facade/service/DI pattern).

2. **Per-profile workspace.** Add a `ProfileWorkspaceContext : IWorkspaceContext` whose
   `RootPath = {baseDir}/data/profiles/{profileId}` and `DatabasePath = {root}/profile.db`.

3. **Scope it.** Build a per-profile DI container (or a scope) that registers the
   `ProfileWorkspaceContext` for the active profile, plus the profile-scoped modules. Each
   profile gets its own database; migrations run per profile on first use.

4. **Route messages.** Add a dispatcher middleware (see the marked spot in
   `ApplicationHost.ConfigureMessagePipeline`) that inspects `IpcRequest.ProfileId` and resolves
   the facade from that profile's container. Global modules (Setting, System, your profile-list
   facade) keep using the root container.

5. **Frontend.** Re-introduce a profile context/store + a switcher in `AppHeader`, send
   `profileId` on profile-scoped IPC calls, and gate `AppLoader` on an active profile if you
   require one.

Nothing in the existing subsystems (Fluent, repositories, file services) needs to change —
they already read their location from `IWorkspaceContext`. You are only **adding** a second
implementation and a routing layer.

> The original app this boilerplate was extracted from used exactly this design with a
> `ProfileServiceRouter`. The architecture docs in `docs/architecture/` (PROFILE_*,
> SERVICE_REGISTRATION, MODULE_ARCHITECTURE) describe that approach in detail and are a good
> reference when you build it.
