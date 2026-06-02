using Dapper;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Note.Models;

namespace RisottoDesktop.Modules.Note.Services;

/// <summary>
/// Persists notes in the workspace SQLite database using Dapper.
///
/// It depends only on <see cref="IDbConnectionFactory"/>, which resolves the database
/// location from the current workspace — so notes automatically live wherever the
/// workspace points (a single root today, a profile directory once a profile system is added).
/// </summary>
public interface INoteRepository
{
    Task<List<Models.Note>> GetAllAsync();
    Task<Models.Note?> GetByIdAsync(string id);
    Task AddAsync(Models.Note note);
    Task UpdateAsync(Models.Note note);
    Task<bool> DeleteAsync(string id);
}

public class NoteRepository : INoteRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public NoteRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<Models.Note>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        var notes = await connection.QueryAsync<Models.Note>(
            "SELECT id, title, content, created_at, updated_at FROM notes ORDER BY updated_at DESC");
        return notes.ToList();
    }

    public async Task<Models.Note?> GetByIdAsync(string id)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<Models.Note>(
            "SELECT id, title, content, created_at, updated_at FROM notes WHERE id = @id", new { id });
    }

    public async Task AddAsync(Models.Note note)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(
            @"INSERT INTO notes (id, title, content, created_at, updated_at)
              VALUES (@Id, @Title, @Content, @CreatedAt, @UpdatedAt)", note);
    }

    public async Task UpdateAsync(Models.Note note)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(
            @"UPDATE notes SET title = @Title, content = @Content, updated_at = @UpdatedAt
              WHERE id = @Id", note);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        using var connection = _connectionFactory.CreateConnection();
        var affected = await connection.ExecuteAsync("DELETE FROM notes WHERE id = @id", new { id });
        return affected > 0;
    }
}
