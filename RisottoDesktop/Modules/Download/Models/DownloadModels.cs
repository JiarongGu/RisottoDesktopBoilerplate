namespace RisottoDesktop.Modules.Download.Models;

/// <summary>A request to download a single URL to a destination path on disk.</summary>
public class DownloadRequest
{
    public string Url { get; set; } = string.Empty;
    public string DestinationPath { get; set; } = string.Empty;

    /// <summary>Optional expected lowercase hex SHA-256. If set and mismatched, the file is deleted
    /// and the download fails with DOWNLOAD_HASH_MISMATCH.</summary>
    public string? ExpectedSha256 { get; set; }

    /// <summary>Optional extra request headers (e.g. auth, custom User-Agent).</summary>
    public IReadOnlyDictionary<string, string>? Headers { get; set; }
}

/// <summary>Streaming download progress. <see cref="Percent"/> is null when the server sends no
/// Content-Length (indeterminate).</summary>
public class DownloadProgress
{
    public long BytesReceived { get; set; }
    public long? TotalBytes { get; set; }
    public int? Percent { get; set; }
}

/// <summary>The result of a completed download.</summary>
public class DownloadResult
{
    public string FilePath { get; set; } = string.Empty;
    public long Bytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
}

/// <summary>A file currently living in the managed downloads directory.</summary>
public class ManagedDownloadInfo
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime ModifiedUtc { get; set; }
}

/// <summary>How many managed files were removed and how many bytes that freed.</summary>
public class DownloadCleanupResult
{
    public int DeletedCount { get; set; }
    public long BytesFreed { get; set; }
}

/// <summary>JSON params for a "download" job (stored in <c>Job.Params</c>).</summary>
public class DownloadJobParams
{
    public string Url { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string? ExpectedSha256 { get; set; }
}
