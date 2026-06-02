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

    // File Operation Errors (FILE_*)
    public const string FILE_IN_USE = "FILE_IN_USE";
    public const string FILE_NOT_FOUND = "FILE_NOT_FOUND";
    public const string FILE_ACCESS_DENIED = "FILE_ACCESS_DENIED";

    // Generic Errors
    public const string UNKNOWN_ERROR = "UNKNOWN_ERROR";
    public const string INVALID_OPERATION = "INVALID_OPERATION";
}
