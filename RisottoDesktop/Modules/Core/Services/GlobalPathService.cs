using RisottoDesktop.Modules.Core.Models;

namespace RisottoDesktop.Modules.Core.Services;

/// <summary>
/// Provides absolute paths for application-level directories (non-profile).
/// </summary>
public interface IGlobalPathService
{
    string BaseDataPath { get; }
    string GlobalSettingsDirectory { get; }
    string GlobalSettingsFilePath { get; }
    string FrontendPath { get; }
    string FrontendIndexPath { get; }
    string LogsDirectory { get; }
    string DownloadsDirectory { get; }

    void EnsureDirectoriesExist();
    string GetGlobalSettingsFilePath(string settingsFileName);
}

public class GlobalPathService : IGlobalPathService
{
    private readonly IAppEnvironment _environment;

    public GlobalPathService(IAppEnvironment appEnvironment)
    {
        _environment = appEnvironment;
        EnsureDirectoriesExist();
    }

    // Directory paths
    public string BaseDataPath => Path.Combine(_environment.BaseDirectory, "data");

    public string GlobalSettingsDirectory => Path.Combine(BaseDataPath, "settings");

    public string GlobalSettingsFilePath => Path.Combine(GlobalSettingsDirectory, "global.json");

    public string FrontendPath => Path.Combine(_environment.BaseDirectory, "wwwroot");

    public string FrontendIndexPath => Path.Combine(FrontendPath, "index.html");

    public string LogsDirectory => Path.Combine(BaseDataPath, "logs");

    /// <summary>The one managed directory kept downloads live in (see DownloadService).</summary>
    public string DownloadsDirectory => Path.Combine(BaseDataPath, "downloads");

    /// <summary>
    /// Ensure all standard global directories exist
    /// Creates directories if they don't exist
    /// Safe to call multiple times (idempotent)
    /// </summary>
    public void EnsureDirectoriesExist()
    {
        // Create all standard global directories
        Directory.CreateDirectory(BaseDataPath);
        Directory.CreateDirectory(GlobalSettingsDirectory);
        Directory.CreateDirectory(LogsDirectory);
        Directory.CreateDirectory(DownloadsDirectory);
    }

    /// <summary>
    /// Get path for a global settings file by name
    /// </summary>
    public string GetGlobalSettingsFilePath(string settingsFileName)
    {
        return Path.Combine(GlobalSettingsDirectory, settingsFileName);
    }
}
