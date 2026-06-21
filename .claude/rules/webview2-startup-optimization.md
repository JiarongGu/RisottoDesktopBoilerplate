# WebView2 Startup Optimization

The single biggest cold-start cost in this app is spawning the WebView2 browser process
(`CoreWebView2Environment.CreateAsync`, ~1–2s). It needs no UI control or message loop, so it is
**prewarmed in parallel** with the rest of startup. This is a fixed multi-file chain — keep it intact.

## The chain

1. **`Modules/Core/WebView/WebView2EnvironmentPrewarmer.cs`** — static, owns the environment:
   - `Begin(baseDir)` (fire-and-forget) + `GetAsync(baseDir)` (await), sharing ONE cached
     `Task<CoreWebView2Environment>` behind a lock (idempotent).
   - Owns the user-data folder (`{baseDir}/data/webview2`) and the Chromium flag list — **single
     source of truth**. Do not build environment options anywhere else.
2. **`Infrastructure/ApplicationBootstrapper.cs`** — calls `WebView2EnvironmentPrewarmer.Begin(appEnv.BaseDirectory)`
   immediately after `InitializeWinForms()`, **before** `host.InitializeServices()` (DI build) and
   form creation. That overlaps the spawn with everything else.
3. **`Modules/Core/WebView/WebViewInitializer.InitAsync()`** — awaits
   `WebView2EnvironmentPrewarmer.GetAsync(_baseDirectory)` (usually ≈0ms) instead of creating its own
   environment, then `EnsureCoreWebView2Async(env)`.
4. **`Infrastructure/ApplicationHost.OnFormLoad`** — runs eager-load (`Task.Run`) concurrently with
   the session/controller spawn (`max()` not `sum()`); the splash `Progress<>` is built on the UI
   thread so its callback marshals back safely. `[Startup]` Stopwatch lines mark each phase.

## Chromium flag gotcha (CRITICAL)

`--enable-features` / `--disable-features` may each appear **only once** on the command line.
Chromium keeps the **last** occurrence of a switch and silently drops earlier ones. Splitting feature
names across multiple `--enable-features=` flags silently disables all but the last group (this is
how `IsolatedCodeCache` got dropped before). **Comma-join all feature names into a single switch.**

Also: do **not** add `--js-flags=--no-lazy --always-opt`. Forcing eager compile/optimize measurably
*regresses* cold start (verified in the sibling D3dxSkinManager). V8 code caching
(`IsolatedCodeCache` + `msWebView2CodeCache`) gives the win without the eager-compile cost.

## If you must change flags

Edit ONLY `WebView2EnvironmentPrewarmer.BuildBrowserArguments()`. Keep the one-switch rule.
