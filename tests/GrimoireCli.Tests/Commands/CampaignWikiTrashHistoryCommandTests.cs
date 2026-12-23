using GrimoireCli.Commands;

namespace GrimoireCli.Tests.Commands;

public class CampaignWikiTrashHistoryCommandTests
{
    private static System.CommandLine.ParseResult Parse(params string[] args) =>
        CampaignsCommand.Create().Parse(["wiki", .. args]);

    private static string RenderHelp(params string[] path) =>
        HelpRenderer.Render(CampaignsCommand.Create(), ["campaigns", "wiki", .. path], full: false);

    [Fact]
    public void HistoryGetNeedsARevisionId()
    {
        Assert.NotEmpty(Parse("history", "get", "--id", "c", "--page-id", "p").Errors);
        Assert.Empty(Parse("history", "get", "--id", "c", "--page-id", "p", "--revision-id", "r").Errors);
    }

    [Fact]
    public void TrashRestoreNeedsAPageId()
    {
        Assert.NotEmpty(Parse("trash", "restore", "--id", "c").Errors);
        Assert.Empty(Parse("trash", "restore", "--id", "c", "--page-id", "p").Errors);
    }

    [Theory]
    [InlineData("history", "restore")]
    [InlineData("trash", "restore")]
    [InlineData("trash", "delete")]
    public void WritesCarryNoRoleTag(string group, string verb)
        => Assert.DoesNotContain("Role required", RenderHelp(group, verb));
}
