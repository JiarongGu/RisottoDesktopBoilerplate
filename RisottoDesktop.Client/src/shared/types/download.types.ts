/**
 * Download domain types — mirror of the backend RisottoDesktop.Modules.Download.Models.
 *
 * Downloads run as durable Jobs (see {@link ./job.types}); the Download service just enqueues
 * them and manages the kept-downloads directory.
 */

/** Params for starting a download job. */
export interface DownloadJobParams {
  url: string;
  fileName: string;
  /** Optional expected lowercase-hex SHA-256 for integrity verification. */
  expectedSha256?: string;
}

/** A file currently living in the managed downloads directory. */
export interface ManagedDownloadInfo {
  name: string;
  path: string;
  size: number;
  /** ISO-8601 UTC timestamp */
  modifiedUtc: string;
}

/** How many managed files were removed and how many bytes that freed. */
export interface DownloadCleanupResult {
  deletedCount: number;
  bytesFreed: number;
}
