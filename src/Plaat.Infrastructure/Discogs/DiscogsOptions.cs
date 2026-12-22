namespace Plaat.Infrastructure.Discogs;

public sealed class DiscogsOptions
{
    /// <summary>
    /// Enable or disable discogs api client
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Personal Access Token (PAT) as requested from Discogs
    /// </summary>
    public required string PersonalAccessToken { get; init; }

    /// <summary>
    /// Requests per minute to allow against the Discogs API.
    /// Authenticated requests allow 60 request/min according to doc https://www.discogs.com/developers/#page:home,header:home-rate-limiting
    /// Default set to 50 to be safe.
    /// </summary>
    public int RequestsPerMinute { get; init; } = 50;
}
