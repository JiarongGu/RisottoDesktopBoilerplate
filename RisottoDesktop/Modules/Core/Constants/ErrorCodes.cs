namespace RisottoDesktop.Modules.Core.Constants;

/// <summary>
/// Standard error codes for application-wide error handling
/// Frontend should have corresponding error message mappings
/// </summary>
public static class ErrorCodes
{
    // Note example feature errors (NOTE_*) — boilerplate; replace with your own.
    public const string NOTE_NOT_FOUND = "NOTE_NOT_FOUND";
    public const string NOTE_TITLE_REQUIRED = "NOTE_TITLE_REQUIRED";

    // Process system — durable jobs (JOB_*) and downloads (DOWNLOAD_*)
    public const string JOB_NOT_FOUND = "JOB_NOT_FOUND";
    public const string JOB_NO_HANDLER = "JOB_NO_HANDLER";
    public const string DOWNLOAD_FAILED = "DOWNLOAD_FAILED";
    public const string DOWNLOAD_HASH_MISMATCH = "DOWNLOAD_HASH_MISMATCH";

    // SQLite management UI (SQL_*)
    public const string SQL_WRITE_REJECTED = "SQL_WRITE_REJECTED";
    public const string SQL_QUERY_FAILED = "SQL_QUERY_FAILED";
    public const string SQL_TABLE_NOT_FOUND = "SQL_TABLE_NOT_FOUND";

    // Auto-update (UPDATE_*)
    public const string UPDATE_STAGE_FAILED = "UPDATE_STAGE_FAILED";
    public const string UPDATE_VERIFY_FAILED = "UPDATE_VERIFY_FAILED";

    // AI engine (AI_*)
    public const string AI_ENDPOINT_NOT_FOUND = "AI_ENDPOINT_NOT_FOUND";
    public const string AI_PROVIDER_NOT_FOUND = "AI_PROVIDER_NOT_FOUND";
    public const string AI_TIMEOUT = "AI_TIMEOUT";
    public const string AI_STRUCTURED_PARSE_FAILED = "AI_STRUCTURED_PARSE_FAILED";

    // File Operation Errors (FILE_*)
    public const string FILE_IN_USE = "FILE_IN_USE";
    public const string FILE_NOT_FOUND = "FILE_NOT_FOUND";
    public const string FILE_ACCESS_DENIED = "FILE_ACCESS_DENIED";

    // Generic Errors
    public const string UNKNOWN_ERROR = "UNKNOWN_ERROR";
    public const string INVALID_OPERATION = "INVALID_OPERATION";
}
