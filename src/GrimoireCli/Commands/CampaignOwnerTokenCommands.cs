using System.CommandLine;
using GrimoireCli.Models;
using GrimoireCli.Output;
using GrimoireCli.Services;

namespace GrimoireCli.Commands;

public static class CampaignOwnerTokenCommands
{
    private static readonly NLog.Logger _logger = NLog.LogManager.GetCurrentClassLogger();

    public static Command Create()
    {
        var command = new Command("token", "The campaign owner's token");
        command.Subcommands.Add(CreateGetCommand());
        command.Subcommands.Add(CreateUploadCommand());
        command.Subcommands.Add(CreateDeleteCommand());
        return command;
    }

    private static Option<string> IdOption() => new("--id") { Description = "Campaign ID", Required = true };

    private static Command CreateGetCommand()
    {
        var idOption = IdOption();
        var outputOption = new Option<string>("--output")
        {
            Description = "Output file path, or '-' for the image to stdout",
            Required = true,
        };
        var command = new Command("get", "Download the character token")
        {
            idOption, outputOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Anyone who can see the campaign. 404 when the slot is empty.",
            "",
            "--output - writes the bytes to stdout; a path writes the file and prints",
            "{path, bytes}.");
        command.AddExamples("grimoire-cli campaigns owner token get --id <campaign-id> --output token.png");
        command.AddResponseExample<SavedFile>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            await using var stream = await new CampaignOwnerTokenService(client).GetAsync(
                parseResult.GetValue(idOption)!);
            try
            {
                await ConsoleOutput.WriteStreamAsync(stream, parseResult.GetValue(outputOption)!);
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            return 0;
        });
        return command;
    }

    private static Command CreateUploadCommand()
    {
        var idOption = IdOption();
        var fileOption = new Option<string>("--file") { Description = "Path to a PNG, JPEG, WebP or GIF", Required = true };
        var command = new Command("upload", "Upload the character token")
        {
            idOption, fileOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Campaign owner only; 409 while the campaign is archived.",
            "",
            "PNG, JPEG, WebP or GIF, max 5 MB; replaces the current image and clears",
            "the web token editor's recipe.");
        command.AddExamples("grimoire-cli campaigns owner token upload --id <campaign-id> --file token.png");
        command.AddResponseExample<Generated.Models.OwnerTokenUploadOut>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            string result;
            try
            {
                result = await new CampaignOwnerTokenService(client).UploadAsync(
                    parseResult.GetValue(idOption)!, parseResult.GetValue(fileOption)!);
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateDeleteCommand()
    {
        var idOption = IdOption();
        var command = new Command("delete", "Remove the character token")
        {
            idOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Campaign owner only; 409 while the campaign is archived.",
            "A no-op when the slot is empty.");
        command.AddExamples("grimoire-cli campaigns owner token delete --id <campaign-id>");
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new CampaignOwnerTokenService(client).DeleteAsync(
                parseResult.GetValue(idOption)!));
            return 0;
        });
        return command;
    }
}
