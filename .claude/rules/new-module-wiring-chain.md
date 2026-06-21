# New Module Wiring Chain

Adding a full-stack feature module (backend facade + frontend service + UI) touches a fixed set of
shared files. Miss one and you get a runtime "no handler" or a TS module-name error. This is the
complete chain, in order. The **Jobs**, **Download**, and **SqliteAdmin** modules are worked examples.

## Backend (C#)

1. **Module folder** `RisottoDesktop/Modules/{Name}/`:
   - `Models/` — domain models (camelCase on the wire; see [[enum-serialization]]).
   - `Services/{Name}Service.cs` — `I{Name}Service` + impl. Business logic + events via `IEventEmitter`.
   - `Services/{Name}Repository.cs` — if it owns data; Dapper over `IDbConnectionFactory` (snake_case columns).
   - `{Name}Facade.cs` — `I{Name}Facade : IModuleFacade`, extends `BaseFacade`, `RouteMessageAsync` switch. THIN (parse payload, delegate). Never emits events.
   - `{Name}Events.cs` — event-type string constants (if it emits).
   - `{Name}ServiceExtensions.cs` — `Add{Name}Services(IServiceCollection)` + `Use{Name}Facade(MessageDispatcher, ServiceProvider)`.
2. **Migration** (if new tables): `Modules/Fluent/Migrations/{yyyyMMddNNNN}_Create{X}Table.cs` — auto-discovered at startup.
3. **`Modules/Core/Event/ModuleNames.cs`** — add `public const string {NAME} = "{NAME}";`
4. **`Modules/Core/Constants/ErrorCodes.cs`** — add `{NAME}_*` codes for every `OperationException` you throw.
5. **`Infrastructure/ApplicationHost.cs`** — three edits:
   - `using RisottoDesktop.Modules.{Name};`
   - in `ConfigureServices`: `services.Add{Name}Services();`
   - in `ConfigureMessagePipeline`: `dispatcher.Use{Name}Facade(_serviceProvider);`
6. **`Languages/en.json` AND `cn.json`** — add `errors.{NAME}_*` (both langs) + any UI keys.

## Frontend (TS/React)

7. **`src/shared/types/{name}.types.ts`** — mirror the C# models (camelCase; `undefined` not `null`).
8. **`src/shared/types/ipc/{name}IpcRequests.ts`** — the typed request→payload map.
9. **`src/shared/services/ipc/{name}Service.ts`** — `class {Name}Service extends BaseModuleService` (`super('{NAME}')`), `sendTyped*` calls; `export const {name}Service = new {Name}Service();`
10. **`src/shared/services/ipc/index.ts`** — `export * from './{name}Service'`, import the class, add to `api`, add the named singleton export.
11. **`src/shared/types/message.types.ts`** — add `'{NAME}'` to the `ModuleName` union.
12. **`src/shared/services/eventBus.ts`** (only if the module emits events) — add to `Module` enum, an event-type enum, `ModuleEventTypeMap`, `EventPayloadMap`, and the combined `EventType`.
13. **UI** `src/modules/{name}/` — components (+ BEM css), Zustand store (`+ immer`) if stateful, a barrel `index.ts`.
14. **Mount** — the app shell is tab-based: add a tab in `modules/core/components/layout/AppHeader.tsx` (`tabs` array) AND a content branch in `App.tsx` keyed by `selectedTab`. Dev-only tabs gate on `import.meta.env.DEV`.

## Verify

- Backend: `dotnet build RisottoDesktop/RisottoDesktop.csproj` → 0 errors.
- Frontend: `npx tsc --noEmit` from `RisottoDesktop.Client` → clean.
- Tests: add xUnit tests under `RisottoDesktop.Tests/Modules/{Name}/` (repository over `InMemoryDatabaseTestBase`, service with mocks).

## Gotchas (learned the hard way)

- **Main-thread cwd is `RisottoDesktop.Client`** — ALWAYS use ABSOLUTE paths for Write/Edit, or backend files land under `RisottoDesktop.Client/RisottoDesktop/...` and silently aren't compiled (no error, just "method not found" at the call site).
- A module with no `Use{Name}Facade` wiring builds fine but returns "no handler" at runtime.
- New `ModuleName` union member is required or `new {Name}Service()` won't type-check.
