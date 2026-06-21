using RisottoDesktop.Modules.Core.Utilities;
using RisottoDesktop.Modules.Download.Models;
using RisottoDesktop.Modules.Jobs.Services;

namespace RisottoDesktop.Modules.Download.Services;

/// <summary>
/// Bridges the HTTP <see cref="IDownloadService"/> into the durable Jobs queue: a "download" job
/// streams a URL into the managed downloads directory, reporting byte progress to the Process Manager
/// and recording the final path as the job's result. This is the worked example of an
/// <see cref="IJobHandler"/> — copy it to make any long operation a tracked, resumable Job.
/// </summary>
public class DownloadJobHandler : IJobHandler
{
    /// <summary>The <see cref="Jobs.Models.Job.Type"/> this handler runs.</summary>
    public const string JobType = "download";

    private readonly IDownloadService _downloadService;

    public DownloadJobHandler(IDownloadService downloadService)
    {
        _downloadService = downloadService;
    }

    public bool CanHandle(string type) => string.Equals(type, JobType, StringComparison.OrdinalIgnoreCase);

    public async Task RunAsync(IJobContext context, CancellationToken cancellationToken)
    {
        var p = JsonHelper.Deserialize<DownloadJobParams>(context.Job.Params ?? "{}")
                ?? throw new InvalidOperationException("Download job has no params.");

        // Byte counts can exceed int.MaxValue for large files; clamp to int units for the job's
        // determinate bar (the Process Manager shows percent from progress/total).
        var progress = new Progress<DownloadProgress>(dp =>
        {
            var total = (int)Math.Min(dp.TotalBytes ?? 0, int.MaxValue);
            var done = (int)Math.Min(dp.BytesReceived, int.MaxValue);
            // Fire-and-forget the async report; ordering doesn't matter for a monotonic progress bar.
            _ = context.ReportProgressAsync(done, total);
        });

        var result = await _downloadService
            .DownloadToManagedAsync(p.Url, p.FileName, progress, p.ExpectedSha256, cancellationToken)
            .ConfigureAwait(false);

        await context.SetResultPathAsync(result.FilePath).ConfigureAwait(false);
    }
}
