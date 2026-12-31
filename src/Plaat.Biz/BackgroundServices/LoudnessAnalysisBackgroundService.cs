using Microsoft.Extensions.Hosting;
using Plaat.Biz.Options;
using Plaat.Biz.Workers;

namespace Plaat.Biz.BackgroundServices;

public sealed class LoudnessAnalysisBackgroundService(
    LoudnessAnalysisQueueService queueService,
    PlaatOptions plaatOptions) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!plaatOptions.EnableBackgroundServices)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            if (plaatOptions.EnableLoudnessAnalysis)
            {
                queueService.TryStartAnalysis();
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}
