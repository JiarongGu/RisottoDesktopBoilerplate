# CLAUDE.md — Mandatory Rules

> Auto-loaded every session. Keep this file short — details belong in docs/.

**RisottoDesktop is a boilerplate** for building .NET 10 (WinForms + WebView2) + React 19
desktop apps. It ships the framework (IPC, DI, events, i18n, profiles, settings, theming,
a shared component library) plus ONE example feature module — **Note** — that demonstrates
the full stack end-to-end. Build your app by copying the Note pattern; delete Note when done.

---

## 0. Per-Task Gate (BLOCKING — do this before ANY code exploration)

Follow the full protocol in `.claude/rules/skills-workflow.md`. Summary:

1. **Invoke 4 core skills** in parallel: `/doc-loader`, `/skill-loader`, `/pattern-finder`, `/caveman`
2. **Invoke code-gen skills** that `skill-loader` returns in its INVOKE list
3. **Read EVERY doc** that doc-loader routes to. Confirm in response text.
4. **Run ALL search commands** from pattern-finder
5. **Print skill match summary** (INVOKE/SKIP from skill-loader — must be visible)
6. **Only then** explore code or write anything

Never hand-write what a skill generates (service, facade, IPC, component, error, registration).
**All 4 core skills are ATOMIC — invoke all or none.** Re-invoke on scope change.

---

## 1. Git Commits

**NEVER commit without explicit user approval.** Ask "Ready to commit?" and wait for a clear "yes".

---

## 2. Architecture (non-negotiable)

```
Backend  → ALL heavy operations, data processing, file I/O
Frontend → UI only, NO data processing
Facades  → Thin delegation only — no business logic, no events
Services → Business logic + event emission
```

**Module boundaries** — never access another module's repository directly. Call through its facade.

**Facades** are registered in `ApplicationHost.ConfigureServices` (`AddXxxServices`) and wired to
the dispatcher with `dispatcher.UseXxxFacade(...)`. Examples: **Note** (`Modules/Note`), Setting, System.

**Single-context / workspace** — there is no profile system. Subsystems that need a location on
disk (SQLite DB, files) resolve it from `IWorkspaceContext` (default root `{baseDir}/data`), never
hard-coded. This is the attach/detach seam: to add per-profile scoping later, register a
profile-scoped `IWorkspaceContext` + a routing middleware — see
[docs/architecture/WORKSPACE_AND_ADDING_PROFILES.md](docs/architecture/WORKSPACE_AND_ADDING_PROFILES.md).

**Database** — SQLite via Dapper; schema owned by FluentMigrator migrations in
`Modules/Fluent/Migrations/` (one class per change), applied at startup. Repositories take
`IDbConnectionFactory`. The **Note** module is the worked example (model → migration → Dapper repo
→ service → facade → IPC → store → view).

**Error handling** — throw `OperationException("ERROR_CODE", params)`. Add the message to BOTH
`RisottoDesktop/Languages/en.json` AND `cn.json` under `translations` as `errors.ERROR_CODE`.

**Events** — services emit via `IEventEmitter.EmitAsync(module, type, payload)`. Facades never emit.
Events reach the frontend automatically through the EventBus → IPC bridge.

**Frontend data** — use `undefined` for absent data, never `null` (except React render returns).

**Enum serialization** — C# enums serialize as **camelCase strings**. TS enum types MUST use
camelCase: `'running'` not `'Running'`. See `.claude/rules/enum-serialization.md`.

**Font sizes** — 12px or 14px ONLY. No 13px.

---

## 3. Testing (non-negotiable)

After every bug fix or new feature, write tests. Full rules → [docs/ai-assistant/TESTING_GUIDE.md](docs/ai-assistant/TESTING_GUIDE.md).
The `RisottoDesktop.Tests` project shows the patterns (xUnit + Moq + FluentAssertions + in-memory SQLite).

---

## 4. Work Style — Code-Gen Skills (use these, don't write by hand)

| Building | Skill |
|----------|-------|
| Backend service | `/backend-service Name Module Deps Methods` |
| IPC facade | `/backend-facade Name Module Services` |
| Frontend IPC service | `/ipc-service Name Module Methods` |
| React component | `/react-component Name type features` |
| Error + i18n | `/error-with-i18n CODE params "en msg" "cn msg"` |
| Backend + frontend IPC | `/ipc-message-pair Module MessageType ...` |
| Batch SQL operation | `/batch-operation Module Op EntityType Params` |
| DI registration | `/service-registration Module Interface Impl Lifecycle` |

The **Note** module (`RisottoDesktop/Modules/Note` + `RisottoDesktop.Client/src/modules/note`) is the
worked example for all of the above.

### Discovery Tools (mandatory first step — see Section 0)
- `/doc-loader "task" scope` — routes to relevant docs
- `/skill-loader "task"` — routes to relevant code-gen skills
- `/pattern-finder PatternType Module` — gives Glob/Grep commands for existing patterns

### After Finishing
1. Write tests · 2. Build succeeds · 3. Run `/post-feature` for non-trivial changes
4. **Evolve the system** — record multi-file wiring chains in `.claude/rules/{pattern}.md`
5. Ask user: "Ready to commit?"

---

## 5. Running & Building

- **Dev (both servers):** `npm install` at the repo root, then `npm start` (runs Vite + the .NET
  backend together; the backend uses the Vite dev server at `http://localhost:3000`).
- **Production build:** `npm run build` (client → backend) or `./build-production.ps1`.
- Detailed setup → [docs/core/DEVELOPMENT.md](docs/core/DEVELOPMENT.md).

---

## 6. Rules & Memory

- **Project rules** → `.claude/rules/*.md` (repo-committed). Save conventions/corrections here.
- **Global memory** → `~/.claude/...` (personal/user-specific only).
