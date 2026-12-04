using System.CommandLine;
using GrimoireCli.Api;
using GrimoireCli.Models;
using GrimoireCli.Output;
using GrimoireCli.Services;

namespace GrimoireCli.Commands;

public static class MapsCommand
{
    private static readonly NLog.Logger _logger = NLog.LogManager.GetCurrentClassLogger();

    public static Command Create()
    {
        var command = new Command("maps", "Read and edit map metadata");
        command.Subcommands.Add(CreateListCommand());
        command.Subcommands.Add(CreateFolderCountsCommand());
        command.Subcommands.Add(CreateIndexCommand());
        command.Subcommands.Add(CreateGetCommand());
        command.Subcommands.Add(CreateThumbnailCommand());
        command.Subcommands.Add(CreateFileCommand());
        command.Subcommands.Add(CreatePageCommand());
        command.Subcommands.Add(MapVttCommands.Create());
        command.Subcommands.Add(CreateUpdateCommand());
        command.Subcommands.Add(CreateBatchUpdateCommand());
        command.Subcommands.Add(CreateBatchTagCommand());
        command.Subcommands.Add(MapFolderCommands.Create());
        return command;
    }

    private static Command CreateListCommand()
    {
        var mapTypeOption = new Option<string?>("--map-type") { Description = "Filter by map type" };
        var limitOption = OptionHelpers.Range("--limit", "Results per page; max 100000", 1, 100000);
        limitOption.DefaultValueFactory = _ => 100;
        var offsetOption = OptionHelpers.Range("--offset", "Items to skip", 0);
        var browse = new MediaBrowseOptions();
        var command = new Command("list", "List maps")
        {
            mapTypeOption, limitOption, offsetOption
        };
        browse.AddTo(command, "maps");
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Variants are hidden — only the main copy of a family is listed.",
            "",
            "Page with --offset against total in the response.");
        command.AddExamples(
            "grimoire-cli maps list",
            "grimoire-cli maps list --folder battlemaps --limit 20",
            "grimoire-cli maps list --query \"tag:forest\" --sort added_at --order desc");
        command.AddResponseExample<Generated.Models.MapListResponse>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
            var result = await service.ListAsync(
                parseResult.GetValue(mapTypeOption),
                parseResult.GetValue(limitOption),
                parseResult.GetValue(offsetOption),
                browse.Read(parseResult));
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateFolderCountsCommand()
    {
        var mapTypeOption = new Option<string?>("--map-type") { Description = "Filter by map type" };
        var browse = new MediaBrowseOptions();
        var command = new Command("folder-counts", "Folders holding matching maps, with counts")
        {
            mapTypeOption
        };
        browse.AddTo(command, "maps");
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Each count covers the maps directly in that folder, not its subfolders.",
            "path is relative to the maps/ root; \"\" holds the root's own maps.",
            "",
            "Folders come back in path order; --sort and --order change nothing today.");
        command.AddExamples(
            "grimoire-cli maps folder-counts",
            "grimoire-cli maps folder-counts --tags '[\"__grim:none__\"]'");
        command.AddResponseExample<Generated.Models.FolderGroupsResponse>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
            var result = await service.FolderCountsAsync(
                parseResult.GetValue(mapTypeOption),
                browse.Read(parseResult));
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateIndexCommand()
    {
        var mapTypeOption = new Option<string?>("--map-type") { Description = "Filter by map type" };
        var browse = new MediaBrowseOptions();
        var command = new Command("index", "Where each letter or month starts in the sorted list")
        {
            mapTypeOption
        };
        browse.AddTo(command, "maps");
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Entries come only for --sort name (one per first letter, # for digits",
            "and symbols) and --sort added_at (one per month); other sorts return",
            "none. offset is the run's position in maps list for the same filters.");
        command.AddExamples("grimoire-cli maps index --sort name");
        command.AddResponseExample<Generated.Models.BrowseIndexResponse>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
            var result = await service.IndexAsync(
                parseResult.GetValue(mapTypeOption),
                browse.Read(parseResult));
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateGetCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Map ID", Required = true };
        var command = new Command("get", "Get one map")
        {
            idOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "grid is what detection found, with its own source; grid_width,",
            "grid_height and grid_px are a manual override. All three null means",
            "detection is in charge.");
        command.AddExamples("grimoire-cli maps get --id <map-id>");
        command.AddResponseExample<Generated.Models.MapDetailResponse>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
            var result = await service.GetAsync(parseResult.GetValue(idOption)!);
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateThumbnailCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Map ID", Required = true };
        var outputOption = new Option<string>("--output")
        {
            Description = "Output file path, or '-' for binary to stdout",
            Required = true,
        };
        var command = new Command("thumbnail", "Download the map's rendered thumbnail")
        {
            idOption, outputOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Pregenerated during a scan; 404 when has_thumbnail is false in maps",
            "list.",
            "",
            "--output - writes the image to stdout; a path writes the file and",
            "prints {path, bytes}.");
        command.AddExamples(
            "grimoire-cli maps thumbnail --id <id> --output tavern.webp",
            "grimoire-cli maps thumbnail --id <id> --output - > tavern.webp");
        command.AddResponseExample<SavedFile>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
            await using var stream = await service.ThumbnailAsync(parseResult.GetValue(idOption)!);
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

    private static Command CreateFileCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Map ID", Required = true };
        var outputOption = new Option<string>("--output")
        {
            Description = "Output file path, or '-' for binary to stdout",
            Required = true,
        };
        var command = new Command("file", "Download the map file as stored")
        {
            idOption, outputOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "The original file, whatever its format — use maps page to render a",
            "PDF page as an image.",
            "",
            "--output - writes the file to stdout; a path writes it and prints",
            "{path, bytes}.");
        command.AddExamples(
            "grimoire-cli maps file --id <id> --output tavern.png",
            "grimoire-cli maps file --id <id> --output - > tavern.png");
        command.AddResponseExample<SavedFile>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
            await using var stream = await service.FileAsync(parseResult.GetValue(idOption)!);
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

    private static Command CreatePageCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Map ID", Required = true };
        var pageOption = OptionHelpers.Range("--page", "1-based page number; max 1000000", 1, 1_000_000);
        pageOption.Required = true;
        var widthOption = new Option<int?>("--width") { Description = "Target pixel width" };
        var outputOption = new Option<string>("--output")
        {
            Description = "Output file path, or '-' for binary to stdout",
            Required = true,
        };
        var command = new Command("page", "Render one page of a PDF map as WebP")
        {
            idOption, pageOption, widthOption, outputOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "An image map accepts page 1 only and is re-encoded as WebP, shrunk to",
            "--width but never enlarged; an SVG is streamed as stored.",
            "",
            "--width defaults to 1600 and takes 16-3000; outside that is a 422.",
            "",
            "--output - writes the image to stdout; a path writes it and prints",
            "{path, bytes}.");
        command.AddExamples(
            "grimoire-cli maps page --id <id> --page 1 --output page1.webp",
            "grimoire-cli maps page --id <id> --page 1 --width 800 --output -");
        command.AddResponseExample<SavedFile>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
            await using var stream = await service.PageAsync(
                parseResult.GetValue(idOption)!,
                parseResult.GetValue(pageOption)!.Value,
                parseResult.GetValue(widthOption));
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

    private static Command CreateUpdateCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Map ID", Required = true };
        var inputOption = new Option<string?>("--input") { Description = "Read the body from this file" };
        var stdinOption = new Option<bool>("--stdin") { Description = "Read the body from stdin" };
        var command = new Command("update", "Update one map's metadata")
        {
            idOption, inputOption, stdinOption
        };
        command.AddRoleRequired("gm or admin");
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Clear description, map_type or grid_size with \"\"; an explicit null",
            "does nothing.",
            "",
            "tags replace the set. To add without removing, use batch-tag.",
            "",
            "grid_width, grid_height and grid_px take 0 to clear the override and",
            "resume detection. batch-update cannot: it drops a 0 silently.",
            "",
            "grid_width and grid_height are 0-1000, grid_px 0 or 4-2000; outside that is",
            "a 422.",
            "",
            "Responds {\"status\": \"ok\", \"grid_warning\": …} and echoes no field",
            "values. grid_warning is advisory — the write succeeded either way.",
            "Read back with: grimoire-cli maps get --id <id>");
        command.AddExamples(
            "grimoire-cli maps update --id <id> --input grid.json",
            "echo '{\"grid_px\":70}' | grimoire-cli maps update --id <id> --stdin",
            "echo '{\"grid_px\":0}' | grimoire-cli maps update --id <id> --stdin");
        command.AddHelpSection("Limits", HelpSectionPosition.Top, "tags: at most 200.");
        command.AddRequestShape<Generated.Models.MapUpdate>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.MapUpdate.CreateFromDiscriminatorValue,
                    "pass it with --id");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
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
        var command = new Command("batch-update", "Update many maps in one transaction")
        {
            inputOption, stdinOption
        };
        command.AddRoleRequired("gm or admin");
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "1 to 1000 items. Each item requires id.",
            "",
            "Only an unresolved id lands in errors, and the rest apply. Exit 3 is",
            "HTTP 200 with a non-empty errors list — a partial write.",
            "",
            "Nothing else is per-item: a schema-invalid item 422s the whole batch",
            "and nothing is written. grid_width and grid_height are 0-1000, grid_px",
            "0 or 4-2000, and no tag may contain / or \\.",
            "",
            "A grid field sent as 0 is dropped here, so this cannot clear an",
            "override — maps update can.");
        command.AddExamples(
            "grimoire-cli maps batch-update --input items.json",
            "jq -c '{items: .}' edits.json | grimoire-cli maps batch-update --stdin");
        command.AddHelpSection("Limits", HelpSectionPosition.Top, "tags: at most 200 per item.");
        command.AddRequestShape<Generated.Models.MapBulkUpdate>();
        command.AddResponseExample<Generated.Models.BulkResult>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.MapBulkUpdate.CreateFromDiscriminatorValue,
                    "pass each id inside items");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
            var result = await service.BatchUpdateAsync(body);
            ConsoleOutput.WriteRawJson(result);
            return BulkExit.CodeFor(GrimoireApiClient.HasItems(result, "errors"));
        });
        return command;
    }

    private static Command CreateBatchTagCommand()
    {
        var inputOption = new Option<string?>("--input") { Description = "Read the body from this file" };
        var stdinOption = new Option<bool>("--stdin") { Description = "Read the body from stdin" };
        var command = new Command("batch-tag", "Add tags to many maps, additively")
        {
            inputOption, stdinOption
        };
        command.AddRoleRequired("gm or admin");
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "1 to 1000 ids, and at least one tag; an empty list either side is a 422.",
            "",
            "Additive — it never removes a tag. maps update replaces the set.",
            "",
            "Only an unresolved id lands in errors. Exit 3 is HTTP 200 with a",
            "non-empty errors list — a partial write. A tag containing / or \\ is a",
            "422 on the whole request, which writes nothing.");
        command.AddExamples(
            "grimoire-cli maps batch-tag --input tags.json",
            "echo '{\"ids\":[\"<id>\"],\"tags\":[\"dungeon\"]}' | grimoire-cli maps batch-tag --stdin");
        command.AddHelpSection("Limits", HelpSectionPosition.Top, "tags: at most 200.");
        command.AddRequestShape<Generated.Models.BulkAddTags>();
        command.AddResponseExample<Generated.Models.BulkTagResult>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.BulkAddTags.CreateFromDiscriminatorValue,
                    "pass each id inside ids");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            var service = new MapsService(client);
            var result = await service.BatchTagAsync(body);
            ConsoleOutput.WriteRawJson(result);
            return BulkExit.CodeFor(GrimoireApiClient.HasItems(result, "errors"));
        });
        return command;
    }
}
