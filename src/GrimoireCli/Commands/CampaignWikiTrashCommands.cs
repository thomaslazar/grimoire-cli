using System.CommandLine;
using GrimoireCli.Output;
using GrimoireCli.Services;

namespace GrimoireCli.Commands;

/// <summary>A campaign wiki's trash (routers/campaigns/wiki_trash.py, v1.12.1).</summary>
public static class CampaignWikiTrashCommands
{
    public static Command Create()
    {
        var command = new Command("trash", "Deleted wiki pages, kept 30 days");
        command.Subcommands.Add(CreateListCommand());
        command.Subcommands.Add(CreateRestoreCommand());
        command.Subcommands.Add(CreateDeleteCommand());
        return command;
    }

    private static Option<string> CampaignIdOption() => new("--id") { Description = "Campaign ID", Required = true };

    private static Option<string> PageIdOption() => new("--page-id") { Description = "Trashed page ID", Required = true };

    private static Command CreateListCommand()
    {
        var idOption = CampaignIdOption();
        var command = new Command("list", "List trashed pages, newest delete first") { idOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Only pages you could read before they were deleted. Expired pages are",
            "purged as the list is read.");
        command.AddExamples("grimoire-cli campaigns wiki trash list --id <campaign-id>");
        command.AddResponseExampleArray<Generated.Models.WikiTrashItemOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignWikiTrashService(client).ListAsync(parseResult.GetValue(idOption)!));
            return 0;
        });
        return command;
    }

    private static Command CreateRestoreCommand()
    {
        var idOption = CampaignIdOption();
        var pageIdOption = PageIdOption();
        var command = new Command("restore", "Put a trashed page back") { idOption, pageIdOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Whoever could delete it, or whoever deleted it, else 403. Comes back",
            "under its own id, with its history and pins; under its old parent if",
            "that still exists and you can edit it, else at the top level. 409 if a",
            "page with that id is already in the wiki.",
            "",
            "409 while the campaign is archived; 403 while the GM's campaign access",
            "is disabled.");
        command.AddExamples("grimoire-cli campaigns wiki trash restore --id <campaign-id> --page-id <page-id>");
        command.AddResponseExample<Generated.Models.WikiPageSummaryOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignWikiTrashService(client).RestoreAsync(
                parseResult.GetValue(idOption)!, parseResult.GetValue(pageIdOption)!));
            return 0;
        });
        return command;
    }

    private static Command CreateDeleteCommand()
    {
        var idOption = CampaignIdOption();
        var pageIdOption = PageIdOption();
        var command = new Command("delete", "Delete a trashed page for good") { idOption, pageIdOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Irreversible: the page and its history are gone. Whoever could delete",
            "the page, else 403.",
            "",
            "409 while the campaign is archived; 403 while the GM's campaign access",
            "is disabled.");
        command.AddExamples("grimoire-cli campaigns wiki trash delete --id <campaign-id> --page-id <page-id>");
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignWikiTrashService(client).DeleteAsync(
                parseResult.GetValue(idOption)!, parseResult.GetValue(pageIdOption)!));
            return 0;
        });
        return command;
    }
}
