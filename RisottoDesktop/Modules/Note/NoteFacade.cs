using RisottoDesktop.Modules.Core;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Models;
using RisottoDesktop.Modules.Note.Models;
using RisottoDesktop.Modules.Note.Services;

namespace RisottoDesktop.Modules.Note;

/// <summary>
/// IPC facade for the Note example feature.
/// Facades are THIN: they parse the payload and delegate to the service.
/// No business logic, no event emission here.
/// IPC module: NOTE
/// </summary>
public interface INoteFacade : IModuleFacade
{
    Task<List<Models.Note>> GetAllAsync();
    Task<Models.Note> GetByIdAsync(string id);
    Task<Models.Note> CreateAsync(CreateNoteRequest request);
    Task<Models.Note> UpdateAsync(UpdateNoteRequest request);
    Task<bool> DeleteAsync(string id);
}

public class NoteFacade : BaseFacade, INoteFacade
{
    protected override string ModuleName => "NoteFacade";

    private readonly INoteService _noteService;
    private readonly IPayloadHelper _payloadHelper;

    public NoteFacade(INoteService noteService, IPayloadHelper payloadHelper, ILogHelper logger)
        : base(logger)
    {
        _noteService = noteService;
        _payloadHelper = payloadHelper;
    }

    protected override async Task<object?> RouteMessageAsync(IpcRequest request)
    {
        return request.Type switch
        {
            "GET_ALL" => await GetAllAsync(),
            "GET_BY_ID" => await GetByIdAsync(_payloadHelper.GetRequiredValue<string>(request.Payload, "id")),
            "CREATE" => await CreateAsync(request),
            "UPDATE" => await UpdateAsync(request),
            "DELETE" => await DeleteAsync(_payloadHelper.GetRequiredValue<string>(request.Payload, "id")),
            _ => throw new InvalidOperationException($"Unknown message type: {request.Type}")
        };
    }

    public Task<List<Models.Note>> GetAllAsync() => _noteService.GetAllAsync();

    public Task<Models.Note> GetByIdAsync(string id) => _noteService.GetByIdAsync(id);

    public Task<Models.Note> CreateAsync(CreateNoteRequest request) => _noteService.CreateAsync(request);

    public Task<Models.Note> UpdateAsync(UpdateNoteRequest request) => _noteService.UpdateAsync(request);

    public Task<bool> DeleteAsync(string id) => _noteService.DeleteAsync(id);

    private Task<Models.Note> CreateAsync(IpcRequest request)
    {
        var title = _payloadHelper.GetRequiredValue<string>(request.Payload, "title");
        var content = _payloadHelper.GetOptionalValue<string>(request.Payload, "content") ?? string.Empty;
        return CreateAsync(new CreateNoteRequest { Title = title, Content = content });
    }

    private Task<Models.Note> UpdateAsync(IpcRequest request)
    {
        var id = _payloadHelper.GetRequiredValue<string>(request.Payload, "id");
        var title = _payloadHelper.GetOptionalValue<string>(request.Payload, "title");
        var content = _payloadHelper.GetOptionalValue<string>(request.Payload, "content");
        return UpdateAsync(new UpdateNoteRequest { Id = id, Title = title, Content = content });
    }
}
