using System.CommandLine;
using GrimoireCli.Output;
using GrimoireCli.Services;

namespace GrimoireCli.Commands;

public static class CampaignsCommand
{
    private static readonly NLog.Logger _logger = NLog.LogManager.GetCurrentClassLogger();
    private static readonly string[] OwnerOnly =
    [
        "Owner only, no admin override. 403 also when the owner's campaign",
        "access is disabled; 409 while the campaign is archived.",
    ];

    public static Command Create()
    {
        var command = new Command("campaigns", "Campaigns and the library items linked into them");
        command.Subcommands.Add(CreateListCommand());
        command.Subcommands.Add(CreateGetCommand());
        command.Subcommands.Add(CreateCreateCommand());
        command.Subcommands.Add(CreateUpdateCommand());
        command.Subcommands.Add(CreateArchiveCommand("archive", "Archive a campaign", true,
            "Campaign owner only.", "", "Hides it from every member's list unless --include-archived, and freezes", "it read-only for everyone, owner included."));
        command.Subcommands.Add(CreateArchiveCommand("unarchive", "Unarchive a campaign", false, "Campaign owner only."));
        command.Subcommands.Add(CreateConvertCommand());
        command.Subcommands.Add(CreateDeleteCommand());
        command.Subcommands.Add(CampaignResourcesCommands.Create());
        command.Subcommands.Add(CampaignCategoriesCommands.Create());
        command.Subcommands.Add(CampaignFilesCommands.Create());
        command.Subcommands.Add(CampaignBannerCommands.Create());
        command.Subcommands.Add(CampaignScheduleCommands.Create());
        command.Subcommands.Add(CampaignCalendarCommands.Create());
        command.Subcommands.Add(CampaignAvailabilityCommands.Create());
        command.Subcommands.Add(CampaignWikiCommands.Create());
        command.Subcommands.Add(CampaignGmScreenCommands.Create());
        command.Subcommands.Add(CampaignMembersCommands.Create());
        var owner = new Command("owner", "The campaign owner");
        owner.Subcommands.Add(CampaignOwnerTokenCommands.Create());
        command.Subcommands.Add(owner);
        command.Subcommands.Add(CampaignGuestsCommands.Create());
        command.Subcommands.Add(CreateInvitesCommand());
        return command;
    }

