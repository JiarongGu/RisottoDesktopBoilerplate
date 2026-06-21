namespace RisottoDesktop.Modules.Update.Models;

/// <summary>
/// Result of an update check. <see cref="Available"/> is true when the latest release is newer than
/// the running version. camelCase on the wire (see .claude/rules/enum-serialization.md).
/// </summary>
public class UpdateInfo
{
    public bool Available { get; set; }
    public string CurrentVersion { get; set; } = string.Empty;
    public string? LatestVersion { get; set; }
    /// <summary>Release notes / changelog body from the GitHub release.</summary>
    public string? Notes { get; set; }
    /// <summary>Download URL of the release asset (the zip the launcher applies).</summary>
    public string? DownloadUrl { get; set; }
    /// <summary>Asset size in bytes, when reported by the release.</summary>
    public long? SizeBytes { get; set; }
}

/// <summary>Lifecycle phase of the update flow.</summary>
public static class UpdatePhases
{
    public const string Idle = "idle";
    public const string Checking = "checking";
    public const string Downloading = "downloading";
    public const string Staged = "staged"; // verified + ready.json written; applies on next launch
    public const string Failed = "failed";
}

/// <summary>
/// Current update state for the UI. When <see cref="Phase"/> is "staged" the app should prompt the
/// user to restart so the launcher applies the staged update.
/// </summary>
public class UpdateState
{
    public string Phase { get; set; } = UpdatePhases.Idle;
    /// <summary>The version staged and ready to apply, when <see cref="Phase"/> == "staged".</summary>
    public string? StagedVersion { get; set; }
    public string? Error { get; set; }
}

/// <summary>One file in the staged-update manifest.</summary>
public class ManifestEntry
{
    /// <summary>Install-relative path (e.g. "RisottoDesktop.dll"). Forward slashes.</summary>
    public string Path { get; set; } = string.Empty;
    public long Size { get; set; }
    /// <summary>Lowercase hex SHA-256 of the file.</summary>
    public string Sha256 { get; set; } = string.Empty;
}

/// <summary>
/// The update manifest: every file in a release with its size + SHA-256, EXCLUDING the launcher exe
/// (which can't replace itself). Generated at release time (devtools/scripts/build-manifest.mjs) and
/// shipped inside the release zip as manifest.json. The app verifies staged files against it before
/// marking the update ready.
/// </summary>
public class UpdateManifest
{
    public string? Version { get; set; }
    public List<ManifestEntry> Files { get; set; } = new();
}

/// <summary>Marker written to {install}/.update/ready.json once an update is staged + verified.</summary>
public class ReadyMarker
{
    public string Version { get; set; } = string.Empty;
    public string StagedAt { get; set; } = string.Empty;
}
