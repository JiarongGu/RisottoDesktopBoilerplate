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

## SQLite connection hardening (do not remove)

`SqliteConnectionFactory.CreateConnection()` applies these PRAGMAs on **every** connection — they are
production-critical, not optional tuning:

- `journal_mode = WAL` — readers don't block writers; crash-safe.
- `busy_timeout = 8000` — wait for a lock instead of throwing `database is locked` instantly.
- `synchronous = NORMAL` — the recommended durability/speed balance under WAL.
- `foreign_keys = ON` — SQLite disables FK enforcement **per connection** by default, so migrations'
  FK constraints are silently ignored without this.

The factory's static ctor also registers `DateTimeOffsetTypeHandler` (Dapper): `DateTimeOffset`
persists as round-trippable ISO-8601 ("O") TEXT — SQLite has no native type, so without it the offset
is lost. Store `DateTimeOffset` columns `AsText()` in migrations.

## Secret handling (DPAPI)

Never call `ProtectedData`/`ProtectedData.Protect` directly in a feature. Use the shared primitives in
`Modules/Core/Services`:

- `ISecretProtector` (`DpapiSecretProtector`) — the one place DPAPI crypto lives (`Protect`/`Unprotect`,
  base64). Reuse it when a store keeps an encrypted blob inline (e.g. `AiEndpointStore`).
- `ISecretStore` (`SecretStore`) — general `(scope, id) -> value` encrypted store backed by
  `data/settings/secrets.json`. Use it to stash tokens/keys for a new feature: pick your own `scope`,
  no new storage code needed.

DPAPI is machine+user bound by design: this is the ONE thing that doesn't travel when the portable
`data/` folder is copied — a moved install re-prompts for secrets rather than leaking them.