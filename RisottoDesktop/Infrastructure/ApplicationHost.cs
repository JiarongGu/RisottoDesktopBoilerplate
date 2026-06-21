using System.Diagnostics;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Extensions.DependencyInjection;
using RisottoDesktop.Modules.Core;
using RisottoDesktop.Modules.System;
using RisottoDesktop.Modules.Note;
using RisottoDesktop.Modules.Jobs;
using RisottoDesktop.Modules.Jobs.Services;
using RisottoDesktop.Modules.Download;
using RisottoDesktop.Modules.SqliteAdmin;
using RisottoDesktop.Modules.Update;
using RisottoDesktop.Modules.Ai;
using RisottoDesktop.Modules.Fluent;
using RisottoDesktop.Modules.Fluent.Services;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Models;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Setting;
using RisottoDesktop.Modules.Setting.Services;
using RisottoDesktop.Modules.Core.WebView;
using RisottoDesktop.Modules.Core.Utilities;

namespace RisottoDesktop.Infrastructure;

/// <summary>
/// Main application host that manages the form and WebView2
/// </summary>
public class ApplicationHost
{
    // Session management
    private IWebViewSessionManager _sessionManager = null!;
    private const string MAIN_SESSION_ID = "main";

    // Main window components
    private Form _mainForm = null!;
    private WebView2 _webView = null!;
    private SplashScreenPanel? _splashScreenPanel;

    // Shared services
    private ServiceProvider _serviceProvider = null!;
    private IPerformanceMonitor _performanceMonitor = null!;
    private IWindowStateService _windowStateService = null!;
    private ILogHelper _logger;
    private readonly IAppEnvironment _environment;

    // Throttle form resize events to improve performance
    private WinFormsDebounce? _resizeDebounce;

    public ApplicationHost(IAppEnvironment environment, ILogHelper logHelper)
    {
        _logger = logHelper;
        _environment = environment;
    }

    public Form MainForm => _mainForm;

    /// <summary>
    /// Initialize services before creating the form (for early window state loading)
    /// </summary>
    public void InitializeServices()
    {
        _logger.Info("Initializing services early for window state...", "Host");
        var services = new ServiceCollection();

        // Register IAppEnvironment as interface for DI
        services.AddSingleton(_environment);

        // Create EmbeddedResourceProvider immediately to start background preloading
        // This happens BEFORE ConfigureServices, so preloading starts as early as possible
        var embeddedResourceProvider = new EmbeddedResourceProvider();
        services.AddSingleton<IEmbeddedResourceProvider>(embeddedResourceProvider);

        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Update logger and get window state service
        _logger = _serviceProvider.GetRequiredService<ILogHelper>();
        _windowStateService = _serviceProvider.GetRequiredService<IWindowStateService>();

        _logger.Info("Services initialized", "Host");
    }

    /// <summary>
    /// Show splash screen panel overlay
    /// </summary>
    private void ShowSplashScreen()
    {
        // Default to dark theme (most users prefer dark)
        // Theme will be loaded properly when WebView initializes
        _splashScreenPanel = new SplashScreenPanel(true);
        _splashScreenPanel.UpdateStatus("Initializing application...");

        _logger.Info("Splash screen panel created (dark theme default)", "Host");
    }


