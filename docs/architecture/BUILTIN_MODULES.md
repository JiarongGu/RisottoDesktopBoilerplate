# Built-in Framework Modules

**Last Updated:** 2026-06-20

Beyond the **Note** example feature, the boilerplate ships a set of generic framework modules that
most desktop apps need. They follow the same conventions as Note (see
[../../.claude/rules/new-module-wiring-chain.md](../../.claude/rules/new-module-wiring-chain.md)) and
are safe to keep, extend, or delete.

## Process system — `JOBS` + `DOWNLOAD`

The single path for long-running work. Every background operation becomes a durable **Job** so the
Process Manager (the "Tasks" tab) and the status bar have one source of truth.

- **`Modules/Jobs`** — durable, resumable queue. `JobService` runs jobs on a bounded worker pool with
  a live-resizable concurrency gate; jobs persist to SQLite (`jobs` table) and survive close/crash
  (`ResumeInterruptedAsync` runs at startup). Pause/resume/cancel/retry + container parents that roll
  up child progress. Work is delegated to the first `IJobHandler` that `CanHandle` the job type —
  feature modules contribute handlers via `services.AddJobHandler<T>()`.
- **`Modules/Download`** — `DownloadService` HTTP primitive (stream-to-disk, Content-Length progress,
  incremental SHA-256, optional integrity verification, managed downloads dir under `{data}/downloads`).
  `DownloadJobHandler` bridges downloads into the Jobs queue — the worked example of an `IJobHandler`.
- **Frontend** — `jobStore` (Zustand) kept live by `taskEventBridge` (backend `JOB_*` events →
  store + status-bar `taskStore`); `ProcessManagerPanel` is the "Tasks" tab.

## SQLite management — `SQLITE_ADMIN`

Built-in read-only DB inspector (the "Database" tab): table browser, schema (PRAGMA), paged rows,
ad-hoc **read-only** query runner (writes/DDL/multi-statement are rejected; table names whitelisted),
and migration status (applied vs pending). `Modules/SqliteAdmin` over `IDbConnectionFactory` + the
Fluent migration runner. No new schema.

## DevTools (dev-only)

- `shared/services/devInterceptor.ts` — wraps the IPC seam + event hub into ring buffers and exposes
  `window.__app` (`call()`, `waitEvent()`, `recentIpc()`, `recentEvents()`). Installed only when
  `import.meta.env.DEV`. Drives the CDP toolkit in `devtools/` and feeds the in-app `DevToolsPanel`
  (dev-only "DevTools" tab).
- Backend `SYSTEM/LOG_FROM_FRONTEND` routes browser logs to the .NET logger.
- `devtools/` — Node CDP dispatcher (`dev.mjs`) + `project.config.mjs` (the only file a derived app
  edits) for headless drive/screenshot/regression.

## Auto-update — `UPDATE` + native launcher

Two-phase staged update. The running app can't replace its own files, so the **app** checks GitHub
Releases, downloads + extracts the release zip into `{install}/.update/staged`, SHA-256-verifies every
staged file against the shipped `manifest.json`, and writes `ready.json`. The **native launcher**
(`RisottoDesktop.Launcher/`, C++) applies the staged overlay on the next start (excluding itself),
then launches the app. `Modules/Update` (`UpdateService` reuses `IDownloadService`) + `UpdateDialog`
(startup auto-check). `devtools/scripts/build-manifest.mjs` generates the manifest at release time.
Fail-safe throughout: any failure still launches the current version. **Derived apps** set
`GitHubOwner` / `GitHubRepo` / `AssetNameContains` in `UpdateService`.

## UI component library (atomic L1)

`shared/components/visual/` — pure, props-only L1 atoms (Button, Input, Textarea, Tooltip, Card,
Badge, Spinner, EmptyState…) wrapping antd, on CSS-variable tokens (`_tokens.css`, 12/14px). The
dev-only **Components** tab (`modules/showcase`) renders them. Layering rules in
[../../.claude/rules/ui-component-layers.md](../../.claude/rules/ui-component-layers.md).

## AI engine — `AI`

Cloud-first LLM chat. `Modules/Ai` defines the `ILlmProvider` streaming seam with two providers —
`AnthropicProvider` (native Messages SSE) and `OpenAiCompatibleProvider` (OpenAI / Ollama / LM Studio
/ vLLM) — discovered via `IEnumerable<ILlmProvider>` and selected by the configured endpoint's kind.
`AiEndpointStore` persists endpoints app-local with the API key **DPAPI-encrypted** at rest (never
returned to the frontend). Chat streams token-by-token as `AI.STREAM_DELTA/DONE/ERROR` events into
`aiStore`; the **Chat** tab hosts `ChatView` + endpoint settings. Extension seam (not yet built, slot
in as new provider/tool registrations): local GGUF (LLamaSharp), MCP stdio tools, an agent tool-loop,
embeddings + sqlite-vec, and FTS5 agent memory.

## Resource locality

All of the above resolve paths from `IWorkspaceContext` / `IGlobalPathService` — everything stays
inside the app's `{data}` dir. See [../../.claude/rules/app-local-resources.md](../../.claude/rules/app-local-resources.md).
