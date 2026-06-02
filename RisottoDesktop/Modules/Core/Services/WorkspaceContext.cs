namespace RisottoDesktop.Modules.Core.Services;

/// <summary>
/// Defines the "current workspace" — the root directory all subsystems (database,
/// file storage, caches) hang off of.
///
/// This is the attach/detach seam for a future profile system. Today the default
/// implementation (<see cref="DefaultWorkspaceContext"/>) points every subsystem at a
/// single root (<c>{baseDir}/data</c>). When you add a profile system later, register a
/// different IWorkspaceContext (e.g. a profile-scoped one whose RootPath is
/// <c>{baseDir}/data/profiles/{profileId}</c>) and the database + file services move with it —
/// no changes needed in the subsystems themselves.
/// </summary>
public interface IWorkspaceContext
{
    /// <summary>Absolute path to the workspace root directory (created if missing).</summary>
    string RootPath { get; }

    /// <summary>Absolute path to the workspace's SQLite database file.</summary>
    string DatabasePath { get; }
}

/// <summary>
/// Default, profile-less workspace: a single root under the app's data directory.
/// </summary>
public class DefaultWorkspaceContext : IWorkspaceContext
{
    public DefaultWorkspaceContext(IGlobalPathService globalPaths)
    {
        RootPath = globalPaths.BaseDataPath;
        Directory.CreateDirectory(RootPath);
    }

    public string RootPath { get; }

    public string DatabasePath => Path.Combine(RootPath, "app.db");
}
