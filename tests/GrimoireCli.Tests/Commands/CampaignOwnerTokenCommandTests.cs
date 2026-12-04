using GrimoireCli.Commands;

namespace GrimoireCli.Tests.Commands;

public class CampaignOwnerTokenCommandTests
{
    private static System.CommandLine.ParseResult Parse(params string[] args) => CampaignsCommand.Create().Parse(["owner", "token", .. args]);

    [Fact]
    public void GroupHoldsExactlyTheThreeCommands()
    {
        var token = CampaignsCommand.Create().Subcommands.Single(c => c.Name == "owner").Subcommands.Single(c => c.Name == "token");
        Assert.Equal(["get", "upload", "delete"], token.Subcommands.Select(c => c.Name));
    }

    [Theory]
    [InlineData("get", "--output", "-")]
    [InlineData("upload", "--file", "f")]
    [InlineData("delete")]
    public void EveryCommandNeedsId(params string[] rest)
    {
        Assert.NotEmpty(Parse(rest).Errors);
        Assert.Empty(Parse([rest[0], "--id", "c", .. rest[1..]]).Errors);
    }

    [Fact]
    public void GetNeedsOutput() => Assert.NotEmpty(Parse("get", "--id", "c").Errors);

    [Fact]
    public void UploadNeedsFile() => Assert.NotEmpty(Parse("upload", "--id", "c").Errors);
}
