using System;
using System.Threading.Tasks;
using FluentAssertions;
using RisottoDesktop.Modules.Note.Services;
using RisottoDesktop.Tests.Helpers;

namespace RisottoDesktop.Tests.Modules.Note.Services;

/// <summary>
/// Example DB-backed repository test: runs against a real in-memory SQLite database with
/// the app's migrations applied (see <see cref="InMemoryDatabaseTestBase"/>).
/// </summary>
public class NoteRepositoryTests : InMemoryDatabaseTestBase
{
    private NoteRepository CreateSut() => new(ConnectionFactory);

    private static RisottoDesktop.Modules.Note.Models.Note NewNote(string id, string title) => new()
    {
        Id = id,
        Title = title,
        Content = "body",
        CreatedAt = "2026-05-30T00:00:00Z",
        UpdatedAt = "2026-05-30T00:00:00Z",
    };

    [Fact]
    public async Task AddAndGetById_RoundTrips()
    {
        var sut = CreateSut();
        await sut.AddAsync(NewNote("n1", "First"));

        var fetched = await sut.GetByIdAsync("n1");

        fetched.Should().NotBeNull();
        fetched!.Title.Should().Be("First");
        fetched.Content.Should().Be("body");
    }

    [Fact]
    public async Task GetAll_ReturnsInsertedNotes()
    {
        var sut = CreateSut();
        await sut.AddAsync(NewNote("a", "A"));
        await sut.AddAsync(NewNote("b", "B"));

        var all = await sut.GetAllAsync();

        all.Should().HaveCount(2);
    }

    [Fact]
    public async Task Update_ChangesPersistedFields()
    {
        var sut = CreateSut();
        await sut.AddAsync(NewNote("n1", "Old"));

        var note = await sut.GetByIdAsync("n1");
        note!.Title = "New";
        await sut.UpdateAsync(note);

        (await sut.GetByIdAsync("n1"))!.Title.Should().Be("New");
    }

    [Fact]
    public async Task Delete_RemovesNote_AndReportsResult()
    {
        var sut = CreateSut();
        await sut.AddAsync(NewNote("n1", "X"));

        (await sut.DeleteAsync("n1")).Should().BeTrue();
        (await sut.DeleteAsync("missing")).Should().BeFalse();
        (await sut.GetByIdAsync("n1")).Should().BeNull();
    }
}
