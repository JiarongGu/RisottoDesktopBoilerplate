using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Jobs.Models;
using RisottoDesktop.Modules.Jobs.Services;
using RisottoDesktop.Tests.Helpers;

namespace RisottoDesktop.Tests.Modules.Jobs.Services;

/// <summary>
/// Integration tests for the durable job queue: enqueue → worker dispatch → terminal status,
/// plus cancel and retry. Uses a real JobRepository over an in-memory-style SQLite database and a
/// controllable test handler. Polls the repository for the worker-driven status change.
/// </summary>
public class JobServiceTests : InMemoryDatabaseTestBase
{
    private readonly Mock<IEventEmitter> _events = new();
    private readonly JobRepository _repository;

    public JobServiceTests()
    {
        _repository = new JobRepository(ConnectionFactory);
    }

    /// <summary>A handler whose behavior per run is scripted by a delegate.</summary>
    private sealed class TestHandler : IJobHandler
    {
        private readonly Func<IJobContext, CancellationToken, Task> _run;
        public TestHandler(Func<IJobContext, CancellationToken, Task> run) => _run = run;
        public bool CanHandle(string type) => type == "test";
        public Task RunAsync(IJobContext context, CancellationToken ct) => _run(context, ct);
    }

    private JobService CreateSut(IJobHandler handler) =>
        new(new[] { handler }, _repository, _events.Object, MockLogger.Object);

    private async Task<Job> WaitForStatusAsync(string jobId, params string[] statuses)
    {
        for (var i = 0; i < 100; i++)
        {
            var job = await _repository.GetByIdAsync(jobId);
            if (job != null && Array.Exists(statuses, s => s == job.Status)) return job;
            await Task.Delay(20);
        }
        throw new TimeoutException($"Job {jobId} did not reach [{string.Join(",", statuses)}] in time.");
    }

    [Fact]
    public async Task EnqueueAsync_RunsHandler_AndCompletes()
    {
        var ran = false;
        using var sut = CreateSut(new TestHandler((ctx, ct) => { ran = true; return Task.CompletedTask; }));

        var job = await sut.EnqueueAsync(new EnqueueJobRequest { Type = "test", Title = "t" });
        var finished = await WaitForStatusAsync(job.Id, JobStatuses.Completed, JobStatuses.Failed);

        finished.Status.Should().Be(JobStatuses.Completed);
        ran.Should().BeTrue();
    }

    [Fact]
    public async Task EnqueueAsync_WhenHandlerThrows_FailsWithError()
    {
        using var sut = CreateSut(new TestHandler((ctx, ct) => throw new InvalidOperationException("boom")));

        var job = await sut.EnqueueAsync(new EnqueueJobRequest { Type = "test" });
        var finished = await WaitForStatusAsync(job.Id, JobStatuses.Failed, JobStatuses.Completed);

        finished.Status.Should().Be(JobStatuses.Failed);
        finished.Error.Should().Be("boom");
    }

    [Fact]
    public async Task EnqueueAsync_WithNoHandler_FailsWithNoHandlerCode()
    {
        using var sut = CreateSut(new TestHandler((ctx, ct) => Task.CompletedTask));

        var job = await sut.EnqueueAsync(new EnqueueJobRequest { Type = "unhandled" });
        var finished = await WaitForStatusAsync(job.Id, JobStatuses.Failed);

        finished.Error.Should().Be("JOB_NO_HANDLER");
    }

    [Fact]
    public async Task CancelAsync_RunningJob_TransitionsToCancelled()
    {
        var started = new TaskCompletionSource();
        using var sut = CreateSut(new TestHandler(async (ctx, ct) =>
        {
            started.TrySetResult();
            await Task.Delay(Timeout.Infinite, ct); // block until cancelled
        }));

        var job = await sut.EnqueueAsync(new EnqueueJobRequest { Type = "test" });
        await started.Task; // ensure the handler is actually running
        await WaitForStatusAsync(job.Id, JobStatuses.Running);

        (await sut.CancelAsync(job.Id)).Should().BeTrue();
        var finished = await WaitForStatusAsync(job.Id, JobStatuses.Cancelled, JobStatuses.Completed);
        finished.Status.Should().Be(JobStatuses.Cancelled);
    }

    [Fact]
    public async Task RetryAsync_FailedJob_RunsAgainAndCompletes()
    {
        var attempts = 0;
        using var sut = CreateSut(new TestHandler((ctx, ct) =>
        {
            attempts++;
            if (attempts == 1) throw new InvalidOperationException("first fails");
            return Task.CompletedTask;
        }));

        var job = await sut.EnqueueAsync(new EnqueueJobRequest { Type = "test" });
        await WaitForStatusAsync(job.Id, JobStatuses.Failed);

        (await sut.RetryAsync(job.Id)).Should().BeTrue();
        var finished = await WaitForStatusAsync(job.Id, JobStatuses.Completed);

        finished.Status.Should().Be(JobStatuses.Completed);
        attempts.Should().Be(2);
    }

    [Fact]
    public void SetMaxActive_ClampsToValidRange()
    {
        using var sut = CreateSut(new TestHandler((ctx, ct) => Task.CompletedTask));

        sut.SetMaxActive(1000).Should().Be(sut.MaxActiveCap);
        sut.SetMaxActive(0).Should().Be(1);
    }
}
