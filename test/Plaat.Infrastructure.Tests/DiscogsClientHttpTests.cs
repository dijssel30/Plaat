using DiscogsApiClient;
using DiscogsApiClient.Authentication.Pat;
using DiscogsApiClient.Contract;
using DiscogsApiClient.Contract.Artist;
using DiscogsApiClient.Contract.Label;
using DiscogsApiClient.Contract.Release;
using DiscogsApiClient.Contract.Search;
using DiscogsApiClient.QueryParameters;
using NSubstitute;
using Plaat.Infrastructure.Discogs;
using Shouldly;
using Xunit;

namespace Plaat.Infrastructure.Tests;

public sealed class DiscogsClientHttpTests
{
    private readonly IDiscogsApiClient _discogsApiClient = Substitute.For<IDiscogsApiClient>();

    private DiscogsService Client()
    {
        return new DiscogsService(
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

    [Theory]
    [InlineData('a', "An Artist")]
    [InlineData('l', "A Label")]
    [InlineData('m', "A Master")]
    [InlineData('r', "A Release")]
    [InlineData('r', null, 6)]
    public async Task ResolveReferenceName_ReadsTheRightEndpointAndField(char type, string? expected, int discogsId = 5)
    {
        _discogsApiClient.GetArtist(discogsId, Arg.Any<CancellationToken>())
            .Returns(new Artist(discogsId, "", "", "An Artist", "", "", [], [], [], [], ""));

        _discogsApiClient.GetLabel(discogsId, Arg.Any<CancellationToken>())
            .Returns(new Label(discogsId, "", "A Label", "", "", "", "", [], null!, [], [], ""));

        _discogsApiClient.GetMasterRelease(discogsId, Arg.Any<CancellationToken>())
            .Returns(new MasterRelease(discogsId, 5, 5, "", "", "", "", "", 0, 0, [], [], [], 0, [], [], "A Master", "", []));

        _discogsApiClient.GetRelease(discogsId, Arg.Any<CancellationToken>())
            .Returns(new Release(discogsId, "", "", [], "", [], [], null!, 0, DateTime.Now, DateTime.Now, 0, 0, 0, "", "A Release", "", 0, null, "", null, [], [], [], [], [], [], [], "", 0, false, ""));

        _discogsApiClient.GetRelease(6, Arg.Any<CancellationToken>())
            .Returns(new Release(6, "", "", [], "", [], [], null!, 0, DateTime.Now, DateTime.Now, 0, 0, 0, "", null!, "", 0, null, "", null, [], [], [], [], [], [], [], "", 0, false, ""));

        var name = await Client().ResolveReferenceName(type, 5, CancellationToken.None);

        name.ShouldBe(expected);
    }

}
