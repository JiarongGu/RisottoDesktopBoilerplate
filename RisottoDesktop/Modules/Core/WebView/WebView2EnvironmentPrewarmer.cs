using Microsoft.Web.WebView2.Core;

namespace RisottoDesktop.Modules.Core.WebView;

/// <summary>
/// Pre-creates the shared <see cref="CoreWebView2Environment"/> as early as possible during startup.
///
/// Spawning the WebView2 browser process (<see cref="CoreWebView2Environment.CreateAsync"/>) costs
/// ~1–2s of cold-start time and needs no UI control or message loop. By kicking it off right after
/// WinForms init — before DI build, migrations, and form creation — it runs concurrently with the
/// rest of startup, so by the time a session calls <see cref="GetAsync"/> the environment is usually
/// already warm (≈0ms wait).
///
/// The environment is cached as a single <see cref="Task"/> behind a lock, so <see cref="Begin"/>
/// (fire-and-forget) and <see cref="GetAsync"/> (await) share the exact same instance. This is the
/// single biggest cold-start win for a WebView2 app — see the sibling D3dxSkinManager project.
/// </summary>
public static class WebView2EnvironmentPrewarmer
{
    private static readonly object _lock = new();
    private static Task<CoreWebView2Environment>? _task;

    /// <summary>Fire-and-forget: start creating the environment now, discard the awaitable.</summary>
    public static void Begin(string baseDirectory) => _ = GetAsync(baseDirectory);

    /// <summary>
    /// Get (or start) the shared environment. Idempotent — repeated calls return the same cached task.
    /// </summary>
    public static Task<CoreWebView2Environment> GetAsync(string baseDirectory)
    {
        lock (_lock)
        {
            return _task ??= CreateAsync(baseDirectory);
        }
    }

    private static Task<CoreWebView2Environment> CreateAsync(string baseDirectory)
    {
        var userDataFolder = Path.Combine(baseDirectory, "data", "webview2");
        Directory.CreateDirectory(userDataFolder);

        var options = new CoreWebView2EnvironmentOptions
        {
            AdditionalBrowserArguments = BuildBrowserArguments()
        };

        Console.WriteLine($"[Startup] WebView2 environment prewarm started (userData: {userDataFolder})");
        return CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: userDataFolder,
            options: options);
    }

    /// <summary>
    /// Tuned Chromium flags for fast, quiet startup.
    ///
    /// IMPORTANT: each of <c>--enable-features</c> / <c>--disable-features</c> may appear ONLY ONCE.
    /// Chromium keeps only the LAST occurrence of a given switch and silently drops the earlier ones,
    /// so all feature names MUST be comma-joined into a single switch. (A previous version split these
    /// across three separate <c>--enable-features=</c> flags, which silently disabled IsolatedCodeCache.)
    ///
    /// Deliberately NOT set: <c>--js-flags=--no-lazy --always-opt</c>. Those force eager compilation /
    /// optimization of all JS up front, which measurably REGRESSES cold start (verified in the sibling
    /// D3dxSkinManager project). V8 code caching below gives the win without the eager-compile cost.
    /// </summary>
    private static string BuildBrowserArguments()
    {
        var enableFeatures = string.Join(",",
            "msWebView2EnableDraggableRegions",
            "IsolatedCodeCache",   // persist V8 bytecode in the user-data folder across runs
            "msWebView2CodeCache", // WebView2's own code cache for the embedded bundle
            "ScriptStreaming");    // start compiling scripts while they download

        var disableFeatures = string.Join(",",
            "msSmartScreenProtection",
            "TranslateUI");

        return string.Join(" ",
            $"--enable-features={enableFeatures}",
            $"--disable-features={disableFeatures}",
            // GPU / rendering
            "--enable-gpu-rasterization",
            "--enable-zero-copy",
            "--enable-accelerated-2d-canvas",
            "--enable-hardware-overlays",
            "--force-color-profile=srgb",
            "--enable-lazy-image-loading",
            // keep the renderer responsive (no throttling/backgrounding of our single window)
            "--disable-background-timer-throttling",
            "--disable-renderer-backgrounding",
            "--disable-ipc-flooding-protection",
            "--disable-gpu-driver-bug-workarounds",
            // kill background chatter we don't use — quieter, faster, more private
            "--disable-component-update",
            "--disable-default-apps",
            "--disable-domain-reliability",
            "--disable-sync",
            "--disable-background-networking",
            "--disable-breakpad",
            "--no-first-run",
            "--no-default-browser-check");
    }
}
