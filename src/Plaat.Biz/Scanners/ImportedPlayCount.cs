using Microsoft.Extensions.Logging;
using Plaat.Db.Models;

namespace Plaat.Biz.Scanners;

/// <summary>
/// Applies a play count coming from a file import (iTunes XML / custom CSV) to a track. The imported
/// count is stored as one dedicated <see cref="Play"/> (<see cref="Play.IsImported"/>) so a re-import
/// can raise that base weight later without touching plays registered by listening.
/// </summary>
internal static partial class ImportedPlayCount
{
    /// <summary>
    /// The track must have its <see cref="Track.Plays"/> loaded.
    /// </summary>
    /// <returns>Whether the track was changed.</returns>
    public static bool Apply(Track track, uint importedCount, ILogger logger)
    {
        if (importedCount >= int.MaxValue)
        {
            return false;
        }

        var importedPlay = track.Plays.FirstOrDefault(p => p.IsImported || p.Weight > 1);

        // imported before plays had imported flag.
        // can't reliably establish what was the imported play when it had weight of one
        if (importedPlay is null && track.PlayCount > 0)
        {
            return false;
        }

        var currentWeight = importedPlay?.Weight ?? 0;

        if (importedCount <= currentWeight)
        {
            return false;
        }

        if (importedPlay is null)
        {
            logger.LogImportedPlayCount(track.Id, track.Title, importedCount);

            track.Plays.Add(new Play
            {
                Weight = (int)importedCount,
                IsImported = true,
                DateTime = DateTime.UtcNow
            });
        }
        else
        {
            logger.LogUpdatedImportPlayCount(track.Id, track.Title, currentWeight, importedCount);

            importedPlay.IsImported = true;
            importedPlay.Weight = (int)importedCount;
        }

        track.PlayCount += importedCount - (uint)currentWeight;

        return true;
    }

    [LoggerMessage(LogLevel.Information, "Imported play count is imported {TrackId} {TrackTitle} {Weight}")]
    static partial void LogImportedPlayCount(this ILogger logger, uint trackId, string trackTitle, uint weight);

    [LoggerMessage(LogLevel.Information, "Imported Play Count is updated {TrackId} {TrackTitle} {OldWeight} -> {Weight}")]
    static partial void LogUpdatedImportPlayCount(this ILogger logger, uint trackId, string trackTitle, int oldWeight, uint weight);
}
