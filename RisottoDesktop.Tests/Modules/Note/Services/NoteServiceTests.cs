using FluentAssertions;
using Moq;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Note;
using RisottoDesktop.Modules.Note.Models;
using RisottoDesktop.Modules.Note.Services;

namespace RisottoDesktop.Tests.Modules.Note.Services;

/// <summary>
/// Example unit tests for the Note feature service.
/// Demonstrates the boilerplate testing pattern: xUnit + Moq + FluentAssertions,
/// mocking the repository / event emitter / logger and asserting business rules
/// (validation, persistence calls, event emission).
/// </summary>
public class NoteServiceTests
{
    private readonly Mock<INoteRepository> _repository = new();
    private readonly Mock<IEventEmitter> _eventEmitter = new();
    private readonly Mock<ILogHelper> _logger = new();

    private NoteService CreateSut() =>
        new(_repository.Object, _eventEmitter.Object, _logger.Object);

    [Fact]
    public async Task CreateAsync_WithValidTitle_PersistsAndEmitsCreatedEvent()
    {
        var sut = CreateSut();

        var result = await sut.CreateAsync(new CreateNoteRequest { Title = "Hello", Content = "World" });

        result.Id.Should().NotBeNullOrEmpty();
        result.Title.Should().Be("Hello");
        result.Content.Should().Be("World");
        result.CreatedAt.Should().NotBeNullOrEmpty();

        _repository.Verify(r => r.AddAsync(It.Is<RisottoDesktop.Modules.Note.Models.Note>(n => n.Title == "Hello")), Times.Once);
        _eventEmitter.Verify(e => e.EmitAsync(ModuleNames.NOTE, NoteEvents.CREATED, It.IsAny<object>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithBlankTitle_ThrowsTitleRequired()
    {
        var sut = CreateSut();

        var act = () => sut.CreateAsync(new CreateNoteRequest { Title = "   " });

        var ex = await act.Should().ThrowAsync<OperationException>();
        ex.Which.Code.Should().Be("NOTE_TITLE_REQUIRED");
        _repository.Verify(r => r.AddAsync(It.IsAny<RisottoDesktop.Modules.Note.Models.Note>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WhenNoteMissing_ThrowsNotFound()
    {
        _repository.Setup(r => r.DeleteAsync("missing")).ReturnsAsync(false);
        var sut = CreateSut();

        var act = () => sut.DeleteAsync("missing");

        var ex = await act.Should().ThrowAsync<OperationException>();
        ex.Which.Code.Should().Be("NOTE_NOT_FOUND");
    }

    [Fact]
    public async Task DeleteAsync_WhenNoteExists_EmitsDeletedEvent()
    {
        _repository.Setup(r => r.DeleteAsync("abc")).ReturnsAsync(true);
        var sut = CreateSut();

        var result = await sut.DeleteAsync("abc");

        result.Should().BeTrue();
        _eventEmitter.Verify(e => e.EmitAsync(ModuleNames.NOTE, NoteEvents.DELETED, It.IsAny<object>()), Times.Once);
    }
}
