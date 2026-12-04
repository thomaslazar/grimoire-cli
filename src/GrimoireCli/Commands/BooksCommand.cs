using System.CommandLine;
using GrimoireCli.Api;
using GrimoireCli.Models;
using GrimoireCli.Output;
using GrimoireCli.Services;

namespace GrimoireCli.Commands;

public static class BooksCommand
{
    private static readonly string[] BookSorts = ["title", "added_at"];
    private static readonly string[] Orders = ["asc", "desc"];

    private static readonly NLog.Logger _logger = NLog.LogManager.GetCurrentClassLogger();

    public static Command Create()
    {
        var command = new Command("books", "Read and edit book metadata");
        command.Subcommands.Add(CreateListCommand());
        command.Subcommands.Add(CreateGetCommand());
        command.Subcommands.Add(CreateUpdateCommand());
        command.Subcommands.Add(CreateBatchUpdateCommand());
        command.Subcommands.Add(CreateBatchTagCommand());
        command.Subcommands.Add(CreateReindexCommand());
        command.Subcommands.Add(CreateRescanCommand());
        command.Subcommands.Add(CreateThumbnailCommand());
        command.Subcommands.Add(BookCoverCommands.Create());
        command.Subcommands.Add(BookLinksCommands.Create());
        command.Subcommands.Add(CreateFileCommand());
        command.Subcommands.Add(CreatePageCommand());
        command.Subcommands.Add(CreateTocCommand());
        command.Subcommands.Add(CreatePageTextCommand());
        command.Subcommands.Add(CreatePageWordsCommand());
        foreach (var metadata in MetadataCommands.Create("books"))
            command.Subcommands.Add(metadata);
        return command;
    }

