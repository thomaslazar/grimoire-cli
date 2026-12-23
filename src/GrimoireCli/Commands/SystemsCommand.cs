using System.CommandLine;
using GrimoireCli.Api;
using GrimoireCli.Output;
using GrimoireCli.Services;

namespace GrimoireCli.Commands;

public static class SystemsCommand
{
    private static readonly NLog.Logger _logger = NLog.LogManager.GetCurrentClassLogger();
    private static readonly string[] SystemSortKeys = ["name", "book_count", "page_count", "year"];
    private static readonly string[] GameTypes = ["ttrpg", "wargame"];
    private static readonly string[] BookSortKeys = ["category", "title", "page_count", "year"];

    public static Command Create()
    {
        var command = new Command("systems", "Game systems (the folders under books/ and armory/)");
        command.Subcommands.Add(CreateListCommand());
        command.Subcommands.Add(CreateGetCommand());
        command.Subcommands.Add(CreateUpdateCommand());
        command.Subcommands.Add(CreateBatchUpdateCommand());
        command.Subcommands.Add(CreateBatchTagCommand());
        command.Subcommands.Add(CreateDeleteCommand());
        command.Subcommands.Add(CoverCommands.Create());
        command.Subcommands.Add(SystemBookCommands.Create());
        command.Subcommands.Add(CreateFactionsCommand());
        foreach (var metadata in MetadataCommands.Create("systems"))
            command.Subcommands.Add(metadata);
        return command;
    }

