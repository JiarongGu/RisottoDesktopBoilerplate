# App-Local Resources (no global temp)

**ALL runtime resources this application reads/writes MUST live inside the app directory** —
never the OS global temp, `%APPDATA%`, `%LOCALAPPDATA%`, or any user-profile location.

## Rule

- Resolve every path from `IWorkspaceContext` (DB/data root) or `IGlobalPathService`
  (`BaseDataPath` = `{baseDir}/data`). Add a new typed property there for a new resource kind —
  do not hard-code paths in services.
- **Forbidden:** `Path.GetTempPath()`, `Path.GetTempFileName()`, `Environment.GetFolderPath(...)`,
  `Environment.GetEnvironmentVariable("TEMP"/"APPDATA"/...)`, and any absolute path outside
  `{baseDir}`.
- **Temp/scratch files** go under an app-local temp dir (e.g. `{BaseDataPath}/tmp` or a
  feature subfolder), then get cleaned up — never the system temp.
- **Downloads** → `IGlobalPathService.DownloadsDirectory` (`{data}/downloads`).
- **Update staging** → `{install}/.update/staged` (app dir), applied by the launcher.
- **AI models / caches / embeddings** → an app-local subfolder under `{data}` (e.g. `{data}/models`).

## Why

- Portable install — copy/move the folder and all state moves with it (matches the
  relative-path + `IWorkspaceContext` design).
- No cross-user leakage, no orphaned temp, no permission surprises in sandboxed/locked-down envs.
- This boilerplate is the canonical source other apps copy from; the constraint must hold by
  construction so derived apps inherit it.

## Where paths are defined

- `Modules/Core/Services/GlobalPathService.cs` — `IGlobalPathService` (add new dirs here; they are
  created in `EnsureDirectoriesExist()`).
- `Modules/Core/Services/WorkspaceContext.cs` — `IWorkspaceContext` (DB root / future profile root).