    /// <summary>
    /// Create and configure the main application form
    /// </summary>
    public void CreateMainForm()
    {
        _logger.Info("Creating main form...", "Host");

        // Create splash screen panel (will be added after form is ready)
        ShowSplashScreen();

        // Load window state BEFORE creating the form to prevent visual jump
        var (width, height, x, y, maximized) = _windowStateService.LoadWindowStateAsync().GetAwaiter().GetResult();

        // Suspend layout during form creation for better performance
        _mainForm = new OptimizedForm();
        _mainForm.SuspendLayout();

        _mainForm.Text = "RisottoDesktop";

        // Set window icon from embedded resource
        try
        {
            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            using var iconStream = assembly.GetManifestResourceStream("RisottoDesktop.favicon.ico");
            if (iconStream != null)
            {
                _mainForm.Icon = new Icon(iconStream);
                _logger.Info("Window icon loaded from embedded resource", "Host");
            }
            else
            {
                _logger.Warn("Embedded icon resource not found", "Host");
            }
        }
        catch (Exception ex)
        {
            _logger.Warn($"Failed to load window icon: {ex.Message}", "Host");
        }

        // Apply loaded window state immediately
        _mainForm.Width = width;
        _mainForm.Height = height;
        _mainForm.MinimumSize = new Size(800, 600); // Enforce minimum window size
        _mainForm.StartPosition = FormStartPosition.Manual;
        _mainForm.BackColor = Color.FromArgb(26, 26, 26); // Match WebView2 background

        // Apply position if saved and valid
        if (x.HasValue && y.HasValue)
        {
            if (_windowStateService.IsPositionValid(x.Value, y.Value, width, height, _mainForm))
            {
                _mainForm.Left = x.Value;
                _mainForm.Top = y.Value;
                _logger.Info($"Applied saved window position: ({x.Value}, {y.Value})", "Host");
            }
            else
            {
                CenterFormOnScreen();
                _logger.Info("Saved position invalid, centered on screen", "Host");
            }
        }
        else
        {
            CenterFormOnScreen();
            _logger.Info("No saved position, centered on screen", "Host");
        }

        // Apply maximized state
        if (maximized)
        {
            _mainForm.WindowState = FormWindowState.Maximized;
            _logger.Info("Applied maximized state", "Host");
        }

        // Create WebView2 control
        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(26, 26, 26) // Prevent white flash
        };

        _mainForm.Controls.Add(_webView);

        // Add splash screen panel on top of WebView
        if (_splashScreenPanel != null)
        {
            _mainForm.Controls.Add(_splashScreenPanel);
            _splashScreenPanel.BringToFront();
            _logger.Info("Splash screen panel added to form", "Host");
        }

        // Wire up form events
        _mainForm.Load += OnFormLoad;
        _mainForm.FormClosed += OnFormClosed;
        _mainForm.Resize += OnFormResize;

        // Note: File drops are handled by DropZoneManager with transparent overlays
        // positioned by the frontend to match web elements exactly

        // Resume layout after all controls are added
        _mainForm.ResumeLayout(false);
        _mainForm.PerformLayout();

        // Set the main form reference in FormInteractionService for dialog blocking
        var formInteractionService = _serviceProvider.GetRequiredService<IFormInteractionService>();
        formInteractionService.SetMainForm(_mainForm);