    private static Command CreateFactionsCommand()
    {
        var idOption = new Option<string>("--id") { Description = "System ID", Required = true };
        var command = new Command("factions", "List a system's factions, with book counts") { idOption };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "A role-playing system gives an empty list. Every guest gets 403; league",
            "guests use armies factions.");
        command.AddExamples("grimoire-cli systems factions --id <system-id>");
        command.AddResponseExample<Generated.Models.SystemFactionsResponse>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new SystemsService(client).FactionsAsync(parseResult.GetValue(idOption)!));
            return 0;
        });
        return command;
    }

    private static Command CreateListCommand()
    {
        var sortOption = OptionHelpers.Choice("--sort", "Sort field; default name", SystemSortKeys);
        var descOption = new Option<bool>("--desc") { Description = "Sort descending" };
        var genreOption = new Option<string?>("--genre") { Description = "Filter by genre" };
        var familyOption = new Option<string?>("--family") { Description = "Filter by system family" };
        var parentOption = new Option<string?>("--parent-system") { Description = "Filter by parent system" };
        var editionOption = new Option<string?>("--edition") { Description = "Filter by edition" };
        var licenseOption = new Option<string?>("--license") { Description = "Filter by license" };
        var explicitOption = new Option<bool?>("--explicit") { Description = "Filter by explicit flag (true | false); omit for both" };
        var parentIdOption = new Option<string?>("--parent-id") { Description = "List only the children of this container" };
        var includeChildrenOption = new Option<bool>("--include-children") { Description = "Include container children (hidden by default)" };
        var gameTypeOption = OptionHelpers.Choice("--game-type", "Only role-playing (books/) or only wargame (armory/) systems; default both", GameTypes);
        var descriptionCharsOption = new Option<int?>("--description-chars") { Description = "Cut each description to N chars; 0 omits them" };
        var command = new Command("list", "List all game systems")
        {
            gameTypeOption, descriptionCharsOption, sortOption, descOption, genreOption, familyOption,
            parentOption, editionOption, licenseOption, explicitOption,
            parentIdOption, includeChildrenOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Filters are case-insensitive exact matches, not substrings: --edition 5",
            "does not match 5e. A freshly imported system has no metadata and",
            "matches nothing.",
            "",
            "Children are hidden before filters apply, so --genre/--family/--edition/",
            "--license return [] unless --include-children is passed; --parent-id",
            "implies it. A child whose container is hidden from you lists at the top",
            "level with no parent.",
            "",
            "Wargame (armory/) systems are listed alongside role-playing ones, and",
            "one of each may share a name: tell them apart by game_type.",
            "",
            "book_count and total_page_count include books linked onto a system.",
            "--sort book_count|page_count ranks by collection_book_count|",
            "collection_page_count, which add the books of nested systems.");
        command.AddExamples(
            "grimoire-cli systems list",
            "grimoire-cli systems list --sort book_count --desc",
            "grimoire-cli systems list --include-children --family Shadowrun",
            "grimoire-cli systems list --parent-id <container-id>",
            "grimoire-cli systems list --explicit false",
            "grimoire-cli systems list --game-type wargame");
        command.AddResponseExampleArray<Generated.Models.SystemSummary>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new SystemsService(client);
            var result = await service.ListAsync(
                parseResult.GetValue(sortOption),
                parseResult.GetValue(descOption),
                parseResult.GetValue(genreOption),
                parseResult.GetValue(familyOption),
                parseResult.GetValue(parentOption),
                parseResult.GetValue(editionOption),
                parseResult.GetValue(licenseOption),
                parseResult.GetValue(explicitOption),
                parseResult.GetValue(parentIdOption),
                parseResult.GetValue(includeChildrenOption),
                parseResult.GetValue(gameTypeOption),
                parseResult.GetValue(descriptionCharsOption));
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateGetCommand()
    {
        var idOption = new Option<string>("--id") { Description = "System ID", Required = true };
        var bookSortOption = OptionHelpers.Choice("--book-sort", "Sort the books; default category", BookSortKeys);
        var bookDescOption = new Option<bool>("--book-desc") { Description = "Sort the books descending" };
        var genreOption = new Option<string?>("--genre") { Description = "Keep only books with this genre" };
        var categoryOption = new Option<string?>("--category") { Description = "Keep only books in this category; see Categories" };
        var explicitOption = new Option<bool?>("--explicit") { Description = "Keep only books with this explicit flag (true | false)" };
        var includeBooksOption = new Option<bool?>("--include-books") { Description = "false returns books empty (true | false); default true" };
        var command = new Command("get", "Get one game system, with its books")
        {
            idOption, bookSortOption, bookDescOption, genreOption, categoryOption, explicitOption, includeBooksOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "--genre, --category and --explicit filter the books, not the system;",
            "book_count and total_page_count are recomputed from what survives.",
            "",
            "books includes books linked onto the system from another (is_linked),",
            "and the counts include them.",
            "",
            "--genre is case-insensitive. --book-desc applies only to --book-sort",
            "title|page_count|year.",
            "",
            "--include-books false ignores the book filters: book_count and",
            "total_page_count then cover every book the account can see.");
        BookCategoryHelp.AddTo(command);
        command.AddExamples(
            "grimoire-cli systems get --id <system-id>",
            "grimoire-cli systems get --id <system-id> --category core",
            "grimoire-cli systems get --id <system-id> --book-sort page_count --book-desc");
        command.AddResponseExample<Generated.Models.SystemDetail>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new SystemsService(client);
            var result = await service.GetAsync(
                parseResult.GetValue(idOption)!,
                parseResult.GetValue(bookSortOption),
                parseResult.GetValue(bookDescOption),
                parseResult.GetValue(genreOption),
                parseResult.GetValue(categoryOption),
                parseResult.GetValue(explicitOption),
                parseResult.GetValue(includeBooksOption));
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateUpdateCommand()
    {
        var idOption = new Option<string>("--id") { Description = "System ID", Required = true };
        var inputOption = new Option<string?>("--input") { Description = "Read the body from this file" };
        var stdinOption = new Option<bool>("--stdin") { Description = "Read the body from stdin" };
        var command = new Command("update", "Update one game system's metadata")
        {
            idOption, inputOption, stdinOption
        };
        command.AddRoleRequired("gm or admin");
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Renaming is permanent: setting name marks it custom, and the scanner",
            "never re-derives it from the folder again. A name already taken by any",
            "system, wargames included, is a 409.",
            "",
            "Clear a field with \"\"; an explicit null does nothing. codex_id and",
            "year cannot be cleared: \"\" is a 422. year is 0-9999.",
            "",
            "Prefer genres and character_builder_urls; the singles are legacy.",
            "",
            "access_level needs admin: 403 otherwise. URLs must be http(s): 422",
            "otherwise.",
            "",
            "genres, license, parent_system, system_family and dice_materials draw",
            "on vocabularies: genres list, licenses list, parent-systems list,",
            "system-families list, dice-materials list. Submit the name, not the id.",
            "Nothing validates against them — an unmatched value is stored as written.",
            "",
            "Responds {\"status\": \"ok\"} and echoes nothing — read back with:",
            "grimoire-cli systems get --id <id>",
            "",
            "tags: at most 200.");
        command.AddExamples(
            "grimoire-cli systems update --id <id> --input metadata.json",
            "echo '{\"system_family\":\"Shadowrun\"}' | grimoire-cli systems update --id <id> --stdin");
        command.AddRequestShape<Generated.Models.GameSystemUpdate>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.GameSystemUpdate.CreateFromDiscriminatorValue,
                    "pass it with --id");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            var service = new SystemsService(client);
            var response = await service.UpdateAsync(parseResult.GetValue(idOption)!, body);
            ConsoleOutput.WriteRawJson(response);
            return 0;
        });
        return command;
    }

    private static Command CreateBatchUpdateCommand()
    {
        var inputOption = new Option<string?>("--input") { Description = "Read the body from this file" };
        var stdinOption = new Option<bool>("--stdin") { Description = "Read the body from stdin" };
        var command = new Command("batch-update", "Update many game systems in one transaction")
        {
            inputOption, stdinOption
        };
        command.AddRoleRequired("gm or admin");
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "At most 1000 items. Each item requires id, plus any of the other",
            "fields.",
            "",
            "Skip-and-continue: a bad id or item lands in errors, the rest apply.",
            "Exit 3 is HTTP 200 with a non-empty errors list — a partial write.",
            "updated lists the ids that resolved, not the fields that changed.",
            "",
            "Renaming is permanent and \"\" not null clears a field, codex_id and",
            "year aside — see systems update.",
            "",
            "Non-admin: access_level fails only its item. A non-http(s) URL or a",
            "year outside 0-9999 422s the whole batch.",
            "",
            "tags: at most 200 per item.");
        command.AddExamples(
            "grimoire-cli systems batch-update --input items.json",
            "jq -c '{items: .}' edits.json | grimoire-cli systems batch-update --stdin");
        command.AddRequestShape<Generated.Models.GameSystemBulkUpdate>();
        command.AddResponseExample<Generated.Models.BulkResult>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.GameSystemBulkUpdate.CreateFromDiscriminatorValue,
                    "put it in each item");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            var result = await new SystemsService(client).BatchUpdateAsync(body);
            ConsoleOutput.WriteRawJson(result);
            return BulkExit.CodeFor(GrimoireApiClient.HasItems(result, "errors"));
        });
        return command;
    }

    private static Command CreateDeleteCommand()
    {
        var idOption = new Option<string>("--id") { Description = "System ID", Required = true };
        var command = new Command("delete", "Delete an empty system") { idOption };
        command.AddRoleRequired("gm or admin");
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Only a system with no present books, child systems, campaigns or books",
            "linked onto it; otherwise a 409 giving the reason. Books marked missing",
            "are deleted with it.",
            "",
            "A system whose folder is still in the library is registered again by",
            "the next scan.");
        command.AddExamples("grimoire-cli systems delete --id <system-id>");
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            ConsoleOutput.WriteRawJson(await new SystemsService(client).DeleteAsync(parseResult.GetValue(idOption)!));
            return 0;
        });
        return command;
    }

    private static Command CreateBatchTagCommand()
    {
        var inputOption = new Option<string?>("--input") { Description = "Read the body from this file" };
        var stdinOption = new Option<bool>("--stdin") { Description = "Read the body from stdin" };
        var command = new Command("batch-tag", "Add tags to many game systems")
        {
            inputOption, stdinOption
        };
        command.AddRoleRequired("gm or admin");
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "ids and tags are both required and non-empty; max 1000 ids.",
            "",
            "Additive only: merges with existing tags, never removes one. To",
            "replace a set, use batch-update with tags.",
            "",
            "Exit 3 is HTTP 200 with a non-empty errors list — some ids did not",
            "resolve while the rest were tagged.",
            "",
            "tags: at most 200.");
        command.AddExamples(
            "grimoire-cli systems batch-tag --input tags.json",
            "echo '{\"ids\":[\"<id>\"],\"tags\":[\"cyberpunk\"]}' | grimoire-cli systems batch-tag --stdin");
        command.AddRequestShape<Generated.Models.BulkAddTags>();
        command.AddResponseExample<Generated.Models.BulkTagResult>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.BulkAddTags.CreateFromDiscriminatorValue,
                    "put it in ids");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            var result = await new SystemsService(client).BatchTagAsync(body);
            ConsoleOutput.WriteRawJson(result);
            return BulkExit.CodeFor(GrimoireApiClient.HasItems(result, "errors"));
        });
        return command;
    }
}
