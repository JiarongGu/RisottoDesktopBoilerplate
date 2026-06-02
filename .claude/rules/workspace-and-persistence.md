# Workspace & persistence (no profile system)

This boilerplate is **single-context** — there is no profile system. Don't reintroduce
profile-scoping implicitly. Instead:

- **Locations come from `IWorkspaceContext`** (`Modules/Core/Services/WorkspaceContext.cs`).
  Never hard-code a data/DB path in a service or repository. `RootPath` = `{baseDir}/data`,
  `DatabasePath` = `{root}/app.db` by default.
- **DB access goes through `IDbConnectionFactory`** (`SqliteConnectionFactory`) + Dapper.
  Inject `IDbConnectionFactory`; open a connection per operation with `using`.
- **Schema changes = a new FluentMigrator migration** in `Modules/Fluent/Migrations/`, named
  `yyyyMMddNNNN_Description.cs` with a `[Migration(yyyyMMddNNNN)]` attribute. Migrations are
  applied at startup by `ApplicationHost.RunDatabaseMigrationsAsync()`. Never mutate schema
  imperatively at runtime.
- **Column naming**: tables use `snake_case`; Dapper maps to PascalCase via
  `DefaultTypeMap.MatchNamesWithUnderscores` (set in `SqliteConnectionFactory`). Keep that convention.
- **Choosing storage**: structured/queryable data → SQLite (migration + Dapper repo, like Note).
  Simple blobs/config → JSON via `IGlobalPathService.GetGlobalSettingsFilePath(...)`.

**Adding a profile system later** is an additive change: a second `IWorkspaceContext`
implementation (per-profile root) + a dispatcher routing middleware. Do NOT couple modules to a
profile id directly — keep them depending on `IWorkspaceContext`. See
`docs/architecture/WORKSPACE_AND_ADDING_PROFILES.md`.