# Frontend Test & Lint Toolchain (Jest + ESLint)

`RisottoDesktop.Client` runs Jest (RTL) and ESLint. Both are wired so they coexist with Vite.

## Commands
- `npm test` — Jest (jsdom + React Testing Library).
- `npm run lint` — ESLint over `src` (`--ext ts,tsx`).
- `npm run build` — `tsc && vite build` (unchanged; uses esbuild, not babel).

## How it's wired (don't fight these)
- **Jest** uses **babel-jest** via `babel.config.cjs` (presets: env(node current) + react(automatic) +
  typescript; plugin `babel-plugin-transform-vite-meta-env` so `import.meta.env.DEV` → `process.env`).
  `jest.config.cjs`: jsdom, `setupFilesAfterEnv: src/setupTests.ts`, CSS → `identity-obj-proxy`,
  `transformIgnorePatterns` allow-lists ESM deps (`uuid`, `lodash-es`, `nanoid`).
- **Vite ignores babel.config.cjs**: `vite.config.ts` sets `react({ babel: { babelrc:false, configFile:false } })`.
  So Vite keeps using esbuild; babel is Jest-only. Do not remove that option or Vite picks up the
  babel config.
- **setupTests.ts** polyfills jsdom gaps: `matchMedia` and `scrollIntoView` (components/antd need them).
- **ESLint** is **flat config** (`eslint.config.mjs`, ESLint 10 — eslintrc/`eslintConfig` is gone).
  Uses `typescript-eslint` (meta pkg: `tseslint.parser` + `tseslint.plugin`) + `eslint-plugin-react-hooks` +
  `globals`. The only enforced rule is the **antd boundary** (`no-restricted-imports`, "warn"),
  re-allowed under `src/shared/components/visual/**`. ~36 warn-level hits today (legacy direct-antd
  imports) — migrate incrementally; see [[ui-component-layers]]. `lint` script is `eslint src` (flat
  config has no `--ext`). Run `eslint src --fix` to drop dead `eslint-disable` directives.
- Do **NOT** use `--legacy-peer-deps`. Everything is pinned to latest mutually-compatible versions so a
  bare `npm install` resolves cleanly (the old eslint-8-vs-vite-plugin-checker conflict is gone with
  ESLint 10).

## Build toolchain — Vite 8 / rolldown gotchas (the upgrade that bit)
Vite 8 bundles with **rolldown (Rust)**, not esbuild. Three things rolldown is stricter about:
- **Invalid UTF-8 is fatal.** esbuild silently tolerated corrupted bytes (e.g. truncated emoji in
  comments); rolldown errors `stream did not contain valid UTF-8`. Keep source files clean UTF-8.
- **`transformWithEsbuild` needs esbuild installed separately** — Vite 8 dropped the bundled copy, so
  `esbuild` is now an explicit devDependency.
- **`rollupOptions.output.manualChunks` must be a FUNCTION**, not an object (object form warns and is
  ignored). `vite-tsconfig-paths` is removed — Vite resolves tsconfig paths natively (and this repo
  uses none; only the `@` alias in `vite.config.ts`).
- TypeScript 6 rejects Node globals in browser code: use `ReturnType<typeof setTimeout>` (not
  `NodeJS.Timeout`) and `import.meta.env.DEV` (not `process.env.NODE_ENV`).

## Mocking gotcha (the ipc barrel)
`src/shared/services/ipc/index.ts` re-exports service singletons via `export *`. Jest **auto-mock does
NOT survive that re-export** (the singleton comes through `undefined`). Mock the underlying file with an
**explicit factory**, and include the class the barrel constructs:
```ts
jest.mock('../../services/ipc/settingsService', () => ({
  SettingsService: jest.fn(),                 // barrel does `new SettingsService()`
  settingsService: { getGlobalSettings: jest.fn(), updateGlobalSetting: jest.fn() },
}));
```

## Quarantined stale suites (TODO — modernize, then un-skip)
These were copied from the source app and assert OLD behavior; they `describe.skip` with a TODO:
- `ThemeContext.test.tsx` / `TooltipSystem.test.tsx` — assert a direct-IPC provider with
  retry/optimistic/rollback; current providers are `settingsStore`(Zustand)-based.
- `settingsFileService.test.ts` — asserts the old positional `sendMessage('SETTING','GET_FILE',payload)`
  API; current call passes a single object.
Removed: `App.test.tsx` (CRA-default "learn react" stub).
