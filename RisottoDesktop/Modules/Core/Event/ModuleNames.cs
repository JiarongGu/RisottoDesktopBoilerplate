namespace RisottoDesktop.Modules.Core.Event;

/// <summary>
/// Module name constants for EventBus and IPC messaging.
/// </summary>
public static class ModuleNames
{
    public const string SYSTEM = "SYSTEM";
    public const string DROP_ZONE = "DROP_ZONE";
    public const string SETTING = "SETTING";

    // Process system: the durable job queue (Process Manager) + the HTTP download service.
    public const string JOBS = "JOBS";
    public const string DOWNLOAD = "DOWNLOAD";

    // Built-in SQLite management UI (read-only DB inspector).
    public const string SQLITE_ADMIN = "SQLITE_ADMIN";

    // Two-phase staged auto-update.
    public const string UPDATE = "UPDATE";

    // AI engine (LLM providers, chat, endpoints).
    public const string AI = "AI";

    // Example feature module (boilerplate). Add your own module names here.
    public const string NOTE = "NOTE";
}
