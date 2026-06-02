using RisottoDesktop.Modules.Core.Constants;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Note.Models;

namespace RisottoDesktop.Modules.Note.Services;

/// <summary>
/// Business logic for the Note example feature.
/// Services own business logic AND event emission (facades never emit events).
/// </summary>
public interface INoteService
{
    Task<List<Models.Note>> GetAllAsync();
    Task<Models.Note> GetByIdAsync(string id);
    Task<Models.Note> CreateAsync(CreateNoteRequest request);
    Task<Models.Note> UpdateAsync(UpdateNoteRequest request);
    Task<bool> DeleteAsync(string id);
}

public class NoteService : INoteService
{
    private readonly INoteRepository _repository;
    private readonly IEventEmitter _eventEmitter;
    private readonly ILogHelper _logger;

    public NoteService(INoteRepository repository, IEventEmitter eventEmitter, ILogHelper logger)
    {
        _repository = repository;
        _eventEmitter = eventEmitter;
        _logger = logger;
    }

    public Task<List<Models.Note>> GetAllAsync() => _repository.GetAllAsync();

    public async Task<Models.Note> GetByIdAsync(string id)
    {
        var note = await _repository.GetByIdAsync(id).ConfigureAwait(false);
        if (note == null)
        {
            throw new OperationException(ErrorCodes.NOTE_NOT_FOUND, "id", id);
        }
        return note;
    }

    public async Task<Models.Note> CreateAsync(CreateNoteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new OperationException(ErrorCodes.NOTE_TITLE_REQUIRED);
        }

        var now = DateTime.UtcNow.ToString("o");
        var note = new Models.Note
        {
            Id = Guid.NewGuid().ToString(),
            Title = request.Title.Trim(),
            Content = request.Content ?? string.Empty,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _repository.AddAsync(note).ConfigureAwait(false);
        _logger.Info($"Note created: {note.Id}", "NoteService");

        // Services emit events; the EventBus -> IPC bridge pushes them to the frontend.
        await _eventEmitter.EmitAsync(ModuleNames.NOTE, NoteEvents.CREATED, note).ConfigureAwait(false);

        return note;
    }

    public async Task<Models.Note> UpdateAsync(UpdateNoteRequest request)
    {
        var note = await _repository.GetByIdAsync(request.Id).ConfigureAwait(false);
        if (note == null)
        {
            throw new OperationException(ErrorCodes.NOTE_NOT_FOUND, "id", request.Id);
        }

        if (request.Title != null)
        {
            if (string.IsNullOrWhiteSpace(request.Title))
            {
                throw new OperationException(ErrorCodes.NOTE_TITLE_REQUIRED);
            }
            note.Title = request.Title.Trim();
        }

        if (request.Content != null)
        {
            note.Content = request.Content;
        }

        note.UpdatedAt = DateTime.UtcNow.ToString("o");

        await _repository.UpdateAsync(note).ConfigureAwait(false);
        await _eventEmitter.EmitAsync(ModuleNames.NOTE, NoteEvents.UPDATED, note).ConfigureAwait(false);

        return note;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var deleted = await _repository.DeleteAsync(id).ConfigureAwait(false);
        if (!deleted)
        {
            throw new OperationException(ErrorCodes.NOTE_NOT_FOUND, "id", id);
        }

        await _eventEmitter.EmitAsync(ModuleNames.NOTE, NoteEvents.DELETED, new { id }).ConfigureAwait(false);
        return true;
    }
}
