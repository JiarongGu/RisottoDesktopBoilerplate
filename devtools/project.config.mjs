// project.config.mjs — the ONLY project-specific inputs for the devtools toolkit.
//
// Everything under scripts/ is generic (lifecycle, CDP drive/capture, occlusion-immune window capture,
// native input). To reuse this toolkit on another desktop app, copy the whole devtools/ folder and edit
// ONLY this file — paths, the CDP port, the Vite URL match, the dev-interceptor global, and the
// "open"/review selectors. Nothing else should need to change.
//
// This is the canonical RisottoDesktop config. Stack: WebView2 + WinForms + React + .NET 10.

export default {
  name: 'RisottoDesktop',
  /** Short slug used to prefix capture filenames (devtools/screenshots/<slug>-<ts>-<label>.png). */
  shotPrefix: 'risotto',
  /** Process/window name for capture (shot --proc) and taskkill (app kill). The .exe base name minus ".exe". */
  processName: 'RisottoDesktop',
  /** Repo-relative path to the built exe (app-dev launches + kills this; locks the DLL during build).
   *  No <AssemblyName> override in RisottoDesktop.csproj → the exe is named after the project. */
  exe: 'RisottoDesktop/bin/Debug/net10.0-windows/RisottoDesktop.exe',
  /** Backend project to build (app rebuild). */
  csproj: 'RisottoDesktop/RisottoDesktop.csproj',
  /** Root under which drive-cdp `grab` searches for native bitmap dumps (bin/**/data/logs/*.png).
   *  RisottoDesktop has no native overlay/chrome dumps today; `grab` stays available for future use. */
  binDir: 'RisottoDesktop/bin',
  /** Frontend dir (cwd for `app tsc` / `app test`). */
  clientDir: 'RisottoDesktop.Client',
  /** FALLBACK CDP remote-debugging port. The toolkit normally RANDOMIZES the CDP port per launch
   *  (app-dev picks one in 9300–9999, persists it to devtools/.cdp-port; check/cdp/review read that).
   *  This value is only used when no port was persisted and none was passed explicitly. */
  cdpPort: 9333,
  /** CDP page URL substring identifying the app page. In dev the app loads the Vite server at
   *  http://localhost:3000 (see RisottoDesktop.Client/vite.config.ts → server.port). Match on the port. */
  viteUrlMatch: '3000',
  /** The dev-only IPC/event interceptor global (RisottoDesktop.Client/src/shared/services/devInterceptor.ts,
   *  DEV builds only — installs window.__app). drive-cdp `ipc`/`events`/`iplog` call window[devGlobal]. */
  devGlobal: '__app',
  /** drive-cdp `open` clicks this element (+ a few ancestors). TUNE to this app's primary "open" action.
   *  RisottoDesktop's worked example is the Note module — adjust to its card/list-item selector. */
  playSelector: '.note-card, [class*="note-card"], [class*="card"]',
  /** review tabs: the left-nav labels the regression sweep visits. TUNE to this app's actual tab labels. */
  reviewTabs: ['Note', 'Settings'],
  /** app-dev debug flags → the env var each sets on the launched app. None defined for this app yet.
   *  Shape: { '--myflag': 'MY_ENV_VAR' } (bare flag → '1') or { '--mode=': 'MY_MODE' } (value flag). */
  debugFlags: {},
  /** Env to launch in dev mode (loads the live Vite server, not the embedded prod bundle).
   *  RisottoDesktop's WebViewInitializer treats ASPNETCORE_ENVIRONMENT=Development as dev mode. */
  devEnv: { ASPNETCORE_ENVIRONMENT: 'Development' },
};