        _logger.Info("Main form created with double buffering enabled", "Host");
    }

    /// <summary>
    /// Initialize all components when form loads
    /// </summary>
    private async void OnFormLoad(object? sender, EventArgs e)
    {
        var startupTimer = Stopwatch.StartNew();
        try
        {
            _logger.Info("Form loaded, initializing components...", "Host");

            // Services already initialized in InitializeServices(), just get remaining dependencies
            _performanceMonitor = _serviceProvider.GetRequiredService<IPerformanceMonitor>();

            // Track WebView2 initialization performance
            _performanceMonitor.StartOperation("WebView2.Initialize");

            // Run database migrations so the workspace schema is current before any
            // repository touches the database.
            await RunDatabaseMigrationsAsync();
            Console.WriteLine($"[Startup] Migrations done at {startupTimer.ElapsedMilliseconds}ms");

            // Configure global MessageDispatcher pipeline (singleton, shared across all sessions)
            _logger.Info("Configuring global message dispatcher...", "Host");
            ConfigureMessagePipeline();

            // Re-queue any jobs interrupted by the previous close/crash (Process Manager continuity).
            await ResumeInterruptedJobsAsync();

            // Build the splash progress reporter HERE, on the UI thread, so its callback marshals
            // splash updates back to the UI thread even though eager-loading runs on the pool below.
            var eagerProgress = new Progress<EagerLoadingProgress>(p =>
            {
                _splashScreenPanel?.UpdateStatus(p.Operation);
                _logger.Verbose($"Eager loading: {p.Operation} ({p.Percent}%)", "Host");
            });

            // Overlap the two big remaining costs: cache-warming (eager load) and the WebView2
            // controller spawn (session create) are independent, so run them concurrently instead
            // of serially — wall-clock becomes max() rather than sum(). Eager-load is offloaded to
            // the pool so it never competes with the UI thread driving the controller spawn.
            var eagerTask = Task.Run(() => PerformEagerLoadingAsync(eagerProgress));

            // Get Session Manager from DI
            _logger.Info("Getting session manager from DI...", "Host");
            _sessionManager = _serviceProvider.GetRequiredService<IWebViewSessionManager>();

            // Create main WebView session (awaits the prewarmed WebView2 environment)
            await CreateMainSessionAsync();
            Console.WriteLine($"[Startup] WebView session ready at {startupTimer.ElapsedMilliseconds}ms");

            // Make sure eager-loading finished too before declaring startup complete.
            await eagerTask;

            _performanceMonitor.StopOperation("WebView2.Initialize");
            Console.WriteLine($"[Startup] All components initialized at {startupTimer.ElapsedMilliseconds}ms");

            // Subscribe to window state reset events
            var eventBus = _serviceProvider.GetRequiredService<IEventBus>();
            eventBus.Subscribe(ModuleNames.SETTING, SettingEvents.WINDOW_STATE_RESET, async (eventMessage) =>
            {
                _logger.Info("Received window state reset event", "Host");
                await HandleWindowStateResetAsync(eventMessage);
            });

            _logger.Info("All components initialized", "Host");
        }
        catch (Exception ex)
        {
            _logger.Error($"Initialization error: {ex.Message}", "Host", ex);

            MessageBox.Show(
                $"Failed to initialize application:\n\n{ex.Message}",
                "Initialization Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Create and start the main WebView session
    /// </summary>
    private async Task CreateMainSessionAsync()
    {
        _logger.Info("Creating main WebView session...", "Host");

        var session = _sessionManager.Create(MAIN_SESSION_ID, () =>
        {
            var schemeHandler = _serviceProvider.GetRequiredService<ICustomSchemeHandler>();

            // Create session with splash screen - it will automatically register session-specific routes
            var newSession = new WebViewSession(
                MAIN_SESSION_ID,
                _webView,
                _logger,
                _serviceProvider,
                schemeHandler,
                _mainForm,
                _splashScreenPanel  // Pass splash screen to session
            );
            return newSession;
        });

        await session.StartAsync();

        _logger.Info("Main WebView session created and started", "Host");
    }

    /// <summary>
    /// Center the form on the primary screen
    /// </summary>
    private void CenterFormOnScreen()
    {
        var screen = Screen.PrimaryScreen;
        if (screen != null)
        {
            var workingArea = screen.WorkingArea;
            _mainForm.Left = workingArea.Left + (workingArea.Width - _mainForm.Width) / 2;
            _mainForm.Top = workingArea.Top + (workingArea.Height - _mainForm.Height) / 2;
        }
    }

    /// <summary>
    /// Handle window state reset event from SettingsFacade
    /// </summary>
    private Task HandleWindowStateResetAsync(EventMessage eventMessage)
    {
        try
        {
            var data = eventMessage.Payload as dynamic;
            if (data == null)
            {
                _logger.Warn("Window state reset event received with no data", "Host");
                return Task.CompletedTask;
            }

            int width = data.Width;
            int height = data.Height;

            _logger.Info($"Applying window state reset: {width}x{height}", "Host");

            // Apply changes on UI thread
            if (_mainForm.InvokeRequired)
            {
                _mainForm.Invoke(() => ApplyWindowStateReset(width, height));
            }
            else
            {
                ApplyWindowStateReset(width, height);
            }

            _logger.Info("Window state reset applied successfully", "Host");
        }
        catch (Exception ex)
        {
            _logger.Error($"Failed to apply window state reset: {ex.Message}", "Host", ex);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Apply window state reset to the form (must be called on UI thread)
    /// </summary>
    private void ApplyWindowStateReset(int width, int height)
    {
        // Reset to normal state first if maximized
        if (_mainForm.WindowState == FormWindowState.Maximized)
        {
            _mainForm.WindowState = FormWindowState.Normal;
        }

        // Apply size
        _mainForm.Width = width;
        _mainForm.Height = height;

        // Center the window on primary screen
        CenterFormOnScreen();

        _logger.Info($"Window reset to {width}x{height} and centered", "Host");
    }

    /// <summary>
    /// Handle form resize to optimize WebView2 rendering
    /// Debounced to reduce excessive layout operations during rapid resize
    /// </summary>
    private void OnFormResize(object? sender, EventArgs e)
    {
        // Initialize debounce on first use
        _resizeDebounce ??= new WinFormsDebounce(50); // 50ms debounce

        // Debounce the layout operations to avoid excessive reflows during drag-resize
        _resizeDebounce.Execute(() =>
        {
            // Suspend WebView2 layout during resize for smoother performance
            if (_webView?.IsHandleCreated == true && _mainForm.WindowState != FormWindowState.Minimized)
            {
                _webView.SuspendLayout();
                _webView.ResumeLayout(false);
            }
        });
    }

    /// <summary>
    /// Clean up when form closes
    /// </summary>
    private void OnFormClosed(object? sender, FormClosedEventArgs e)
    {
        _logger.Info("Form closed, cleaning up...", "Host");

        try
        {
            // Save window state
            if (_windowStateService != null)
            {
                try
                {
                    _windowStateService.SaveWindowStateAsync(_mainForm).Wait();
                    _logger.Info("Window state saved", "Host");
                }
                catch (Exception ex)
                {
                    _logger.Error($"Failed to save window state: {ex.Message}", "Host", ex);
                }
            }

            // Dispose all WebView sessions
            if (_sessionManager != null)
            {
                _sessionManager.Remove(MAIN_SESSION_ID);
                _logger.Info("All sessions disposed", "Host");
            }

            // Dispose service provider
            if (_serviceProvider != null)
            {
                _serviceProvider.Dispose();
                _logger.Info("Service provider disposed", "Host");
            }

            // Dispose resize debounce
            _resizeDebounce?.Dispose();

            _logger.Info("Cleanup completed", "Host");
        }
        catch (Exception ex)
        {
            _logger?.Error($"Error during cleanup: {ex.Message}", "Host", ex);
        }
    }


    /// <summary>
    /// Configure application services
    /// </summary>
    private void ConfigureServices(IServiceCollection services)
    {
        _logger?.Info("Configuring services...", "Host");

        // Note: EmbeddedResourceProvider is registered in InitializeServices() before ConfigureServices
        // to enable early background preloading of embedded resources

        // Register global facades and infrastructure
        services.AddCoreServices();
        services.AddSettingServices();
        services.AddSystemServices();

        // Database layer (FluentMigrator + SQLite). Workspace-scoped, not profile-scoped.
        services.AddFluentMigrationServices();

        // Process system: durable job queue (Process Manager) + HTTP download service.
        // Feature modules contribute job handlers via services.AddJobHandler<T>().
        services.AddJobServices();
        services.AddDownloadServices();

        // Built-in SQLite management UI (read-only DB inspector).
        services.AddSqliteAdminServices();

        // Two-phase staged auto-update.
        services.AddUpdateServices();

        // AI engine (cloud LLM providers + chat + endpoint registry).
        services.AddAiServices();

        // Example feature module (boilerplate). Replace/extend with your own modules.
        services.AddNoteServices();

        _logger?.Info("Services configured", "Host");
    }

    /// <summary>
    /// Run database migrations for the current workspace at startup.
    /// </summary>
    private async Task RunDatabaseMigrationsAsync()
    {
        try
        {
            _logger.Info("Running database migrations...", "Host");
            var migrationService = _serviceProvider.GetRequiredService<IDatabaseMigrationService>();
            await migrationService.RunStartupMigrationsAsync();
            _logger.Info("Database migrations complete", "Host");
        }
        catch (Exception ex)
        {
            _logger.Error($"Database migration failed: {ex.Message}", "Host", ex);
            throw; // schema must be valid before the app continues
        }
    }

    /// <summary>
    /// Re-queue jobs that were running/queued when the app last closed, so the durable job queue
    /// (Process Manager) resumes work after a restart or crash.
    /// </summary>
    private async Task ResumeInterruptedJobsAsync()
    {
        try
        {
            var jobService = _serviceProvider.GetRequiredService<IJobService>();
            await jobService.ResumeInterruptedAsync();
        }
        catch (Exception ex)
        {
            // Non-critical — a failed resume shouldn't block startup.
            _logger.Warn($"Resuming interrupted jobs failed (non-critical): {ex.Message}", "Host");
        }
    }

    /// <summary>
    /// Configure the global singleton message dispatcher pipeline
    /// </summary>
    private void ConfigureMessagePipeline()
    {
        var dispatcher = _serviceProvider.GetRequiredService<MessageDispatcher>();
        _logger.Info("Configuring global message dispatcher pipeline...", "Host");

        // Add error handling middleware (first in pipeline)
        dispatcher.UseErrorHandler();

        // Add logging middleware
        dispatcher.UseLogging();

        // NOTE (re-adding profiles): insert a profile-routing middleware here, before the
        // global facades, to route messages carrying a ProfileId to profile-scoped services.

        // Register global facade handlers
        dispatcher.UseSettingsFacade(_serviceProvider);
        dispatcher.UseSystemFacade(_serviceProvider);

        // Process system (durable jobs + downloads).
        dispatcher.UseJobFacade(_serviceProvider);
        dispatcher.UseDownloadFacade(_serviceProvider);

        // Built-in SQLite management UI.
        dispatcher.UseSqliteAdminFacade(_serviceProvider);

        // Two-phase staged auto-update.
        dispatcher.UseUpdateFacade(_serviceProvider);

        // AI engine.
        dispatcher.UseAiFacade(_serviceProvider);

        // Example feature module (boilerplate). Replace/extend with your own modules.
        dispatcher.UseNoteFacade(_serviceProvider);

        // Note: Session-specific routes (APP/WEBVIEW_READY, DROP_ZONE)
        // are registered by each WebViewSession in its constructor automatically

        // Register TEST module routes for debugging
        dispatcher.MapModule("TEST", routes =>
        {
            routes.Route("ECHO", message => message.Payload);

            routes.RouteAsync("DELAY", async message =>
            {
                await Task.Delay(1000);
                return new { message = "Delay completed", delayMs = 1000 };
            });

            routes.Route("ERROR", message => throw new Exception("Test error requested"));
        });

        _logger.Info("Global message dispatcher configured", "Host");
    }


    /// <summary>
    /// Perform eager loading operations during startup (startup cache-warming hook).
    /// Runs on a thread-pool thread, overlapped with the WebView2 controller spawn; the supplied
    /// progress reporter marshals splash updates back to the UI thread.
    /// </summary>
    private async Task PerformEagerLoadingAsync(IProgress<EagerLoadingProgress> progress)
    {
        _logger.Info("Starting eager loading...", "Host");

        try
        {
            var eagerLoadingService = _serviceProvider.GetRequiredService<IEagerLoadingService>();
            await eagerLoadingService.EagerLoadAsync(progress);
            _logger.Info("Eager loading completed", "Host");
        }
        catch (Exception ex)
        {
            // Non-critical - log and continue
            _logger.Warn($"Eager loading failed (non-critical): {ex.Message}", "Host");
        }
    }

    /// <summary>
    /// Run the application
    /// </summary>
    public void Run()
    {
        _logger?.Info("Starting application...", "Host");
        Application.Run(_mainForm);
        _logger?.Info("Application ended", "Host");
    }
}