    private static Command CreateListCommand()
    {
        var systemIdOption = new Option<string?>("--system-id") { Description = "Filter by game system" };
        var categoryOption = new Option<string?>("--category") { Description = "Filter by category; see Categories" };
        var limitOption = new Option<int>("--limit")
        {
            Description = "Results per page (default 100, max 500)",
            DefaultValueFactory = _ => 100,
        };
        var offsetOption = new Option<int?>("--offset") { Description = "Items to skip" };
        var sortOption = OptionHelpers.Choice("--sort", "Row order; default title", BookSorts);
        var orderOption = OptionHelpers.Choice("--order", "Sort direction; default asc for title, desc for added_at", Orders);
        var addedSinceOption = new Option<string?>("--added-since") { Description = "Only books added at or after this ISO 8601 time" };
        var command = new Command("list", "List books (defaults to 100 results)")
        {
            systemIdOption, categoryOption, limitOption, offsetOption, sortOption, orderOption, addedSinceOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Rows are a reduced shape — no tags, language, isbn, authors, artists,",
            "genres, urls or description. systems get returns every book in one",
            "system carrying all of them, in one call.",
            "",
            "--limit 422s above 500; page with --offset against the total in the",
            "response.",
            "",
            "Undated books sort last under added_at either way, and never match",
            "--added-since. A time without an offset is UTC.",
            "",
            "--system-id includes books linked onto that system from another.",
            "Wargame (armory/) books are listed alongside role-playing ones.",
            "",
            "The account's explicit permission filters the list server-side.");
        BookCategoryHelp.AddTo(command);
        command.AddExamples(
            "grimoire-cli books list",
            "grimoire-cli books list --system-id <system-id> --category core",
            "grimoire-cli books list --limit 500 --offset 500",
            "grimoire-cli books list --sort added_at --added-since 2026-10-01T00:00:00Z");
        command.AddResponseExample<Generated.Models.BookListResponse>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
            var result = await service.ListAsync(
                parseResult.GetValue(systemIdOption),
                parseResult.GetValue(categoryOption),
                parseResult.GetValue(limitOption),
                parseResult.GetValue(offsetOption),
                parseResult.GetValue(sortOption),
                parseResult.GetValue(orderOption),
                parseResult.GetValue(addedSinceOption));
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateGetCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var command = new Command("get", "Get one book")
        {
            idOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "404 if the book is explicit and the account disallows explicit content.");
        command.AddExamples("grimoire-cli books get --id <book-id>");
        command.AddResponseExample<Generated.Models.BookDetail>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
            var result = await service.GetAsync(parseResult.GetValue(idOption)!);
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateUpdateCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var inputOption = new Option<string?>("--input") { Description = "Read the body from this file" };
        var stdinOption = new Option<bool>("--stdin") { Description = "Read the body from stdin" };
        var command = new Command("update", "Update one book's metadata")
        {
            idOption, inputOption, stdinOption
        };
        command.AddRoleRequired("gm or admin");
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Clear a field with \"\"; an explicit null does nothing.",
            "",
            "category, year, month, day and codex_id cannot be cleared at all: null",
            "is dropped and \"\" is a 422. year is 0-9999.",
            "",
            "tags replace the set. To add without removing, use batch-tag.",
            "",
            "access_level, and a category change that shows the book to more",
            "people, need admin: 403 otherwise. URLs must be http(s): 422 otherwise.",
            "",
            "category names one folder: /, \\, .., a control or invisible character,",
            "a leading dot or over 100 characters is a 422.",
            "A changed category moves the file into that category's folder unless its",
            "folders already read as it; a read-only library moves nothing.",
            "",
            "language is stored as a lowercase English name (german); a code (de) or",
            "native name (Deutsch) resolves to it. An unknown language is stored as",
            "\"\" with no error.",
            "",
            "Responds {\"status\": \"ok\"} and echoes nothing — read back with:",
            "grimoire-cli books get --id <id>",
            "",
            "genres and license draw on vocabularies: genres list, licenses list.",
            "Submit the name, not the id. Nothing validates against them — an",
            "unmatched value is stored as written.");
        command.AddExamples(
            "grimoire-cli books update --id <id> --input metadata.json",
            "echo '{\"title\":\"New Title\"}' | grimoire-cli books update --id <id> --stdin");
        command.AddHelpSection("Limits", HelpSectionPosition.Top, "tags: at most 200.");
        command.AddRequestShape<Generated.Models.Backend__routers__books___schemas__BookUpdate>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.Backend__routers__books___schemas__BookUpdate.CreateFromDiscriminatorValue,
                    "pass it with --id");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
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
        var command = new Command("batch-update", "Update many books in one transaction")
        {
            inputOption, stdinOption
        };
        command.AddRoleRequired("gm or admin");
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "At most 1000 items. Each item requires id.",
            "",
            "Skip-and-continue: a bad id or item lands in errors, the rest apply.",
            "Exit 3 is HTTP 200 with a non-empty errors list — a partial write.",
            "updated lists the ids that resolved, not the fields that changed.",
            "",
            "\"\" not null clears a field, and category/year/month/day/codex_id",
            "cannot be cleared — see books update.",
            "",
            "A changed category moves the file as in books update.",
            "",
            "Non-admin: access_level anywhere 403s the whole batch; a category change",
            "that widens visibility fails only its item. A non-http(s) URL or an",
            "invalid category or year (see books update) 422s the whole batch.");
        command.AddExamples(
            "grimoire-cli books batch-update --input items.json",
            "jq -c '{items: .}' edits.json | grimoire-cli books batch-update --stdin");
        command.AddHelpSection("Limits", HelpSectionPosition.Top, "tags: at most 200 per item.");
        command.AddRequestShape<Generated.Models.BookBulkUpdate>();
        command.AddResponseExample<Generated.Models.BulkResult>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            string body;
            try
            {
                body = JsonBodyInput.Read(parseResult.GetValue(inputOption), parseResult.GetValue(stdinOption));
                JsonBodyInput.Validate(body, Generated.Models.BookBulkUpdate.CreateFromDiscriminatorValue,
                    "put it in each item");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            var result = await new BooksService(client).BatchUpdateAsync(body);
            ConsoleOutput.WriteRawJson(result);
            return BulkExit.CodeFor(GrimoireApiClient.HasItems(result, "errors"));
        });
        return command;
    }

    private static Command CreateBatchTagCommand()
    {
        var inputOption = new Option<string?>("--input") { Description = "Read the body from this file" };
        var stdinOption = new Option<bool>("--stdin") { Description = "Read the body from stdin" };
        var command = new Command("batch-tag", "Add tags to many books")
        {
            inputOption, stdinOption
        };
        command.AddRoleRequired("gm or admin");
        JsonBodyInput.RequireExactlyOneSource(command, inputOption, stdinOption);
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "ids and tags are both required and non-empty; max 1000 ids.",
            "",
            "Additive only: merges with existing tags, never removes one. To replace",
            "a set, use batch-update with tags.",
            "",
            "Exit 3 is HTTP 200 with a non-empty errors list — some ids did not",
            "resolve while the rest were tagged.");
        command.AddExamples(
            "grimoire-cli books batch-tag --input tags.json",
            "echo '{\"ids\":[\"<id>\"],\"tags\":[\"cyberpunk\"]}' | grimoire-cli books batch-tag --stdin");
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
                    "put it in ids");
            }
            catch (BodyInputException ex)
            {
                _logger.Error(ex.Message);
                return 1;
            }
            var (client, _) = CommandHelper.BuildClient();
            var result = await new BooksService(client).BatchTagAsync(body);
            ConsoleOutput.WriteRawJson(result);
            return BulkExit.CodeFor(GrimoireApiClient.HasItems(result, "errors"));
        });
        return command;
    }

    private static Command CreateReindexCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var dpiOption = new Option<int?>("--ocr-dpi")
        {
            Description = "OCR resolution for this book (72-600); omit for the server default",
        };
        var command = new Command("reindex", "Re-run OCR on one book")
        {
            idOption, dpiOption
        };
        command.AddRoleRequired("gm or admin");
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "OCR only: 400 unless the book's can_reocr is true (a PDF that is",
            "mostly image, by text coverage).",
            "",
            "Clears the book's search index and re-queues it from page 1. The OCR",
            "runs in the background — watch it with:",
            "grimoire-cli library scan-status",
            "",
            "books get reports ocr_pages_skipped: above 0 the book is indexed but",
            "only partly searchable, those pages having timed out. Re-running resets",
            "the count and retries them.");
        command.AddExamples("grimoire-cli books reindex --id <book-id>");
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
            var response = await service.ReindexAsync(parseResult.GetValue(idOption)!, parseResult.GetValue(dpiOption));
            ConsoleOutput.WriteRawJson(response);
            return 0;
        });
        return command;
    }

    private static Command CreateRescanCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var command = new Command("rescan", "Re-read one book from disk and rebuild its index")
        {
            idOption
        };
        command.AddRoleRequired("gm or admin");
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Re-reads the file and rebuilds the index, refreshing page count and",
            "thumbnail if the file changed. 400 on a format the server cannot",
            "index, 404 if the file is gone from disk.",
            "",
            "No-ops (silently skipped) under a library scan already running, and",
            "blocks a library rescan started right after it; the response is",
            "rescan_queued either way. Watch it with:",
            "grimoire-cli library scan-status");
        command.AddExamples("grimoire-cli books rescan --id <book-id>");
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
            var response = await service.RescanAsync(parseResult.GetValue(idOption)!);
            ConsoleOutput.WriteRawJson(response);
            return 0;
        });
        return command;
    }

    private static Command CreateThumbnailCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var outputOption = new Option<string>("--output")
        {
            Description = "Output file path, or '-' for binary to stdout",
            Required = true,
        };
        var command = new Command("thumbnail", "Download the book's cover thumbnail")
        {
            idOption, outputOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "The custom cover if one is set, else the thumbnail generated from the",
            "file during a scan. 404 when has_thumbnail is false in books list.",
            "",
            "--output - writes the image to stdout; a path writes the file and",
            "prints {path, bytes}.");
        command.AddExamples(
            "grimoire-cli books thumbnail --id <id> --output cover.webp",
            "grimoire-cli books thumbnail --id <id> --output - > cover.webp");
        command.AddResponseExample<SavedFile>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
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
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var outputOption = new Option<string>("--output")
        {
            Description = "Output file path, or '-' for binary to stdout",
            Required = true,
        };
        var command = new Command("file", "Download the book file as stored")
        {
            idOption, outputOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "The original file in whatever format the library holds — use books",
            "page to render a page as an image.",
            "",
            "A file missing from disk is 404, and the book's is_missing is set",
            "to true on the way out.",
            "",
            "--output - writes the file to stdout; a path writes it and prints",
            "{path, bytes}.");
        command.AddExamples(
            "grimoire-cli books file --id <book-id> --output handbook.pdf",
            "grimoire-cli books file --id <book-id> --output - > handbook.pdf");
        command.AddResponseExample<SavedFile>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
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
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var pageOption = OptionHelpers.Range("--page", "1-based page number; max 1000000", 1, 1_000_000);
        pageOption.Required = true;
        var widthOption = new Option<int?>("--width") { Description = "Target pixel width" };
        var outputOption = new Option<string>("--output")
        {
            Description = "Output file path, or '-' for binary to stdout",
            Required = true,
        };
        var command = new Command("page", "Render or extract one page as an image")
        {
            idOption, pageOption, widthOption, outputOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "PDF, EPUB and DjVu render to WebP. A comic archive's page is served",
            "as the image it already is, and a single-page image book as stored,",
            "page 1 only. Anything else is 404 — which makes this the one page",
            "read that works on a comic, where page-text and page-words do not.",
            "",
            "--width defaults to 1200 and takes 16-3000. maps page defaults",
            "to 1600, so the two are not interchangeable.",
            "",
            "A file missing from disk is 404, and the book's is_missing is set",
            "to true on the way out.",
            "",
            "--output - writes the image to stdout; a path writes it and prints",
            "{path, bytes}.");
        command.AddExamples(
            "grimoire-cli books page --id <book-id> --page 241 --output p241.webp",
            "grimoire-cli books page --id <book-id> --page 1 --width 800 --output -");
        command.AddResponseExample<SavedFile>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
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

    private static Command CreateTocCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var command = new Command("toc", "The book's table of contents")
        {
            idOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "PDF, EPUB and DjVu all work; 404 for a format that cannot be",
            "opened, which is indistinguishable from an unknown id.",
            "",
            "Entries nest through children, and page is where the entry points.");
        command.AddExamples("grimoire-cli books toc --id <book-id>");
        command.AddResponseExample<Generated.Models.TocResponse>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
            var result = await service.TocAsync(parseResult.GetValue(idOption)!);
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreatePageTextCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var pageOption = OptionHelpers.Range("--page", "1-based page number; max 1000000", 1, 1_000_000);
        pageOption.Required = true;
        var command = new Command("page-text", "The text of one page")
        {
            idOption, pageOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Served from the search index when the page has a row, else",
            "extracted live — a scan's result depends on indexed being true",
            "in books get; a born-digital book extracts live with no index",
            "row at all.",
            "",
            "Plain-text, Markdown and RTF books are readable too, not just PDF.",
            "",
            "A page outside the book is 400 with the real count; books get",
            "reports page_count. 404 also covers a file missing from disk.");
        command.AddExamples(
            "grimoire-cli books page-text --id <book-id> --page 241",
            "grimoire-cli search --query \"grappling\" | jq '.results[0].page_number'");
        command.AddResponseExample<Generated.Models.PageTextResponse>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
            var result = await service.PageTextAsync(
                parseResult.GetValue(idOption)!,
                parseResult.GetValue(pageOption)!.Value);
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreatePageWordsCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var pageOption = OptionHelpers.Range("--page", "1-based page number; max 1000000", 1, 1_000_000);
        pageOption.Required = true;
        var command = new Command("page-words", "Word bounding boxes for one page")
        {
            idOption, pageOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Boxes are in PDF points against the width and height reported",
            "alongside them — for locating text on a rendered page, not for",
            "reading it. Use books page-text to read.",
            "",
            "Only PDF, EPUB and DjVu carry word boxes. Anything else — a text",
            "book, a comic — answers 200 with width 0 and no words, so an empty",
            "result does not mean the page is blank.");
        command.AddExamples("grimoire-cli books page-words --id <book-id> --page 241");
        command.AddResponseExample<Generated.Models.PageWordsResponse>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var service = new BooksService(client);
            var result = await service.PageWordsAsync(
                parseResult.GetValue(idOption)!,
                parseResult.GetValue(pageOption)!.Value);
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }
}
