using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using Plaat.Biz.Options;
using Plaat.Biz.Workers;

namespace Plaat.Api.EndpointMappers;

public static class LoudnessAnalysisEndpointMapper
{
    public static void MapLoudnessAnalysisEndpoints(this IEndpointRouteBuilder app)
    {
        var apiGroup = app
            .MapGroup("/api/loudness-analysis")
            .WithTags("LoudnessAnalysis")
            .RequireAuthorization(Policies.AdminPolicy);

        apiGroup.MapPost("scan", TriggerScan)
            .WithSummary("Queue a run that measures loudness for every track that doesn't have a value yet")
            .Produces<bool>(contentType: MediaTypeNames.Application.Json)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        apiGroup.MapPost("toggle", ToggleLoudnessAnalysisBackgroundService)
            .WithSummary("Enable or disable the loudness analysis flag. Returns the current (new) value of the flag")
            .Produces<bool>(contentType: MediaTypeNames.Application.Json)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
    }

    private static bool TriggerScan(
        [FromServices] LoudnessAnalysisQueueService loudnessAnalysisQueueService,
        [FromServices] PlaatOptions plaatOptions)
    {
        if (!plaatOptions.EnableLoudnessAnalysis)
        {
            return false;
        }

        return loudnessAnalysisQueueService.TryStartAnalysis();
    }

    private static bool ToggleLoudnessAnalysisBackgroundService([FromServices] PlaatOptions plaatOptions)
    {
        return plaatOptions.EnableLoudnessAnalysis = !plaatOptions.EnableLoudnessAnalysis;
    }
}
