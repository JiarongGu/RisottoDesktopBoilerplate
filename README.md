# RisottoDesktop

**A boilerplate for building .NET 10 + React 19 desktop apps** — WinForms host, WebView2 UI,
type-safe IPC, dependency injection, an event bus, i18n, profiles, settings, theming, and a
shared Ant Design component library. Comes with one end-to-end example feature (**Notes**) and
a full set of Claude Code skills/docs for AI-assisted, convention-driven development.

[![.NET](https://img.shields.io/badge/.NET-10.0-purple)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![React](https://img.shields.io/badge/React-19-61DAFB)](https://react.dev/)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

---

## 🏗️ Architecture

```
┌─────────────────────────────────┐
│   RisottoDesktop.exe             │
│   (Desktop Application)          │
└─────────────────────────────────┘
          ┌─────┴─────┐
    ┌─────▼─────┐ ┌───▼───────┐
    │  Frontend │ │  Backend  │
    │  (React)  │◄┤  (.NET)   │
    │  WebView2 │ │  WinForms │
    └───────────┘ └───────────┘
                      │
                ┌─────┴──────┐
            ┌───▼────┐  ┌────▼────┐
            │ SQLite │  │  Files  │
            │ (opt.) │  │ (data)  │
            └────────┘  └─────────┘
```

- **Backend (.NET 10):** WebView2 host, IPC message dispatcher + middleware, `Microsoft.Extensions.DependencyInjection`, `IMemoryCache`, SQLite via Dapper + FluentMigrator, an EventBus that pushes events to the UI.
- **Frontend (React 19):** Zustand state, Ant Design 6, TypeScript 5.9, Vite 7, typed IPC client, i18next.
- **Design principles:** module-based, type-safe end-to-end, event-driven, facades-thin / services-own-logic.

### Single-context & the workspace seam
The boilerplate is **single-context** (no profile system). Anything that needs a location on
disk — the SQLite database, files — resolves it from `IWorkspaceContext` (default root
`{baseDir}/data`, database `app.db`), never a hard-coded path. That's the **attach/detach seam**:
add a profile system later by registering a per-profile `IWorkspaceContext` + a routing middleware,
with **no changes** to the subsystems. See
[docs/architecture/WORKSPACE_AND_ADDING_PROFILES.md](docs/architecture/WORKSPACE_AND_ADDING_PROFILES.md).

### The Note example
A complete feature you can read top-to-bottom and copy — it exercises the whole stack including
the SQLite database model (migration → Dapper repository → service → facade → IPC → store → view):

| Layer | Path |
|-------|------|
| Backend model / service / facade / DI | `RisottoDesktop/Modules/Note/` |
| DB migration (FluentMigrator) | `RisottoDesktop/Modules/Fluent/Migrations/202605300001_CreateNotesTable.cs` |
| Backend errors + i18n | `RisottoDesktop/Modules/Core/Constants/ErrorCodes.cs`, `RisottoDesktop/Languages/*.json` |
| Frontend typed IPC client | `RisottoDesktop.Client/src/shared/services/ipc/noteService.ts` |
| Frontend store / operations / view | `RisottoDesktop.Client/src/modules/note/` |
| Example tests (service + DB repo) | `RisottoDesktop.Tests/Modules/Note/` |

Delete the Note module (backend + frontend), its migration, and its `UseNoteFacade`/`AddNoteServices`
wiring in `ApplicationHost.cs` when you start your own app.

---

## 🚀 Quick Start

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) · [Node.js 18+](https://nodejs.org/) · Windows 10/11 with WebView2.

```bash
# 1. Install everything (root tooling + React client deps)
npm install

# 2. Run the backend + Vite dev server together
npm start
```

`npm start` launches the Vite dev server on port 3000 and then the .NET backend (with
`ASPNETCORE_ENVIRONMENT=Development`), which loads the UI from the dev server with hot reload.

In **VS Code**: run the **`start`** task (Terminal → Run Task → `start`, it's the default build
task) or press <kbd>F5</kbd> to debug the backend (the `start:web` Vite task launches first).

### Build for production

```bash
npm run build        # builds the client, copies it into the backend, builds the backend
# or
./build-production.ps1
```

---

## 🤖 AI-Assisted Development

This repo is set up for [Claude Code](https://claude.com/claude-code). The conventions are
codified as **skills** (`.claude/skills/`), **rules** (`.claude/rules/`), and **docs** (`docs/`),
and enforced by [CLAUDE.md](CLAUDE.md). Don't hand-write a service/facade/IPC/component/error —
generate it with the matching skill so it follows the architecture:

| Building | Skill |
|----------|-------|
| Backend service | `/backend-service` |
| IPC facade | `/backend-facade` |
| Frontend IPC service | `/ipc-service` |
| React component | `/react-component` |
| Error + i18n | `/error-with-i18n` |
| DI registration | `/service-registration` |

Start any task with `/doc-loader`, `/skill-loader`, `/pattern-finder`, `/caveman` (see CLAUDE.md §0).

---

## 📚 Documentation

- **[CLAUDE.md](CLAUDE.md)** — mandatory rules (auto-loaded) ⭐
- **[docs/AI_GUIDE.md](docs/AI_GUIDE.md)** — primary reference for AI-assisted development
- **[docs/core/DEVELOPMENT.md](docs/core/DEVELOPMENT.md)** — setup & contributing
- **[docs/architecture/](docs/architecture/)** — system design (IPC, events, modules, services, plugins)
- **[docs/KEYWORDS_INDEX.md](docs/KEYWORDS_INDEX.md)** — fast file lookup

> The architecture docs were written for a larger app built on this same framework; they describe
> the framework accurately. Treat any domain-specific examples (mods, categories) as illustrations
> of the patterns — your features replace them.

---

## 📁 Repository Layout

```
RisottoDesktop/            .NET backend (WinForms + WebView2 host, modules, IPC)
RisottoDesktop.Client/     React + TypeScript + Vite frontend
RisottoDesktop.Launcher/   Native C++ bootstrapper (auto-installs the .NET runtime)
RisottoDesktop.Tests/      xUnit test project (framework + Note examples)
docs/                      Architecture, how-to, and AI-assistant docs
.claude/                   Claude Code skills, rules, settings
package.json               Root scripts: npm install (all) + npm start (both servers)
```

---

## 📄 License

MIT — see [LICENSE](LICENSE).
