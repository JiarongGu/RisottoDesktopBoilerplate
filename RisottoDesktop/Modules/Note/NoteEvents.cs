namespace RisottoDesktop.Modules.Note;

/// <summary>
/// Event type constants emitted by the Note module on the EventBus.
/// These are pushed to the frontend via the EventBus -> IPC bridge.
/// </summary>
public static class NoteEvents
{
    public const string CREATED = "CREATED";
    public const string UPDATED = "UPDATED";
    public const string DELETED = "DELETED";
}
