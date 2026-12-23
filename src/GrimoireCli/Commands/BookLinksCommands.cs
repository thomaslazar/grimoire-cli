using System.CommandLine;
using GrimoireCli.Output;
using GrimoireCli.Services;

namespace GrimoireCli.Commands;

public static class BookLinksCommands
{
    public static Command Create()
    {
        var command = new Command("links", "Show a book on other systems' shelves too");
        command.Subcommands.Add(CreateListCommand());
        command.Subcommands.Add(CreateAddCommand());
        command.Subcommands.Add(CreateUpdateCommand());
        command.Subcommands.Add(CreateRemoveCommand());
        return command;
    }

    private static Command CreateListCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var command = new Command("list", "Systems the book is linked onto")
        {
            idOption
        };
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "Never includes the book's own system; only systems you can see.");
        command.AddExamples("grimoire-cli books links list --id <book-id>");
        command.AddResponseExampleArray<Generated.Models.BookSystemLinkRef>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var result = await new BookLinksService(client).ListAsync(parseResult.GetValue(idOption)!);
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateAddCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var systemIdOption = new Option<string>("--system-id") { Description = "System whose shelf gets the book", Required = true };
        var categoryOption = new Option<string?>("--category") { Description = "Category on that shelf; default the book's own" };
        var command = new Command("add", "Link the book onto another system's shelf")
        {
            idOption, systemIdOption, categoryOption
        };
        command.AddRoleRequired("gm or admin");
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "One file and one row, listed on both shelves; tags and access level",
            "still come from the book. Linking twice is a no-op and keeps the",
            "existing link's category.",
            "",
            "400 for the book's own system, a version of a book (link its main",
            "version) or a role-playing book onto a wargame system or the reverse.");
        command.AddExamples("grimoire-cli books links add --id <book-id> --system-id <system-id>");
        command.AddResponseExampleArray<Generated.Models.BookSystemLinkRef>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var result = await new BookLinksService(client).AddAsync(
                parseResult.GetValue(idOption)!, parseResult.GetValue(systemIdOption)!, parseResult.GetValue(categoryOption));
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateUpdateCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var systemIdOption = new Option<string>("--system-id") { Description = "Linked system", Required = true };
        var categoryOption = new Option<string>("--category") { Description = "Category on that shelf; \"\" restores the book's own", Required = true };
        var command = new Command("update", "File the book under another category on a linked shelf")
        {
            idOption, systemIdOption, categoryOption
        };
        command.AddRoleRequired("gm or admin");
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "The book's own category and file are untouched. 404 when it is not",
            "linked there. A category can't contain /, \\ or .., or start with a dot.");
        command.AddExamples("grimoire-cli books links update --id <book-id> --system-id <system-id> --category Supplements");
        command.AddResponseExampleArray<Generated.Models.BookSystemLinkRef>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var result = await new BookLinksService(client).UpdateAsync(
                parseResult.GetValue(idOption)!, parseResult.GetValue(systemIdOption)!, parseResult.GetValue(categoryOption)!);
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }

    private static Command CreateRemoveCommand()
    {
        var idOption = new Option<string>("--id") { Description = "Book ID", Required = true };
        var systemIdOption = new Option<string>("--system-id") { Description = "System to take the book off", Required = true };
        var command = new Command("remove", "Take the book off another system's shelf")
        {
            idOption, systemIdOption
        };
        command.AddRoleRequired("gm or admin");
        command.AddHelpSection("Notes", HelpSectionPosition.Top,
            "The book stays on its own system's shelf. 404 when it is not linked there.");
        command.AddExamples("grimoire-cli books links remove --id <book-id> --system-id <system-id>");
        command.AddResponseExampleArray<Generated.Models.BookSystemLinkRef>();
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var (client, _) = CommandHelper.BuildClient();
            var result = await new BookLinksService(client).RemoveAsync(
                parseResult.GetValue(idOption)!, parseResult.GetValue(systemIdOption)!);
            ConsoleOutput.WriteRawJson(result);
            return 0;
        });
        return command;
    }
}