    private static Command CreateListCommand()
    {
        var archivedOption = new Option<bool>("--include-archived") { Description = "Also list archived campaigns" };
        var command = new Command("list", "List campaigns you own or have joined") { archivedOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Archived campaigns are hidden unless --include-archived; they are",
            "read-only, even for the owner.");
        command.AddExamples("grimoire-cli campaigns list", "grimoire-cli campaigns list --include-archived");
        command.AddResponseExampleArray<Generated.Models.CampaignOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignsService(client).ListAsync(parseResult.GetValue(archivedOption)));
            return 0;
        });
        return command;
    }

    private static Command CreateInvitesCommand()
    {
        var command = new Command("invites", "Your pending campaign invitations");
        command.AddHelpSection("Notes", HelpSectionPosition.Top, "Archived campaigns are left out until they are unarchived.");
        command.AddExamples("grimoire-cli campaigns invites");
        command.AddResponseExampleArray<Generated.Models.CampaignInviteOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignsService(client).InvitesAsync());
            return 0;
        });
        return command;
    }

    private static Command CreateGetCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Campaign ID", Required = true };
        var command = new Command("get", "Get one campaign") { idOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top, "Owner or accepted member only.");
        command.AddExamples("grimoire-cli campaigns get --id <campaign-id>");
        command.AddResponseExample<Generated.Models.CampaignOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignsService(client).GetAsync(parseResult.GetValue(idOption)!));
            return 0;
        });
        return command;
    }

    private static Command CreateCreateCommand()
    {
        var inputOption = new Option<string?>("--input") { Description = "Read the body from this file" };
        var stdinOption = new Option<bool>("--stdin") { Description = "Read the body from stdin" };
        var command = new Command("create", "Create a campaign you own") { inputOption, stdinOption };
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Only name is required. The caller becomes the owner, and only the",
            "owner can write to it afterwards.",
            "",
            "is_gm_campaign true needs the gm or admin role; guests cannot create.",
            "",
            "resources links items at creation, skipping and clamping as resources",
            "bulk does, but category_id is not accepted; an unknown user in",
            "shared_user_ids is a 400 and nothing is created.",
            "",
            "parent_campaign_id must be another campaign of yours (404 otherwise).");
        command.AddExamples(
            "grimoire-cli campaigns create --input campaign.json",
            "echo '{\"name\":\"Curse of Strahd\"}' | grimoire-cli campaigns create --stdin");
        command.AddHelpSection("Limits", HelpSectionPosition.Top, "resources: at most 1000.");
        command.AddRequestShape<Generated.Models.CampaignCreate>();
        command.AddResponseExample<Generated.Models.CampaignOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.CampaignCreate.CreateFromDiscriminatorValue, "it is assigned by the server");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignsService(client).CreateAsync(body));
            return 0;
        });
        return command;
    }

    private static Command CreateUpdateCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Campaign ID", Required = true };
        var inputOption = new Option<string?>("--input") { Description = "Read the body from this file" };
        var stdinOption = new Option<bool>("--stdin") { Description = "Read the body from stdin" };
        var command = new Command("update", "Update a campaign's details") { idOption, inputOption, stdinOption };
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            [.. OwnerOnly, "", "system_name, system_id and parent_campaign_id \"\" clear them.",
            "parent_campaign_id must be another of the owner's campaigns: itself is",
            "400, any other id 404."]);
        command.AddExamples("echo '{\"description\":\"Session zero\"}' | grimoire-cli campaigns update --id <id> --stdin");
        command.AddRequestShape<Generated.Models.CampaignUpdate>();
        command.AddResponseExample<Generated.Models.CampaignOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.CampaignUpdate.CreateFromDiscriminatorValue, "pass it with --id");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignsService(client).UpdateAsync(parseResult.GetValue(idOption)!, body));
            return 0;
        });
        return command;
    }

    private static Command CreateArchiveCommand(string name, string description, bool archived, params string[] notes)
    {
        var idOption = new Option<string>("--id") { Description = "Campaign ID", Required = true };
        var command = new Command(name, description) { idOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top, notes);
        command.AddExamples($"grimoire-cli campaigns {name} --id <campaign-id>");
        command.AddResponseExample<Generated.Models.CampaignOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignsService(client).ArchiveAsync(parseResult.GetValue(idOption)!, archived));
            return 0;
        });
        return command;
    }

    private static Command CreateConvertCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Campaign ID", Required = true };
        var titleOption = new Option<string?>("--gm-title") { Description = "The GM's title shown to the table" };
        var command = new Command("convert-to-group", "Turn a personal campaign into a GM-run group campaign") { idOption, titleOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Campaign owner only; refused while the campaign is archived. Also needs",
            "the gm or admin role (403).",
            "",
            "One-way; 409 if it is already a group campaign. Members, guests and the",
            "schedule start empty; resources and the wiki carry over.");
        command.AddExamples("grimoire-cli campaigns convert-to-group --id <campaign-id> --gm-title \"Dungeon Master\"");
        command.AddResponseExample<Generated.Models.CampaignOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignsService(client).ConvertToGroupAsync(
                parseResult.GetValue(idOption)!, parseResult.GetValue(titleOption)));
            return 0;
        });
        return command;
    }

    private static Command CreateDeleteCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Campaign ID", Required = true };
        var command = new Command("delete", "Delete a campaign and everything in it") { idOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Campaign owner only; works on an archived campaign.",
            "",
            "Deletes its wiki, templates, resources, categories, files, members,",
            "schedule, session notes and rulesets with it. There is no undo. Child",
            "campaigns survive with parent_campaign_id cleared.");
        command.AddExamples("grimoire-cli campaigns delete --id <campaign-id>");
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignsService(client).DeleteAsync(parseResult.GetValue(idOption)!));
            return 0;
        });
        return command;
    }
}
