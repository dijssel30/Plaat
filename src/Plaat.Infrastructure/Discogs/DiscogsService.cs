using System.Text.RegularExpressions;
using DiscogsApiClient;
using DiscogsApiClient.Authentication.Pat;
using DiscogsApiClient.Contract;
using DiscogsApiClient.Contract.Artist;
using DiscogsApiClient.Contract.Label;
using DiscogsApiClient.Contract.Release;
using DiscogsApiClient.Contract.Search;
using DiscogsApiClient.QueryParameters;

namespace Plaat.Infrastructure.Discogs;

internal sealed partial class DiscogsService(
    IDiscogsApiClient discogsApiClient,
    IDiscogsPatAuthenticationProvider authProvider,
    DiscogsOptions options) : IDiscogsService, IDisposable
{
    private readonly DiscogsRateLimiter _rateLimiter = new(options);

    // Discogs disambiguates same-named artists by appending " (n)" to the title,
    // e.g. "Sam Smith (12)". Results come back ordered by relevance/popularity, so
    // stripping the suffix before matching and taking the first hit picks the most
    // popular exact match rather than requiring the raw title (with its arbitrary
    // number) to equal the local artist name.
    [GeneratedRegex(@"\s\(\d+\)$")]
    private static partial Regex DisambiguationSuffixRegex();

    private static string StripDisambiguationSuffix(string title)
    {
        return DisambiguationSuffixRegex().Replace(title.Trim(), string.Empty);
    }

    public async Task<DiscogsSearchArtist?> SearchArtistByExactName(string name, CancellationToken cancellationToken)
    {
        var query = Uri.EscapeDataString(name);

        await _rateLimiter.WaitForPermitAsync(cancellationToken);

        authProvider.Authenticate(options.PersonalAccessToken);

        var artists = await discogsApiClient.SearchDatabase(new SearchQueryParameters { Query = query, Type = "artist" }, null, cancellationToken);

        if (artists is null)
        {
            return null;
        }

        var trimmedName = name.Trim();

        var match = artists.Results?.FirstOrDefault(r =>
            r.ResultType is SearchResultType.Artist
            && r.Title is not null
            && string.Equals(StripDisambiguationSuffix(r.Title), trimmedName, StringComparison.OrdinalIgnoreCase));

        return match is null
            ? null
            : new DiscogsSearchArtist(match.Id, StripDisambiguationSuffix(match.Title!));
    }

    public async Task<DiscogsArtistDetails?> GetArtistById(int discogsArtistId, CancellationToken cancellationToken)
    {
        await _rateLimiter.WaitForPermitAsync(cancellationToken);

        authProvider.Authenticate(options.PersonalAccessToken);

        try
        {
            var discogsArtist = await discogsApiClient.GetArtist(discogsArtistId, cancellationToken);

            if (discogsArtist is null || string.IsNullOrEmpty(discogsArtist.Name))
            {
                return null;
            }

            var image = discogsArtist.Images.FirstOrDefault(i => i.Type is ImageType.Primary)
                        ?? discogsArtist.Images.FirstOrDefault();

            return new DiscogsArtistDetails(discogsArtist.Id, discogsArtist.Name, discogsArtist.Profile, image?.ResourceUrl);
        }
        catch // I don't know what exception the source generator throws if unknown
        {
            return null;
        }
    }

    private readonly union DiscogsReference(Artist, Label, MasterRelease, Release);

    public async Task<string?> ResolveReferenceName(char referenceType, int discogsId, CancellationToken cancellationToken)
    {
        await _rateLimiter.WaitForPermitAsync(cancellationToken);

        authProvider.Authenticate(options.PersonalAccessToken);

        DiscogsReference? discogsReference = referenceType switch
        {
            'a' => await discogsApiClient.GetArtist(discogsId, cancellationToken),
            'l' => await discogsApiClient.GetLabel(discogsId, cancellationToken),
            'm' => await discogsApiClient.GetMasterRelease(discogsId, cancellationToken),
            'r' => await discogsApiClient.GetRelease(discogsId, cancellationToken),
            _ => null,
        };

        return discogsReference switch
        {
            Artist artist => artist.Name,
            Label label => label.Name,
            MasterRelease master => master.Title,
            Release release => release.Title,
            null => null
        };
    }

    public void Dispose()
    {
        _rateLimiter.Dispose();
    }
}
