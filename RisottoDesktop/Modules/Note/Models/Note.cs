namespace RisottoDesktop.Modules.Note.Models;

/// <summary>
/// A single note. This is the example domain model for the boilerplate.
/// Replace this module with your own feature(s).
/// </summary>
public class Note
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    /// <summary>ISO-8601 UTC timestamp.</summary>
    public string CreatedAt { get; set; } = string.Empty;

    /// <summary>ISO-8601 UTC timestamp.</summary>
    public string UpdatedAt { get; set; } = string.Empty;
}

/// <summary>Request payload for creating a note.</summary>
public class CreateNoteRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

/// <summary>Request payload for updating a note.</summary>
public class UpdateNoteRequest
{
    public string Id { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Content { get; set; }
}
