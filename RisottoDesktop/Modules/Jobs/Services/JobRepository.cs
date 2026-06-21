using Dapper;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Jobs.Models;

namespace RisottoDesktop.Modules.Jobs.Services;

/// <summary>Persists durable jobs. Depends only on <see cref="IDbConnectionFactory"/>, so jobs live
/// wherever the workspace points.</summary>
public interface IJobRepository
{
    Task<List<Job>> GetAllAsync();
    Task<Job?> GetByIdAsync(string id);
    Task<List<Job>> GetByStatusesAsync(params string[] statuses);

    /// <summary>All children of a container parent (ordered by creation), for roll-up + cascade delete.</summary>
    Task<List<Job>> GetByParentAsync(string parentJobId);

    Task AddAsync(Job job);
    Task UpdateAsync(Job job);
    Task<int> DeleteByStatusesAsync(params string[] statuses);

    /// <summary>Delete a single job by id. True if a row was removed.</summary>
    Task<bool> DeleteAsync(string id);
}

public class JobRepository : IJobRepository
{
    private const string Columns =
        "id, type, title, status, progress, total, params, checkpoint, error, result_path, " +
        "parent_job_id, is_container, origin, created_at, updated_at";

    private readonly IDbConnectionFactory _connectionFactory;

    public JobRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<Job>> GetAllAsync()
    {
        using var c = _connectionFactory.CreateConnection();
        var rows = await c.QueryAsync<Job>($"SELECT {Columns} FROM jobs ORDER BY created_at DESC");
        return rows.ToList();
    }

    public async Task<Job?> GetByIdAsync(string id)
    {
        using var c = _connectionFactory.CreateConnection();
        return await c.QuerySingleOrDefaultAsync<Job>(
            $"SELECT {Columns} FROM jobs WHERE id = @id", new { id });
    }

    public async Task<List<Job>> GetByStatusesAsync(params string[] statuses)
    {
        using var c = _connectionFactory.CreateConnection();
        var rows = await c.QueryAsync<Job>(
            $"SELECT {Columns} FROM jobs WHERE status IN @statuses ORDER BY created_at ASC",
            new { statuses });
        return rows.ToList();
    }

    public async Task<List<Job>> GetByParentAsync(string parentJobId)
    {
        using var c = _connectionFactory.CreateConnection();
        var rows = await c.QueryAsync<Job>(
            $"SELECT {Columns} FROM jobs WHERE parent_job_id = @parentJobId ORDER BY created_at ASC",
            new { parentJobId });
        return rows.ToList();
    }

    public async Task AddAsync(Job job)
    {
        using var c = _connectionFactory.CreateConnection();
        await c.ExecuteAsync(
            @"INSERT INTO jobs
                (id, type, title, status, progress, total, params, checkpoint, error, result_path,
                 parent_job_id, is_container, origin, created_at, updated_at)
              VALUES
                (@Id, @Type, @Title, @Status, @Progress, @Total, @Params, @Checkpoint, @Error, @ResultPath,
                 @ParentJobId, @IsContainer, @Origin, @CreatedAt, @UpdatedAt)",
            job);
    }

    public async Task UpdateAsync(Job job)
    {
        using var c = _connectionFactory.CreateConnection();
        await c.ExecuteAsync(
            @"UPDATE jobs SET
                type = @Type, title = @Title, status = @Status, progress = @Progress, total = @Total,
                params = @Params, checkpoint = @Checkpoint, error = @Error, result_path = @ResultPath,
                parent_job_id = @ParentJobId, is_container = @IsContainer, origin = @Origin,
                updated_at = @UpdatedAt
              WHERE id = @Id",
            job);
    }

    public async Task<int> DeleteByStatusesAsync(params string[] statuses)
    {
        using var c = _connectionFactory.CreateConnection();
        return await c.ExecuteAsync("DELETE FROM jobs WHERE status IN @statuses", new { statuses });
    }

    public async Task<bool> DeleteAsync(string id)
    {
        using var c = _connectionFactory.CreateConnection();
        return await c.ExecuteAsync("DELETE FROM jobs WHERE id = @id", new { id }) > 0;
    }
}
