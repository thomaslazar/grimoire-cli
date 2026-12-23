using GrimoireCli.Api;
using GrimoireCli.Configuration;
using GrimoireCli.Services;
using Microsoft.Kiota.Abstractions;

namespace GrimoireCli.Tests.Services;

public class CampaignWikiHistoryServiceTests
{
    private static CampaignWikiHistoryService Service() =>
        new(new GrimoireApiClient(new AppConfig { Server = "http://example.test", AccessToken = "t" }));

    private static string Uri(RequestInformation info)
    {
        info.PathParameters["baseurl"] = "http://example.test";
        return info.URI.AbsoluteUri;
    }

    [Fact]
    public void ListResolvesToThePagesHistory()
    {
        var info = Service().ListRequest("c1", "p1");
        Assert.Equal(Method.GET, info.HttpMethod);
        Assert.Equal("http://example.test/api/campaigns/c1/wiki/p1/history", Uri(info));
    }

    [Fact]
    public void GetResolvesToOneVersion()
    {
        var info = Service().GetRequest("c1", "p1", "r1");
        Assert.Equal(Method.GET, info.HttpMethod);
        Assert.Equal("http://example.test/api/campaigns/c1/wiki/p1/history/r1", Uri(info));
    }

    [Fact]
    public void RestorePostsToTheVersionsRestoreRoute()
    {
        var info = Service().RestoreRequest("c1", "p1", "r1");
        Assert.Equal(Method.POST, info.HttpMethod);
        Assert.Equal("http://example.test/api/campaigns/c1/wiki/p1/history/r1/restore", Uri(info));
    }
}
