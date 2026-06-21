using System.Threading.Tasks;
using FluentAssertions;
using RisottoDesktop.Modules.Jobs.Models;
using RisottoDesktop.Modules.Jobs.Services;
using RisottoDesktop.Tests.Helpers;

namespace RisottoDesktop.Tests.Modules.Jobs.Services;

/// <summary>
/// DB-backed tests for the durable job repository — runs against a real SQLite database with the
/// app's migrations applied (jobs table).
/// </summary>
public class JobRepositoryTests : InMemoryDatabaseTestBase
{
    private JobRepository CreateSut() => new(ConnectionFactory);

    private static Job NewJob(string id, string type = "download", string status = JobStatuses.Queued,
        string? parentId = null, bool isContainer = false) => new()
    {
        Id = id,
        Type = type,
        Title = $"job {id}",
        Status = status,
        Progress = 0,
        Total = 0,
        ParentJobId = parentId,
        IsContainer = isContainer,
        CreatedAt = "2026-06-19T00:00:00Z",
        UpdatedAt = "2026-06-19T00:00:00Z",
    };

    [Fact]
    public async Task AddAndGetById_RoundTripsAllFields()
    {
        var sut = CreateSut();
        var job = NewJob("j1");
        job.Params = "{\"url\":\"x\"}";
        job.ResultPath = "data/downloads/x.zip";
        await sut.AddAsync(job);

        var fetched = await sut.GetByIdAsync("j1");

        fetched.Should().NotBeNull();
        fetched!.Type.Should().Be("download");
        fetched.Status.Should().Be(JobStatuses.Queued);
        fetched.Params.Should().Be("{\"url\":\"x\"}");
        fetched.ResultPath.Should().Be("data/downloads/x.zip");
        fetched.IsContainer.Should().BeFalse();
    }

    [Fact]
    public async Task GetByStatuses_FiltersByStatus()
    {
        var sut = CreateSut();
        await sut.AddAsync(NewJob("a", status: JobStatuses.Queued));
        await sut.AddAsync(NewJob("b", status: JobStatuses.Running));
        await sut.AddAsync(NewJob("c", status: JobStatuses.Completed));

        var active = await sut.GetByStatusesAsync(JobStatuses.Queued, JobStatuses.Running);

        active.Should().HaveCount(2);
        active.Should().OnlyContain(j => j.Status == JobStatuses.Queued || j.Status == JobStatuses.Running);
    }

    [Fact]
    public async Task GetByParent_ReturnsChildrenOnly()
    {
        var sut = CreateSut();
        await sut.AddAsync(NewJob("parent", isContainer: true));
        await sut.AddAsync(NewJob("child1", parentId: "parent"));
        await sut.AddAsync(NewJob("child2", parentId: "parent"));
        await sut.AddAsync(NewJob("loner"));

        var children = await sut.GetByParentAsync("parent");

        children.Should().HaveCount(2);
        children.Should().OnlyContain(j => j.ParentJobId == "parent");
    }

    [Fact]
    public async Task DeleteByStatuses_RemovesOnlyTerminal()
    {
        var sut = CreateSut();
        await sut.AddAsync(NewJob("a", status: JobStatuses.Completed));
        await sut.AddAsync(NewJob("b", status: JobStatuses.Failed));
        await sut.AddAsync(NewJob("c", status: JobStatuses.Running));

        var cleared = await sut.DeleteByStatusesAsync(
            JobStatuses.Completed, JobStatuses.Failed, JobStatuses.Cancelled);

        cleared.Should().Be(2);
        (await sut.GetAllAsync()).Should().ContainSingle(j => j.Id == "c");
    }
}
