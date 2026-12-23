using System.CommandLine;
using GrimoireCli.Output;
using GrimoireCli.Services;

namespace GrimoireCli.Commands;

/// <summary>A wiki page's earlier versions (routers/campaigns/wiki_history.py, v1.12.1).</summary>
public static class CampaignWikiHistoryCommands
{
    private static readonly string[] Visible =
    [
        "Needs read access to the page. A version saved while the page was",
        "author-only, or shared with others, is a 404 to anyone it was hidden from.",
        "Non-GMs read bodies without GM secrets.",
    ];

    public static Command Create()
    {
        var command = new Command("history", "A wiki page's earlier versions");
        command.Subcommands.Add(CreateListCommand());
        command.Subcommands.Add(CreateGetCommand());
        command.Subcommands.Add(CreateRestoreCommand());
        return command;
    }

    private static Option<string> CampaignIdOption() => new("--id") { Description = "Campaign ID", Required = true };

    private static Option<string> PageIdOption() => new("--page-id") { Description = "Wiki page ID", Required = true };

    private static Option<string> RevisionIdOption() => new("--revision-id") { Description = "Version ID", Required = true };

    private static Command CreateListCommand()
    {
        var idOption = CampaignIdOption();
        var pageIdOption = PageIdOption();
        var command = new Command("list", "List a page's versions, newest first") { idOption, pageIdOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            [.. Visible, "",
            "Keeps the newest 200. Saves by one user within 10 minutes merge into",
            "one version."]);
        command.AddExamples("grimoire-cli campaigns wiki history list --id <campaign-id> --page-id <page-id>");
        command.AddResponseExample<Generated.Models.WikiHistoryOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignWikiHistoryService(client).ListAsync(
                parseResult.GetValue(idOption)!, parseResult.GetValue(pageIdOption)!));
            return 0;
        });
        return command;
    }

    private static Command CreateGetCommand()
    {
        var idOption = CampaignIdOption();
        var pageIdOption = PageIdOption();
        var revisionIdOption = RevisionIdOption();
        var command = new Command("get", "Get one version of a page") { idOption, pageIdOption, revisionIdOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top, Visible);
        command.AddExamples("grimoire-cli campaigns wiki history get --id <campaign-id> --page-id <page-id> --revision-id <revision-id>");
        command.AddResponseExample<Generated.Models.WikiRevisionOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignWikiHistoryService(client).GetAsync(
                parseResult.GetValue(idOption)!, parseResult.GetValue(pageIdOption)!, parseResult.GetValue(revisionIdOption)!));
            return 0;
        });
        return command;
    }

    private static Command CreateRestoreCommand()
    {
        var idOption = CampaignIdOption();
        var pageIdOption = PageIdOption();
        var revisionIdOption = RevisionIdOption();
        var command = new Command("restore", "Restore a page's title and body to one version") { idOption, pageIdOption, revisionIdOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "A save like any other: needs edit access, and adds a version of its own.",
            "A non-GM restores the text they can see; the GM's current secrets stay.",
            "",
            "409 while the campaign is archived; 403 while the GM's campaign access",
            "is disabled.");
        command.AddExamples("grimoire-cli campaigns wiki history restore --id <campaign-id> --page-id <page-id> --revision-id <revision-id>");
        command.AddResponseExample<Generated.Models.WikiPageSummaryOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignWikiHistoryService(client).RestoreAsync(
                parseResult.GetValue(idOption)!, parseResult.GetValue(pageIdOption)!, parseResult.GetValue(revisionIdOption)!));
            return 0;
        });
        return command;
    }
}
