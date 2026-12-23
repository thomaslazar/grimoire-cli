using GrimoireCli.Api;
using GrimoireCli.Configuration;
using GrimoireCli.Services;
using Microsoft.Kiota.Abstractions;

namespace GrimoireCli.Tests.Services;

public class CampaignWikiTrashServiceTests
{
    private static CampaignWikiTrashService Service() =>
        new(new GrimoireApiClient(new AppConfig { Server = "http://example.test", AccessToken = "t" }));

    private static string Uri(RequestInformation info)
    {
        info.PathParameters["baseurl"] = "http://example.test";
        return info.URI.AbsoluteUri;
    }

    [Fact]
    public void ListResolvesToTheWikisTrash()
    {
        var info = Service().ListRequest("c1");
        Assert.Equal(Method.GET, info.HttpMethod);
        Assert.Equal("http://example.test/api/campaigns/c1/wiki/trash", Uri(info));
    }

    [Fact]
    public void RestorePostsToTheTrashedPagesRestoreRoute()
    {
        var info = Service().RestoreRequest("c1", "p1");
        Assert.Equal(Method.POST, info.HttpMethod);
        Assert.Equal("http://example.test/api/campaigns/c1/wiki/trash/p1/restore", Uri(info));
    }

    [Fact]
    public void DeletePurgesTheTrashedPage()
    {
        var info = Service().DeleteRequest("c1", "p1");
        Assert.Equal(Method.DELETE, info.HttpMethod);
        Assert.Equal("http://example.test/api/campaigns/c1/wiki/trash/p1", Uri(info));
    }
}
