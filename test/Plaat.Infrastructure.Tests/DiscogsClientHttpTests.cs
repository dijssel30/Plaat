using System.Net;
using DiscogsApiClient;
using DiscogsApiClient.Authentication.Pat;
using DiscogsApiClient.Contract;
using DiscogsApiClient.Contract.Artist;
using DiscogsApiClient.Contract.Label;
using DiscogsApiClient.Contract.Search;
using DiscogsApiClient.QueryParameters;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Plaat.Infrastructure.Discogs;
using Shouldly;
using Xunit;

namespace Plaat.Infrastructure.Tests;

public sealed class DiscogsClientHttpTests
{
    private readonly IDiscogsApiClient _discogsApiClient = Substitute.For<IDiscogsApiClient>();

    private  DiscogsClient Client()
    {
        return new DiscogsClient(
            _discogsApiClient,
            Substitute.For<IDiscogsPatAuthenticationProvider>(),
            new DiscogsOptions { RequestsPerMinute = 1000, PersonalAccessToken = "PAT" });
    }

    [Fact]
    public async Task SearchArtistByExactName_EscapesQueryAndSkipsNonArtistOrUntitledResults()
    {
        _discogsApiClient.SearchDatabase(Arg.Any<SearchQueryParameters>(), Arg.Any<PaginationQueryParameters>(),
            Arg.Any<CancellationToken>())
            .Returns(new SearchResultsResponse(null!,
            [
                new SearchResult(1, "AC/DC", "", SearchResultType.Label, "", "", null, null, null, "", null, null, [], [], [], [], [], null, [], null, null!),
                new SearchResult(2, null!, "", SearchResultType.Artist, "", "", null, null, null, "", null, null, [], [], [], [], [], null, [], null, null!),
                new SearchResult(3, "AC/DC", "", SearchResultType.Artist, "", "", null, null, null, "", null, null, [], [], [], [], [], null, [], null, null!)
            ]));

        _discogsApiClient.GetLabel(1, Arg.Any<CancellationToken>())
            .Returns(new Label(1, "", "AC/DC", "", "", "", "", [], null!, [], [], ""));
        _discogsApiClient.GetArtist(2, Arg.Any<CancellationToken>())
            .Returns(new Artist(2, "", "", null!, "", "", [], [], [], [], ""));
        _discogsApiClient.GetArtist(3, Arg.Any<CancellationToken>())
            .Returns(new Artist(3, "", "", "AC/DC", "", "", [], [], [], [], ""));

        var result = await Client().SearchArtistByExactName(" AC/DC ", CancellationToken.None);

        result.ShouldBe(new DiscogsSearchArtist(3, "AC/DC"));
    }

    [Fact]
    public async Task SearchArtistByExactName_NoResults_ReturnsNull()
    {
        _discogsApiClient.SearchDatabase(Arg.Any<SearchQueryParameters>(), Arg.Any<PaginationQueryParameters>(),
                Arg.Any<CancellationToken>())
            .Returns(new SearchResultsResponse(null!, []));

        (await Client().SearchArtistByExactName("x", CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task SearchArtistByExactName_NullResult_ReturnsNull()
    {
        _discogsApiClient.SearchDatabase(Arg.Any<SearchQueryParameters>(), Arg.Any<PaginationQueryParameters>(),
                Arg.Any<CancellationToken>())!
            .Returns(null as SearchResultsResponse);

        (await Client().SearchArtistByExactName("x", CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task GetArtistById_PrefersThePrimaryImage()
    {
        _discogsApiClient.GetArtist(7, Arg.Any<CancellationToken>())
            .Returns(new Artist(7, "", "", "Band", "Bio", "",
                [
                    new Image(ImageType.Secondary, "https://img/2.jpg", "https://img/2.jpg", "", 0, 0),
                    new Image(ImageType.Primary, "https://img/1.jpg", "https://img/1.jpg", "", 0, 0),
                ], [], [], [], ""));

        var details = await Client().GetArtistById(7, CancellationToken.None);

        details.ShouldBe(new DiscogsArtistDetails(7, "Band", "Bio", "https://img/1.jpg"));
    }

    [Fact]
    public async Task GetArtistById_WithoutPrimaryImage_UsesTheFirst()
    {
        _discogsApiClient.GetArtist(7, Arg.Any<CancellationToken>())
            .Returns(new Artist(7, "", "", "Band", "Bio", "",
            [
                new Image(ImageType.Secondary, "https://img/2.jpg", "https://img/2.jpg", "", 0, 0),
            ], [], [], [], ""));

        (await Client().GetArtistById(7, CancellationToken.None))!.ImageUri.ShouldBe("https://img/2.jpg");
    }

    [Fact]
    public async Task GetArtistById_WithoutImages_HasNoImage()
    {
        _discogsApiClient.GetArtist(7, Arg.Any<CancellationToken>())
            .Returns(new Artist(7, "", "", "Band", null!, "",
            [], [], [], [], ""));

        var details = await Client().GetArtistById(7, CancellationToken.None);

        details!.ImageUri.ShouldBeNull();
        details.Profile.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task GetArtistById_WithoutName_ReturnsNull(string? name)
    {
        _discogsApiClient.GetArtist(7, Arg.Any<CancellationToken>())
            .Returns(new Artist(7, "", "", name!, "Bio", "",
                [], [], [], [], ""));

        (await Client().GetArtistById(7, CancellationToken.None)).ShouldBeNull();
    }
}
