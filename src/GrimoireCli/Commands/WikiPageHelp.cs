using System.CommandLine;

namespace GrimoireCli.Commands;

/// <summary>
/// The page-body and visibility rules campaigns wiki create and update share:
/// the link and embed grammar, GM secrets, the stubs a save creates, and who can
/// see and edit each visibility level (routers/campaigns/wiki.py,
/// wikilinks.py, _wiki_helpers.py at v1.11.0).
/// </summary>
internal static class WikiPageHelp
{
    public static void AddTo(Command command)
    {
        command.AddHelpSection("Page body", HelpSectionPosition.Top,
            "body is markdown. [[Title]] links a page; [[Title|label]] shows label;",
            "[[Title:#Heading]] jumps to a heading; [[Title:id-<page-id>]] pins the",
            "page so the link survives renames (titles from campaigns wiki titles);",
            "combine as [[Title:id-<page-id>:#Heading]]. Links match by title slug,",
            "so case and punctuation make no second page.",
            "Saving creates an empty stub for each unpinned [[Title]] whose slug",
            "matches no page, with this page's visibility; a pinned link to a missing",
            "page creates none. A link only inside ||…|| makes a gm stub, and only on",
            "the owner's save. At most 50 stubs per save; autosave makes none.",
            "Renaming a page rewrites links to its old title.",
            "[[…]] inside a fenced code block is literal: no link, no stub.",
            "A title holding |, [, ] or a line break is a 400; a body over 1,000,000",
            "characters is a 422.",
            "page_type is note, session or map (else note on create, ignored on",
            "update); map_id/map_file_id apply only to a map page. map_id must be",
            "an image map (png, jpg, jpeg, gif, webp, bmp) already",
            "linked to the campaign; map_file_id one of its image files; else 400.",
            "Setting one clears the other, \"\" clears it; pins are kept when the",
            "picture changes.",
            "session_date is YYYY-MM-DD, \"\" clears it on update.",
            "",
            "Embeds are not links: [[book:<id>]], [[book:<id>:<page>]], [[map:<id>]],",
            "[[token:<id>]], [[audio:<id>]], [[model:<id>]] take library ids;",
            "[[image:<file-id>]] and [[file:<file-id>]] take campaign file ids. Any",
            "other prefix is a page title. The web editor offers only items linked",
            "to the campaign.",
            "",
            "||text|| is a GM secret: only the campaign owner sees it. Anyone else's",
            "||…|| is stored as literal text.");
        command.AddHelpSection("Visibility", HelpSectionPosition.Top,
            "gm — the author alone (the GM's private pages, or a player's self-only",
            "note); group — every member, and every member can edit; members — the",
            "author plus shared_user_ids (read) and shared_write_user_ids (read and",
            "write); an unknown user id is a 400. Only the author changes visibility",
            "or sharing; on a page whose author is gone, the campaign owner, who",
            "becomes its author.",
            "Omitted on create, it is gm. A personal campaign stores every page as gm.");
    }
}
