# Changelog

All notable changes to grimoire-cli are documented here.
Format follows [Keep a Changelog](https://keepachangelog.com/).

## v0.8.3 — 2026-12-23

Patch release targeting Grimoire 1.12.1. It wraps the new wiki history and
trash routes and the per-shelf category on book links, and raises the
supported floor to 1.12.1, so the range is now 1.12.1 only.

### Highlights

- **The floor rises to Grimoire 1.12.1.** `books links add --category` is a
  field 1.12.0 silently ignores, linking the book under its own category with
  a 200, so an older server would drop the flag without a word. Login now
  warns on anything before 1.12.1.
- **`campaigns wiki trash list|restore|delete` recovers deleted pages.** On
  1.12.1 `campaigns wiki delete` no longer destroys a page: it moves it, with
  its history and pins, to a trash kept for 30 days. `restore` brings it back
  under its own id; `trash delete` is the irreversible step.
- **`campaigns wiki history list|get|restore` walks a page's versions.**
  Every save is kept (up to 200 per page), with saves by one user within 10
  minutes merged into one. A restore is an ordinary save, so it can be undone
  in turn.
- **A linked book can stand under its own category on another shelf.**
  `books links update --category` refiles it there without touching the
  book's own category or file; `""` puts it back.
- **New 1.12.1 behaviour is documented where it bites.** `campaigns wiki
  update` takes `base_body` and answers 412 when the page changed since you
  read it. `systems list --sort book_count` now ranks a container by the books
  its nested systems hold. Adding people to a campaign or league needs the
  owner to be gm or admin right now, and setting another member's availability
  is owner-only.

### Features

- feat: add books links update and --category on add
- feat: add campaigns wiki history and trash commands

### Tests

- test: cover the 1.12.1 routes in docs and the smoke test

### Chores

- chore: bump version to 0.8.3
- chore: target grimoire 1.12.1

### Docs

- docs: surface grimoire 1.12.1 behaviour changes in help and notes

## v0.8.2 — 2026-12-04

Patch release targeting Grimoire 1.12.0. It adds three commands that the new
server makes possible and raises the supported floor to 1.12.0, so the range is
now 1.12.0 only.

### Highlights

- **The floor rises to Grimoire 1.12.0.** `systems list --description-chars` is
  a parameter 1.11.x silently ignores, answering 200 with full descriptions, so
  an older server would drop the flag without a word. Login now warns on
  anything before 1.12.0.
- **`systems delete` removes an empty system.** Systems with present books,
  child systems or campaigns are refused with a 409 that gives the reason;
  books marked missing are deleted with it, and a system whose folder is still
  in the library is registered again by the next scan.
- **`systems list --description-chars` trims the heaviest field.** `0` leaves
  descriptions out entirely, which shrinks a large library's listing to a
  fraction of its size for callers that only need names and ids.
- **`campaigns owner token get|upload|delete` gives the campaign owner a token.**
  The owner has no membership to hang one on, so 1.12.0 stores it on the
  campaign; only the owner may set it.
- **New 1.12.0 behaviour is documented where it bites.** A changed book
  `category` now moves the file into that category's folder, and the response
  samples show `moved_to` / `moved`. A token upload clears the web token
  editor's recipe. New input caps (200 tags, 500 `shared_user_ids`, 1000
  campaign resources, 2000-character dismiss note) are listed on each command
  that takes the field.

### Features

- feat: add campaigns owner token commands
- feat: add systems delete
- feat: add systems list --description-chars

### Fixes

- fix: match the owner token smoke check to the client's not-found output

### Chores

- chore: bump grimoire to 1.12.0 and regenerate the client
- chore: bump version to 0.8.2
- chore: target grimoire 1.12.0

### Docs

- docs: address final review of the 1.12.0 bump
- docs: fold 1.12.0 limits into notes
- docs: name 0.8.2 as the release targeting grimoire 1.12.0
- docs: record grimoire 1.12.0 behaviour changes
- docs: surface grimoire 1.12.0 behaviour changes in help

## v0.8.1 — 2026-11-24

Patch release that adds Grimoire 1.11.1 to the tested range. No command was
added or removed; the floor stays at 1.11.0, so the supported range is now
1.11.0 – 1.11.1.

### Highlights

- **Grimoire 1.11.1 is tested.** Login no longer warns against it, and 1.11.0
  servers stay supported: nothing here depends on the newer server.
- **Campaign availability help matches 1.11.1's checks.** `campaigns
  availability toggle-cancel` admits the campaign owner only, and `availability
  set --user-id` answers 404 for a user who is not in the campaign. The help
  said admins could cancel before.
- **Silent and new refusals are documented where they bite.** `books update`
  stores an unrecognised `language` as `""` with no error; `campaigns schedule
  set` 400s a malformed field and caps `custom_dates` at 600; a wiki page body
  over 1,000,000 characters is a 422; a book `category` with an invisible
  character is a 422.
- **Visibility now shapes paths.** A system whose container is hidden from the
  caller lists at the top level with no parent, and the `templates catalogue`
  answer for non-admins carries an empty `index_url` and a generic 502 message.

### Features

- feat: target grimoire 1.11.1

### Chores

- chore: bump version to 0.8.1
- chore: support kiri as dev docker engine

### Docs

- docs: point to the grimoire-cli-skills skill set
- docs: repin the source clone and image note to grimoire 1.11.1
- docs: surface grimoire 1.11.1 input limits in help

## v0.8.0 — 2026-11-15

A minor release that targets Grimoire 1.11.0. It wraps almost everything
1.11.0 added: wargames (armies, leagues, factions), the GM screen, wiki map
pins, global pins, book links, folder access rules and the media index. The
supported server floor rises to 1.11.0.

### Highlights

- **Wargames are supported.** The new `armies` commands build, import and
  export army lists, including BattleScribe `.ros`/`.rosz` rosters, and track
  each unit's progress. `leagues` runs a league: its members, logged games and
  standings, guests, and shared books. `systems factions` and
  `systems list --game-type` find the wargames in the library's new `armory/`
  tree. A shared Categories section in the help lists the role-playing and
  wargame category values side by side, so an agent can filter for codexes
  without guessing.
- **The GM screen is scriptable.** `campaigns gm-screen` reads, resets, lays
  out, imports, copies and applies presets to a campaign's board, and
  `campaigns gm-screen panels` edits single panels. The server types panel
  config and state only as `{}`, so the help teaches every panel kind's keys.
  Without that, a mistyped key would be dropped silently.
- **Map pages and pins.** `campaigns wiki pins` places, moves and removes pins
  on a wiki map page. `pins` manages your own shortcuts to folders and game
  systems.
- **More library control.** `books links` shows a book on another system's
  shelf as well as its own. `files folder access` restricts a folder to GMs
  or admins, and its help warns that the restriction demotes campaign and
  league shares. `maps`, `tokens`, `models` and `audio` each gain an `index`
  command for jump-to-letter and month navigation. `files campaign-map-copies`
  previews what deleting a map would do to the campaigns that use it.
- **Grimoire 1.11.0 is now the floor.** Two inputs would pass silently on
  1.10.x. The server ignores `systems list --game-type` and returns every
  system, and it saves a `"page_type":"map"` wiki page as a plain note. A
  silently dropped input is exactly what the version range exists to catch, so
  anyone on 1.10.x should stay on 0.7.6.

### Features

- feat: add armies commands and systems factions
- feat: add armies publication-links commands
- feat: add books links commands
- feat: add campaigns gm-screen board commands
- feat: add campaigns gm-screen panels commands
- feat: add campaigns wiki pins commands
- feat: add files campaign-map-copies
- feat: add files folder access commands
- feat: add index commands for maps, tokens, models and audio
- feat: add leagues and leagues members commands
- feat: add leagues books commands
- feat: add leagues games and guests commands
- feat: add pins commands
- feat: add systems list --game-type
- feat: target grimoire 1.11.0

### Fixes

- fix: correct pin visibility help and tidy pin docs
- fix: keep smoke targets stable and finish wargame wording
- fix: name every 404 cause in league hints
- fix: raise the supported grimoire floor to 1.11.0
- fix: say panel config replaces whole
- fix: scope panel placement help to create and fix cites
- fix: tighten armies and leagues help and hints
- fix: tighten help for map copies, links and folder access
- fix: use the typed armies export format

### Tests

- test: add an armory fixture to the smoke stack

### Chores

- chore: bump version to 0.8.0

### Docs

- docs: correct armies and leagues notes
- docs: cover armies and leagues
- docs: cover linked books, folder access rules and media index
- docs: cover pins and the gm screen
- docs: cover wiki map pins
- docs: list both category sets in one Categories help section
- docs: make wargame support discoverable
- docs: spec and plan for armies and leagues
- docs: spec and plan for pins and the gm screen
- docs: spec and plan for wiki map pins

## v0.7.6 — 2026-11-08

Patch release that makes large files work. Every command that sends or
receives a file now streams it and has no timeout. The supported server range
is unchanged at 1.10.1 – 1.10.2.

### Highlights

- **Large uploads finish.** `files upload` used to hold the whole file in
  memory and give up after 100 s, so a ~300 MB file never landed (#135). It now
  streams from disk with no timeout, up to the server's 8 GiB limit.
- **Every file upload behaves the same.** Cover uploads, campaign files,
  images, banners, member tokens, sheets and art, and wiki and template imports
  all go through the same streamed, no-timeout path.
- **Downloads stream too.** `books file`, `backups download`, exports and every
  other `--output` command write the body as it arrives instead of buffering it,
  and no longer cut off a slow but healthy transfer at 100 s.
- **A broken download says so.** A connection lost partway through exits 2 with
  "The response from … broke off" rather than a .NET stack trace.

### Fixes

- fix: stream file uploads and downloads with no timeout

### Chores

- chore: bump version to 0.7.6

### Docs

- docs: add 0.7.6 to the compatibility matrix

## v0.7.5 — 2026-11-06

Patch release that adds Grimoire 1.10.2 to the tested range. No command was
added or removed; the floor stays at 1.10.1, so the supported range is now
1.10.1 – 1.10.2.

### Highlights

- **Grimoire 1.10.2 is tested.** Login no longer warns against it, and 1.10.1
  servers stay supported: nothing here depends on the newer server.
- **`--page` is bounded to 1 – 1000000** on `books page | page-text |
  page-words` and `maps page`, matching the bound 1.10.2 puts on every page
  route. An out-of-range page is refused before the request rather than as a
  server 422.
- **Campaign resources follow book access.** `campaigns resources add` answers
  404 for a book the caller cannot read; `bulk` and `campaigns create` skip it,
  and `create` now forces a restricted book to `gm` like `bulk` does. The help
  said otherwise before.
- **Help matches 1.10.2's refusals:** `addons update` approving a script-less
  add-on is a 400 and saves nothing; `books cover upload` refuses images over
  40 megapixels; `books update` and `batch-update` 422 a category that is not
  one folder name.

### Features

- feat: target grimoire 1.10.2

### Chores

- chore: bump version to 0.7.5

## v0.7.4 — 2026-11-03

Patch release that moves to Grimoire 1.10.1 and wraps its new book cover
routes. The supported range is now 1.10.1 only: the new commands do not
exist on older servers.

### Highlights

- **Grimoire 1.10.1 is required.** Login warns on anything older. Whoever
  stays on 1.9.0 – 1.10.0 stays on 0.7.3.
- **`books cover upload | from-source | delete`.** Books gain a custom cover,
  alongside `systems cover` and `audio cover`. It is shown in place of the
  generated thumbnail and survives a rescan.
- **`books thumbnail` serves the custom cover first**, and falls back to the
  scan-generated thumbnail. `has_thumbnail` is true for either, so it is still
  the test for whether the download will 404.
- **Book and system reads carry `access_level`**, and books also
  `effective_access_level`, `has_custom_cover` and `cover_version`. Backups now
  include book covers.

### Features

- feat: target grimoire 1.10.1 and add books cover

### Tests

- test: wait for the scoped rescan's own counters in the smoke test

### Chores

- chore: bump version to 0.7.4

### Docs

- docs: target 0.7.4 in the compatibility matrix

## v0.7.3 — 2026-10-30

Patch release that adds Grimoire 1.10.0 to the supported range, now 1.9.0 –
1.10.0. No command or request changed; the help catches up with what the
server now does.

### Highlights

- **Grimoire 1.10.0 is tested and supported.** 1.9.x stays supported. Login
  no longer warns on a 1.10.0 server.
- **Media `--limit` is capped at 100000.** 1.10.0 rejects anything larger
  with a 422, so `maps`, `models`, `tokens` and `audio list` now refuse it
  before the request rather than after.
- **Help that had gone stale is corrected.** `library scan-status` lists the
  new `reconciling` and `pruning` phases; `books reindex` explains the
  `can_reocr` gate that replaced "image-only PDF"; the add-on commands say
  script approval now carries over while the script is unchanged; and
  `maps page` no longer claims image maps stream as stored — they are
  re-encoded as WebP and shrunk to `--width`.

### Features

- feat: target grimoire 1.10.0

### Chores

- chore: bump version to 0.7.3

## v0.7.2 — 2026-10-26

Patch release that adds Grimoire 1.9.2 to the supported range, now 1.9.0 –
1.9.2, with one additive flag for the cleanup guard 1.9.2 introduced.

### Highlights

- **Grimoire 1.9.2 is tested and supported.** 1.9.0 and 1.9.1 stay
  supported. Login no longer warns on a 1.9.2 server.
- **`library cleanup-missing --force`.** 1.9.2 refuses a cleanup with a 409
  when the library root is missing or empty while the database still holds
  rows, because an unmounted share would otherwise read as the whole
  catalogue deleted. `--force` passes that guard when the empty library is
  real. A missing subfolder is still not caught, and the help says so.
- **Books can read metadata from their own file.** `books metadata-sources`
  now always lists `file-metadata`, which offers what the PDF, EPUB or
  ComicInfo.xml carries, offline and with no add-on. The help explains it.

### Features

- feat: target grimoire 1.9.2

### Chores

- chore: bump version to 0.7.2

## v0.7.1 — 2026-10-23

Patch release that adds Grimoire 1.9.1 to the supported range, now 1.9.0 –
1.9.1. No command, flag or output shape changed; the help catches up with
the rules 1.9.1 tightened.

### Highlights

- **Grimoire 1.9.1 is tested and supported.** 1.9.0 stays supported, since
  nothing the CLI sends was added or removed. Login no longer warns on a
  1.9.1 server.
- **Help states the stricter 1.9.1 rules**, so an agent learns them before
  it hits the error:
  - `access_level`, and a book category change that widens visibility,
    need admin.
  - Link fields take http(s) only.
  - Page `--width` is 16-3000, and `grid_px` is 0 or 4-2000.
  - An explicit book hidden from the account is a 404 on `books get`.
- **API-key logins are refused on more commands.** 1.9.1 closes
  `addons settings` and `campaigns guests` list, create, regenerate and
  share to API keys. Their help now says they need a password login.
- **`files delete --delete-files` on a system folder now removes the
  system too**, even one that was renamed or given a description. Only a
  campaign that uses it keeps it. The help says so.

### Features

- feat: target grimoire 1.9.1

### Chores

- chore: bump version to 0.7.1

### Docs

- docs: document 1.9.1 rules in help and re-cite api-notes
- docs: record 1.9.1 support as 0.7.1 in the compatibility matrix
- docs: record 1.9.1 support as 0.8.0 in the compatibility matrix

## v0.7.0 — 2026-10-16

Minor release that covers the campaign play side: the wiki, note templates,
housekeeping, scheduling, membership and guests, and each member's art, token
and sheet. It also moves the supported server to Grimoire 1.9.0, which is now
the only version it supports.

### Highlights

- **A campaign wiki an agent can keep.**
  - `campaigns wiki` lists, reads, searches, writes, reorders and hides
    pages. `titles` hands back the pinned `[[Title:id-…]]` form, so links
    survive renames.
  - `wiki export` / `wiki import` move a whole wiki as a markdown zip or a
    JSON bundle, and import an Obsidian vault or a LegendKeeper export.
  - The help documents the link, embed and GM-secret syntax, and the stub
    pages that unresolved links create, so pages come out right the first
    time.
- **Note templates, including the community catalogue.**
  `campaigns wiki templates` writes, imports and exports templates, and `use`
  stamps a new page from one. `catalogue` and `install` pull from the
  community catalogue. The help states what a template's page defaults do on
  update and use, which the web editor otherwise hides.
- **Running the table.**
  - `campaigns members` and `campaigns guests` cover invitations, accepting,
    removing, and guest invite codes. A code is the guest's login, so it is
    printed as the server returns it, with that warning in the help.
  - `campaigns schedule`, `availability` and `calendar` cover recurring or
    custom session dates, who can make them, cancelling a date, and the `.ics`
    feed links. `toggle-cancel` is named for what the server does: a second
    call undoes the first.
  - `members art`, `token` and `sheet` manage each member's files, and copy a
    blank sheet in from the library.
- **Campaign housekeeping.**
  - `archive`, `unarchive`, `convert-to-group` and `delete` handle a campaign
    whose game ended, or a solo prep that became a real game.
  - `campaigns banner` sets the header image, also from a map or book already
    in the library.
  - `files get` downloads what `files upload` put in.
  - Deleting a campaign that another names as its parent fails with a 500.
    That server bug is called out in the help.
- **Grimoire 1.9.0.** The CLI is regenerated against 1.9.0, and media `--sort`
  gains `track` (album order for audio).
  - `books` and `systems update` now accept `codex_id`, and `duplicates link`
    accepts `parent_kind` / `parent_label`. 1.8.0 would silently drop those,
    so the supported floor rises to 1.9.0, and anyone still on 1.8.0 stays on
    v0.6.0.
  - The help and API notes are re-verified against the 1.9.0 source.
  - 1.9.0's new areas are tracked for later releases: share links, Codex DB,
    export and cut-outs, and character importers.

### Features

- feat: add campaigns archive, unarchive, convert-to-group and delete
- feat: add campaigns banner commands and files upload-image
- feat: add campaigns calendar commands
- feat: add campaigns files get and note unwrapped campaign routes
- feat: add campaigns guests commands
- feat: add campaigns members and invites commands
- feat: add campaigns members art and token commands
- feat: add campaigns members sheet commands
- feat: add campaigns schedule and availability commands
- feat: add campaigns wiki create, update, delete, reorder, hide and unhide
- feat: add campaigns wiki export and import
- feat: add campaigns wiki list, get, search and titles
- feat: add campaigns wiki templates
- feat: add campaigns wiki templates catalogue and install
- feat: target grimoire 1.9.0

### Fixes

- fix: complete the template import name chain in help
- fix: correct housekeeping help against the server
- fix: document wiki page defaults and link matching in help
- fix: mirror grimoire 1.9.0 option values and update help
- fix: rewrap wiki import help
- fix: show the is-cancelled value set and split availability tests
- fix: state archived refusals and owner-side member updates in help
- fix: state what toggle-cancel writes and tighten schedule help
- fix: state when the template catalogue answers 502
- fix: tighten member asset help
- fix: tighten wiki import and export help

### Tests

- test: cover campaign housekeeping in the smoke test
- test: cover campaign member assets in the smoke test
- test: cover campaign membership and guests in the smoke test
- test: cover campaign scheduling in the smoke test
- test: cover campaigns wiki export and import in the smoke test
- test: cover campaigns wiki templates in the smoke test
- test: cover the note-template catalogue in the smoke test
- test: keep campaign files tests in their own file

### Chores

- chore: bump version to 0.7.0

### Docs

- docs: design campaign wiki page commands
- docs: document campaigns wiki and cover it in the smoke test
- docs: fix moved citations and tighten the track sort note
- docs: note search wildcards for the campaign owner
- docs: record that session notes are rolled into wiki pages on startup
- docs: regenerate api coverage with the 1.9.0 tested range
- docs: spec and plan campaign file download
- docs: spec and plan campaign housekeeping
- docs: spec and plan campaign member assets
- docs: spec and plan campaign membership and guests
- docs: spec and plan campaign scheduling
- docs: spec and plan campaign wiki import and export
- docs: spec and plan campaign wiki note templates
- docs: spec and plan the grimoire 1.9.0 bump
- docs: spec and plan the note-template catalogue

## v0.6.0 — 2026-10-13

Minor release with one breaking change. It adds the folder and shelf views
Grimoire 1.8.0 introduced for browsing large libraries, and gathers a system's
books under one `systems books` group, which moves `systems book-folders`.

### Breaking changes

- `systems book-folders list|set|delete` is now
  `systems books folders list|set|delete`; flags and behaviour are unchanged.
  Scripts and agent prompts that call the old name must switch to the new one.

### Highlights

- **Folder counts for maps, tokens, audio and models.** `<collection>
  folder-counts` returns every folder holding items that match the list
  filters, with how many. One call such as `tokens folder-counts --tags
  '["__grim:none__"]'` finds where untagged items cluster, so a whole folder
  can be tagged at once rather than paging the full list and grouping it by
  hand. Each count covers a folder's own items, not its subfolders.
- **A system's books, a page at a time.** `systems books list` pages the full
  book record with the shelf's own filters (genre, product-code prefix,
  category and subfolder, explicit, book search fields), so a metadata sweep
  over a very large system no longer needs `systems get` to return every book
  at once. `systems books folder-counts` counts the books per directory, and
  `systems books facets` names the categories, genres, product-code prefixes
  and tags a system actually uses, ahead of a vocabulary clean-up.
- **One home for a system's books.** The shelf commands and the moved
  `folders` sit together under `systems books`, mirroring the media collections
  (`maps list | folder-counts | folders`), which is why `book-folders` moved.
- **Breaking changes are now called out by the release itself.** The release
  process finds `type!:` commits and `BREAKING CHANGE:` footers, holds the
  version to at least a minor, and lists each one here.
- **A flaky test fixed at the root.** Six tests stamped the server-version
  check with the current time; a wall clock stepping back by a fraction of a
  millisecond made the client probe the server mid-test, failing about one full
  run in forty. They now stamp an hour back.

### Features

- feat: add folder-counts to tokens, audio and models
- feat: add maps folder-counts
- feat: add systems books list, folder-counts and facets

### Fixes

- fix: note explicit filtering on tokens and models folder-counts
- fix: teach tag sentinels and tighten systems books help and tests

### Refactors

- refactor!: move systems book-folders under systems books

### Tests

- test: stamp the version check an hour back so a clock step cannot probe

### Chores

- chore: bump version to 0.6.0

### Docs

- docs: design media folder counts
- docs: design system shelf commands
- docs: document folder-counts and cover it in the smoke test
- docs: document the system shelf and cover it in the smoke test
- docs: drop the support branch for grimoire 1.5.6
- docs: record 0.6.0 in the compatibility matrix
- docs: record the shelf naming and guard the release tag lookup
- docs: surface breaking changes in the release process

## v0.5.0 — 2026-10-09

A feature release that targets Grimoire 1.8.0 and exposes the server-side
filtering, sorting and paging it introduced. The supported floor rises to
1.8.0; stay on 0.4.0 for Grimoire 1.7.x.

### Highlights

- **Grimoire 1.8.0, and only 1.8.0.** Every new flag below is a query
  parameter 1.7.x does not know, and FastAPI ignores unknown parameters with
  a 200, so on an older server `maps list --query forest` would quietly
  return every map. Raising the floor makes the version warning say so
  instead.
- **Filtered media lists.** `maps`, `tokens`, `audio` and `models list` take
  `--query`, `--tags`, `--favorites`, `--added-since`, `--folder`, a wider
  `--sort` and `--order`. An agent can now ask the server for "battlemaps
  tagged forest, newest first" in one call rather than paging the whole
  collection and filtering client-side. Help teaches the search syntax and
  the JSON tag-filter groups.
- **`tags items` is paged, and folder contents moved.** 1.8.0 returns 100
  directly-tagged items unless told otherwise, and a tagged folder now
  reports a count and a key rather than its items. `--limit`/`--offset` and
  the new `tags folder-items` keep everything reachable that 0.4.0 returned
  in one response.
- **Replace a book's file in place.** `files upload --on-conflict replace`
  overwrites an indexed book's file and keeps its id, so tags, bookmarks,
  favorites and campaign links survive a corrected scan. `books list` gains
  `--sort added_at`, `--order` and `--added-since` for "what's new" polling,
  and `systems get --include-books false` fetches a system without its shelf.
- **Verified installs.** Each release now publishes `SHA256SUMS`, and
  `install.sh` / `install.ps1` check the download against it before
  replacing the installed binary, so a corrupt or truncated download never
  overwrites a working install.

### Contributors

Thanks to everyone who sent a pull request this release:

- @BubbleMoth — Security/verify install checksums (#85)

### Features

- feat: target grimoire 1.8.0 and expose its new list parameters

### Fixes

- fix: verify release binary checksums during install

### Chores

- chore: bump version to 0.5.0
- ci: publish SHA256SUMS with each release

### Docs

- docs: bring api notes current with grimoire 1.8.0
- docs: clarify what the installer checksum check protects against
- docs: credit outside contributors in release notes (#88)
- docs: record 0.5.0 in the compatibility matrix

## v0.4.0 — 2026-10-02

A feature release. The CLI reaches campaigns for the first time, can log in
with a Grimoire API key instead of a session, and supports Grimoire 1.7.3
alongside 1.7.2.

### Highlights

- **API key login.** `login --api-key-stdin` stores a Grimoire 1.7.3 API key
  in place of a session. For an unattended agent that means no 30-minute
  token to renew and no 30-day refresh cookie to lose, and the key's own
  permissions narrow what the agent can touch. When a key is refused, the
  error carries the server's reason and links the new **Key** column in
  `docs/grimoire-api-coverage.md`, which lists the permission each endpoint
  needs. Keys need Grimoire 1.7.3; against 1.7.2 the login is rejected with
  a 401 rather than quietly doing nothing.
- **Campaign linking.** `campaigns`, with `resources`, `categories` and
  `files upload`, covers 17 endpoints. An agent can create a campaign, link
  books and other library items into it, file them under categories, set
  their order and visibility, and upload campaign files. Writes are gated on
  owning the campaign rather than on a role, so help lists the three reasons
  a write is refused instead of a role tag. `resources bulk` exits 3 when the
  server skipped something, since it drops duplicates silently. The play
  side (wiki, sessions, members, calendar) is deferred.
- **Per-install config.** A `grimoire-cli.json` beside the binary takes
  precedence over `~/.grimoire-cli/config.json`, so one machine can run
  separate installs as separate accounts, such as an agent harness logged in
  as the GM. `config get` reports which file and which tier is in use.
- **Metadata sidecars.** `sidecars settings get|set` and `sidecars export`
  configure and backfill `.opf`, `.nfo`, `.grimoire.json` or `.yaml` files
  beside each book, so curated metadata survives the instance. Export only
  writes sidecars that are missing; edits keep existing ones current on
  their own.
- **Grimoire 1.7.3.** It is now the highest tested version, and the floor
  stays at 1.7.2. Nothing the CLI sends changed between the two.

### Features

- feat: add campaigns categories commands
- feat: add campaigns files upload
- feat: add campaigns list, get, create and update
- feat: add campaigns resources commands
- feat: add sidecars export
- feat: add sidecars settings get
- feat: add sidecars settings set
- feat: log in with an api key from stdin
- feat: report the resolved config file in config get
- feat: resolve the config file per install
- feat: send an api key instead of a session when one is configured

### Fixes

- fix: correct campaign help caveats found in final review
- fix: exit 0 when sidecars export only skips foreign sidecars
- fix: give categories delete the campaign-only not-found hint
- fix: keep a corrupt config's path claimed so an install cannot switch accounts
- fix: keep the api key when resolving config
- fix: link the api key docs by full url in login help
- fix: reject key logins the server refuses for reasons other than library

### Tests

- test: cover the sidecars settings and export flow
- test: describe each smoke-test step
- test: serialise the config location tests with the nlog collection
- test: smoke-test api key login and permission errors

### Chores

- chore: bump version to 0.4.0
- chore: support grimoire 1.7.3

### Docs

- docs: document api key login and per-endpoint key permissions
- docs: drop config-location claims the resolution rule replaced
- docs: drop shipped items from the roadmap and queue sidecar export
- docs: drop sidecar export from the roadmap now it ships
- docs: record 0.4.0 in the compatibility matrix
- docs: record campaign linking coverage, behaviour and smoke checks
- docs: tag the sidecars settings get row as admin

## v0.3.1 — 2026-09-28

A compatibility release. Grimoire 1.7.2 is now the supported server, and the one
query parameter it added reaches the CLI as a flag — which is what moves the
floor, since older servers accept the flag and quietly ignore it.

### Highlights

- **`maps list --sort` and `tokens list --sort`.** Grimoire 1.7.2 added
  `sort=path|name` to both endpoints, and the CLI carries it. `path`, the
  default, orders by `relative_path`, so a page is a contiguous run of folders;
  `name` orders by filename across the whole tree. Omit the flag and nothing
  changes — no parameter is sent, and the server's own default applies.
- **The supported server is now 1.7.2 exactly, up from 1.7.0 – 1.7.1.** The new
  parameter is unknown to 1.7.0 and 1.7.1, and FastAPI ignores an unrecognised
  query parameter rather than refusing the request — so `--sort name` there
  answers 200 with path-ordered rows. A silent no-op is the one failure the
  version warning exists to catch, so the floor moved with the flag. Everything
  else in the release reaches 1.7.0 unchanged; if you are on 1.7.0 or 1.7.1 and
  do not need `--sort`, staying on 0.3.0 costs you nothing.
- **`product_code` on books.** 1.7.2 adds the publisher's catalogue number
  (`PZO9001`, `TSR 9247`) — the identifier most RPG PDFs carry instead of an
  ISBN. It reads back on `books get`, `books list`, the book rows of
  `systems get` and `search`, and `books update` / `books batch-update` accept
  it, because the request body is validated against the generated model rather
  than a hand-written field list.
- **`search` gained `code:`.** Aliased `sku` and `product_code`, and a bare
  query now matches the product code alongside title and filename. Matching
  ignores spaces and hyphens on both sides, so `code:TSR9247` finds `TSR 9247`.
- **A quoted phrase is now one search token.** `"lucky feat"` and
  `text:"lucky feat"` are phrase searches rather than an implicit AND. Same
  query, different hits, across this upgrade — server-side, nothing to opt into.

### Features

- feat: carry --sort on maps list and tokens list

### Tests

- test: assert --sort name orders maps and tokens by filename

### Chores

- chore: bump version to 0.3.1
- chore: raise the supported grimoire floor to 1.7.2
- chore: support grimoire 1.7.2

### Docs

- docs: drop the stale supported-range claim from the 1.7.2 section
- docs: drop the stale verify-index unimplemented claim
- docs: drop version annotations and stale fixture comments below the floor
- docs: record the 0.3.1 and 1.7.2 pairing in the matrix
- docs: repin the reference clone and image tag to 1.7.2 in CLAUDE.md

## v0.3.0 — 2026-09-21

The release that completes library management. Every collection Grimoire holds
— systems, books, maps, tokens, models, audio — now has the same per-item read,
write and binary surface, and the vocabularies and tags that describe them can
finally be curated rather than only read. Also moves the supported server to
the Grimoire 1.7 line.

### Highlights

- **Every collection is complete.** Maps, models, tokens and audio gained the
  full per-item layer — list, get, update, batch-update, batch-tag, folder tags
  and thumbnails — so an agent no longer has to know which collection it is
  working in to know what it can do. Books closed its last gaps too, at 16/16.

- **Tags and vocabularies became curatable.** `batch-tag` could already create
  a mess at scale and nothing could clean it up. `tags merge` is the verb that
  earns the release: a metadata sweep reliably leaves `Dungeons and Dragons`,
  `dungeons-and-dragons` and `D&D` side by side, and merging them is the only
  way back. The five lookup vocabularies gained `create` and `delete` alongside
  their reads.

- **Books can be read, not just catalogued.** `search` already returned page
  hits with page numbers and there was no way to read the page. `books toc`,
  `books page-text` and `books page-words` close that loop, and `books page`
  renders the page — including a comic's, where the text reads cannot go.

- **`downloads archive` exports a curated slice in one call.** Eleven scopes —
  a system, a folder, or anything carrying a tag — as zip, tar, tar.gz or
  tar.bz2. It is the one endpoint that turns "everything tagged session-prep"
  into a single file.

- **Verified behaviour is written down where it is used.** This release found
  and documented a number of places where the server does not do what its docs
  or its own naming suggest: a forced vocabulary delete strips nothing despite
  the field being called `removed_usage`, `tags rename` silently merges on a key
  collision, `page-words` answers 200 with an empty overlay for anything outside
  the PDF/EPUB/DjVu family, and `downloads archive` buffers the whole archive
  before sending rather than streaming it. Each caveat now sits in the help
  text of the command it affects.

- **Requires Grimoire 1.7.0 or 1.7.1.** The pin moved twice during this cycle
  and the client was regenerated from the running stack each time, so the
  generated surface is the record of what changed upstream.

### Features

- feat: add audio cover commands and addons verify-index
- feat: add AudioService covering the nine audio endpoints
- feat: add books file, books page and downloads archive
- feat: add books toc, page-text and page-words
- feat: add create and delete on all five vocabularies
- feat: add library stats, cover from-source and the file getters
- feat: add maps folders list, set and batch-set
- feat: add maps list and maps get
- feat: add MapsService covering the eight map endpoints
- feat: add maps thumbnail
- feat: add maps update, batch-update and batch-tag
- feat: add models folders list, set and batch-set
- feat: add models list, get and thumbnail
- feat: add ModelsService covering the nine model endpoints
- feat: add models update, batch-update and batch-tag
- feat: add tags create, rename, delete and merge
- feat: add the audio cover and verify-index sends
- feat: add the audio per-item command group
- feat: add the book file, page and archive sends
- feat: add the book toc and page reading sends
- feat: add the four tag write sends
- feat: add the stats, cover-source and binary getter sends
- feat: add the tokens per-item command group
- feat: add the vocabulary create and delete sends
- feat: add TokensService covering the nine token endpoints

### Fixes

- fix: correct claims the four collection layers copied between them
- fix: correct the is_supported one-way claim across help and docs
- fix: correct the maps help claims the server contradicts
- fix: correct the page-words claim about text books
- fix: drop the false built-in warning from parent-systems delete
- fix: force a real is_supported transition every smoke run
- fix: let the server explain a cover from-source 404
- fix: resolve route roles through a path converter
- fix: tighten maps --folder assertion and correct its help text

### Tests

- test: assert a real audio artwork download, not just a 404
- test: cover client-side field refusal and the maps service itself
- test: cover the audio cover commands in the smoke test
- test: cover the binary endpoints in the smoke test
- test: cover the book reading commands in the smoke test
- test: cover the stats and binary getters in the smoke test
- test: cover the tag writes in the smoke test
- test: cover the vocabulary writes in the smoke test
- test: seed map fixtures and cover the maps commands live
- test: seed model fixtures and cover the models commands live
- test: seed token and audio fixtures and cover both groups live
- test: serialize the pipeline-sending tests with the NLog collection
- test: verify the cover fixture is clean before writing to it

### Chores

- chore: bump the pinned Grimoire to 1.7.0
- chore: bump the pinned Grimoire to 1.7.1
- chore: bump version to 0.3.0

### Docs

- docs: add the maps per-item layer spec and plan
- docs: add the models per-item layer spec and plan
- docs: add the tokens and audio per-item layer spec and plan
- docs: correct the archive streaming claim and stale citations
- docs: correct the mark-missing call-site citations
- docs: correct the vocabulary service doc comments
- docs: drop the temporary commented-out wiring from the maps plan
- docs: fix has_cover line citation in api-notes
- docs: qualify the merge caveat and drop the shipped roadmap item
- docs: re-aim roadmap prose past the maps per-item layer
- docs: record the audio cover and verify-index commands
- docs: record the binary endpoint commands
- docs: record the book reading commands
- docs: record the maps command group and its verified behaviour
- docs: record the models command group and its verified behaviour
- docs: record the stats and binary getter commands
- docs: record the tag write commands
- docs: record the tokens and audio command groups
- docs: record the vocabulary write commands
- docs: remove an attribution line from a plan's pr template
- docs: scope the page-words asymmetry to comics and fix 404 counts
- docs: scope the plan's page-words investigation to the comic family
- docs: state the audio cover size ceiling and fix a stale count

## v0.2.1 — 2026-09-16

A tidying release: one new command, and a round of corrections to things that
were wrong, misleading, or carrying weight they had not earned. **It removes a
flag, so read the first highlight before upgrading.**

### Highlights

- **Breaking: `--server` is gone from every command except `login`.** It could
  never do what its name promised. The config file holds one server *and* one
  token, so pointing the flag at a second instance sent the first instance's
  token and got a 401 — all it could actually do was re-address the instance
  `login` had already named. Use `GRIMOIRE_SERVER` for a one-off, or
  `grimoire-cli config set server <url>` to change the stored value. A caller
  that passes the removed flag now gets a parse error rather than a silent
  ignore.
- **`login` reads `GRIMOIRE_SERVER` too**, falling back to it before prompting.
  That makes the variable work for the command that *establishes* the server,
  not just the ones that consume it, and it gives an unattended login a way in
  that does not involve a flag:
  `GRIMOIRE_SERVER=<url> grimoire-cli login --username <u> --password-stdin`.
- **New: `grimoire-cli logs`** reads the server's application log, the missing
  half of four commands that start background work and report only that it
  started. It exposes the server's own polling cursor — read `max_seq`, pass it
  back as `--after-seq` — and its help documents the traps that costs a caller
  otherwise: a page is taken from the newest end but returned oldest-first, and
  a poll returns the newest `--limit` of what is new, so a backlog larger than
  `--limit` silently drops its oldest entries.
- **A server that is down now says so.** Any authenticated command against an
  unreachable server used to print a 13-frame .NET stack trace and exit 1. It
  now reports `Cannot reach the Grimoire server at <url>` and exits 2, which is
  the code every other API failure already used. `--debug` still yields the
  trace.
- **`books list` and `search` say what they actually return.** The list rows are
  a deliberately smaller shape than `books get` — no `tags`, `language`, `isbn`,
  `authors` — and `systems get` is the one-call way to read all of them for a
  whole shelf. `search`'s `results` holds page-text hits alone; a title or
  metadata match lands in `book_matches`, so a successful query can come back
  with `results` empty. Both cost a real caller a wrong answer before they were
  written down.
- **One generator workaround deleted.** Kiota 1.35.0 renders a required array
  query parameter correctly on its own, so the spec pass that forced it is gone.
  The remaining normalisation covers microsoft/kiota#2338, which is still open.

### Changes

### Features

- feat: add the logs command
- feat: let login take its server from GRIMOIRE_SERVER

### Fixes

- fix: address final review findings on server-flag removal
- fix: correct logs backlog-drop docs, smoke gap, and stale spec
- fix: report an unreachable server readably instead of crashing

### Refactors

- refactor: drop --server from every command but login
- refactor: drop the flag tier from server resolution

### Tests

- test: cover server resolution through the environment tier
- test: cover the logs cursor contract in the smoke test
- test: drive the unreachable-server check through the env tier
- test: fix vacuous and unguarded logs level assertion in smoke test

### Chores

- chore: bump Kiota to 1.35.0 and drop the array-query workaround
- chore: bump version to 0.2.1

### Docs

- docs: design the logs command
- docs: design the removal of --server from non-login commands
- docs: document the logs buffer, paging and cursor in help
- docs: fix stale precedence-order section in configuration.md
- docs: move logs into Next, ahead of the collection work
- docs: move the roadmap's detail into issues and reorder
- docs: name what books list omits and what search's results covers
- docs: plan the logs command implementation
- docs: plan the removal of --server from non-login commands
- docs: record that only login takes --server
- docs: record the logs command and its verified behaviour
- docs: refresh the readme for the 0.2.0 surface
- docs: remove redundant flag restatement from logs help

## v0.2.0 — 2026-09-11

The release that makes grimoire-cli cover the library rather than just its
catalogue: five new command groups, a generated API client, and a rebuilt
output contract. It targets Grimoire 1.6.2 alone, and carries three breaking
changes to the CLI's own surface — `0.x`, so they arrive in a minor bump.

### Highlights

- **The library is reachable now, not just the systems and books in it.**
  `search`, `tags`, `duplicates`, `files` and `backups` join the vocabulary
  reads, taking the CLI from 20-odd commands to 75 covered endpoints. The
  point is what an agent can now *finish* without leaving the tool: find a
  duplicate, compare the copies, file one under the other as a variant, and
  delete the loser's file — or upload a book, watch it index, and fix where it
  landed.
- **Breaking: `--token` and `GRIMOIRE_TOKEN` are gone.** The access token now
  comes from the config file alone. Grimoire 1.6.0 cut the token's life from 30
  days to 30 minutes, which turns a pasted token from a convenience into a
  thing that expires mid-script; the CLI renews its own session from a stored
  refresh token instead, transparently and before the request rather than after
  a 401.
- **Breaking: stdout is the server's bytes, unmodified.** The hand-written
  response DTOs are deleted. They had to be taught every field the server
  might return, so a field Grimoire added was a field the CLI silently
  dropped — the exact failure a thin pass-through exists to avoid. Output is
  now whatever the API sent, and `--pretty` is the only thing that reshapes it.
- **The API client is generated from Grimoire's OpenAPI spec, not
  transcribed.** Kiota reads the spec straight from the pinned container, so
  the request surface cannot drift from the server it was built against, and a
  version bump produces a reviewable diff instead of a reading exercise. The
  generated models are also what validates a request body, so there is no
  hand-maintained mirror of the API's fields left to go stale.
- **Grimoire 1.6.2 only, up from 1.5.6.** The 1.6.x line made the library
  writable — which is why the `files` commands exist at all — and 1.6.2 added
  `model` as a fifth collection, which the resource-type flags now offer.
  Whoever stays on 1.5.6 stays on `0.1.x`, maintained on
  `support/grimoire-1.5.6`.
- **Every command's `--help` is written for the agent reading it.** Closed
  value sets, destructive side effects, and the server quirks a thin
  pass-through leaks are documented at the call site — folder-derived fields
  that ignore a PATCH, children hidden before filters apply, which statuses map
  to exit 3. `--help-full` adds the request and response shapes, generated from
  the spec.

### Changes

### Features

- feat: accept the model collection wherever a resource type is named
- feat: add --pretty and a raw-JSON guard and field reader
- feat: add a range-constrained int option helper
- feat: add backups list, create, delete and download
- feat: add backups settings get and set
- feat: add binary output and books thumbnail
- feat: add files browse and upload
- feat: add files move, rename and delete
- feat: add search and search fields commands
- feat: add systems book-folders list and set
- feat: add systems book-folders list, set and delete
- feat: add systems cover get, upload and delete
- feat: add tags list and tags items commands
- feat: add the backups service
- feat: add the duplicate detection and dismissal commands
- feat: add the duplicate resolution commands
- feat: add the duplicates service
- feat: add the files folder subgroup
- feat: add the files service
- feat: add the vocabulary read service
- feat: add vocabulary list commands
- feat: capture the refresh cookie at login
- feat: cut systems book-folders commands before merge
- feat: generate the api client from the edge spec
- feat: refresh the access token proactively and on expiry
- feat: store the refresh token beside the access token

### Fixes

- fix: accept --debug and --log-json after the subcommand
- fix: address discovery branch review findings
- fix: correct duplicates help text and close two guard holes
- fix: correct lookup command help text and test claims
- fix: generate repeated-key query params for array parameters
- fix: guard filesystem access and correct binary-io docs
- fix: harden files smoke block cleanup and error reporting
- fix: keep --pretty output UTF-8 safe end to end
- fix: keep untyped-node coverage honest and restore SavedFile drift check
- fix: let folder markers clear a container kind, tighten help/tests
- fix: point batch-tag response shape at BulkTagResult
- fix: read route roles from the container serving the spec
- fix: report rather than crash on a non-numeric range value
- fix: report the refresh token in config get, masked
- fix: scope DebugHttpHandlerTests memory target to its own logger
- fix: treat a version with no number as unknown, not ancient

### Refactors

- refactor: delete the hand-written response dtos
- refactor: drop --token and GRIMOIRE_TOKEN
- refactor: drop the redundant files folder delete command
- refactor: give each vocabulary its own command file
- refactor: give each vocabulary its own service
- refactor: make each vocabulary command file self-contained
- refactor: move consumer caveats off the vocabulary commands
- refactor: pass library, addons, metadata and me responses through
- refactor: pass systems, cover and books responses through
- refactor: source help samples from the generated models
- refactor: trim the vocabulary help to its real caveats

### Tests

- test: aim self-test at the raw json path
- test: avoid xUnit2031 warning in settings subgroup test
- test: correct the excluded-command count in the smoke comment
- test: cover a retired refresh token end to end
- test: cover all seven settings flags and range ceilings
- test: cover dismiss/undismiss/merge-metadata in smoke test
- test: cover system covers, book folders and binary output
- test: cover the book-folders round trip end to end
- test: cover the discovery commands in the smoke test
- test: cover the duplicates commands in the smoke test
- test: fix leaked temp files and thin test coverage from prior tasks
- test: give the fixture a book below a category directory
- test: pin the delete-folder wrapper and the upload path
- test: serialize console-mutating tests to fix parallel flake
- test: smoke-test the backup commands
- test: smoke-test the file management commands
- test: smoke-test the vocabulary read commands

### Chores

- chore: bump the pinned Grimoire to 1.6.2
- chore: bump version to 0.2.0
- chore: drop obsolete generated types from json examples
- chore: ignore python bytecode from the tools scripts
- chore: pin to Grimoire 1.6.1 and regenerate the client
- chore: pin to the released Grimoire 1.6.0
- chore: remount the dev library read-write
- ci: drop the edge compose override
- ci: pin the dev stack to an edge digest and retire the epic
- ci: pin the dev stack to the nightly digest
- ci: ride the nightly tag unpinned until 1.6.0
- ci: run the edge image as a second local stack

### Docs

- docs: add agent use cases to the readme
- docs: add the 1.6.0 migration reference
- docs: add the untyped-node placeholder step the plan dropped
- docs: assess grimoire 1.6.0 compatibility
- docs: collapse the repeated shape registrations in the plan
- docs: correct lookup-vocabulary consumer claim in cli-design
- docs: correct stale claims about tests and spec coverage
- docs: correct the BodyInputException namespace in the plan
- docs: correct the InlineData array wrapping in the plan
- docs: correct the book-folders read role in the spec
- docs: correct the duplicates enum and wrapper handling
- docs: correct the plan's aot claim about serializing a JsonElement
- docs: correct the untyped-array counts to the raw spec
- docs: correct the version strategy to one server per cli version
- docs: correct which bulk test file covers what
- docs: cut help text that restates flags and response fields
- docs: design covers, book folders and binary output
- docs: design the backup commands
- docs: design the discovery block
- docs: design the duplicates block
- docs: design the edge client and byte-passthrough output
- docs: design the file management commands
- docs: design the return of systems book-folders
- docs: design the vocabulary read commands
- docs: design transparent token refresh for 1.6.0
- docs: document the released install paths in the readme
- docs: document the search query syntax in help
- docs: drop the 1.5.6 fallback notes and the absent-flag bullet
- docs: drop the shipped ingest roadmap item
- docs: drop the shipped safety roadmap item
- docs: drop the shipped vocabularies roadmap item
- docs: drop the stub step from the duplicates plan
- docs: explain the 0.0.0 edge case in IsComparableVersion
- docs: fix a case-sensitive assertion in the plan
- docs: fix roadmap heading and search notes house style
- docs: fold task 1's review minors into the verification task
- docs: fold the single json-example generator into the assessment
- docs: gate the cleanup sweep on approval too
- docs: gate this branch on edge, not on 1.5.6
- docs: generalize the moving-channel comment in the dev pin
- docs: hand task 5's leftovers to the self-test task
- docs: list the searchable fields in search help
- docs: make the json guard's verdict testable in the plan
- docs: make the link kind vocabulary readable
- docs: name the real writability gate, not its backstop
- docs: pin the source clone to the build the stack runs
- docs: plan the book-folders implementation
- docs: plan the byte-passthrough work
- docs: plan the discovery implementation
- docs: plan the duplicates implementation
- docs: plan the switch to the nightly channel
- docs: point the update commands at the vocabularies
- docs: put the purge fact where it is actually true
- docs: re-measure the 1.6.0 migration against edge and sequence the work
- docs: record 1.6.0 session renewal
- docs: record book folders as measured against the 1.6.0 rc
- docs: record covers, book folders and the binary convention
- docs: record the backup commands and their server behaviour
- docs: record the byte-passthrough output contract
- docs: record the discovery commands and their verified behaviour
- docs: record the duplicates commands and their verified behaviour
- docs: record the file commands and their server behaviour
- docs: record the kiota response-model trial results
- docs: record the vocabulary commands in the README and coverage
- docs: regenerate coverage and correct the search note for 1.6.1
- docs: remove orphaned duplicate-handling reference from roadmap
- docs: replace the upload deviation this branch made stale
- docs: say deletes the files, not unlinks
- docs: say plainly what browse's record_id means
- docs: scope the books pipeline roadmap
- docs: show the approval gate before metadata is applied
- docs: specify the flag descriptions the plan had left blank
- docs: surface 1.6.2's changed scan, scaffold and unindex behaviour
- docs: sync the spec with the corrected help caveat
- docs: use real book and folder names in examples

## v0.1.0 — 2026-08-14

First release. A single self-contained binary that drives a Grimoire TTRPG
library server over its HTTP API — JSON in, JSON out, one command per endpoint —
tested against Grimoire v1.5.6.

### Highlights

- **34 commands over 31 of Grimoire's 220 API operations.** Systems, books, the
  library scanner, add-ons and metadata lookup are covered; binary endpoints
  (book files, thumbnails, page images, covers), book text extraction and the
  remaining systems endpoints are not. `docs/grimoire-api-coverage.md` is
  generated from the server's own OpenAPI spec, so the map of what is and is not
  implemented cannot drift from the API.
- **Metadata lookup through Grimoire's add-on system, on both systems and
  books.** `metadata-sources` reports which installed add-ons can answer,
  `metadata-search` returns ranked candidates, and `metadata-fetch` returns a
  per-field diff of what a source offers against what the resource already has,
  each row marked `only_incoming`, `differs` or `same`. Fetching writes nothing —
  applying is your own `update` call — so a value can be reviewed, edited or
  discarded first, and `current` ships beside `incoming` so nothing is
  overwritten blind.
- **Add-on management, because a stock instance has no sources at all.** Grimoire
  ships no bundled add-ons and does not fetch its index until asked, so on a
  fresh server the metadata commands have nothing to talk to. `addons refresh`,
  `install`, `update`, `uninstall`, `upgrade-all` and `settings` close that gap;
  script-backed add-ons need explicit per-install approval.
- **Built to be driven by agents.** `--help-full` prints each command's request
  and response shape, generated from the types the CLI parses and deserialises
  with rather than described in prose, and the notes carry the API quirks a thin
  client leaks: folder-derived fields a PATCH silently ignores, container
  children hidden before filters apply, and which failures mean the metadata
  source broke rather than the request.
- **Exit codes distinguish "failed" from "did nothing".** Exit 2 is an HTTP
  error; exit 3 is HTTP 200 that did not do what was asked — a bulk operation
  with a non-empty failure list, or a rescan that found a scan already running.
  An agent that only checks for zero would otherwise treat both as success.
- **The server version check runs daily, not only at login.** Self-hosted
  instances change version when the image is pulled, while a token stays valid
  for a month, so a login-only check would almost never fire. It probes
  `GET /api/about` before the first request of any command, throttled to once
  every 24 hours and forced fresh at login, and warns when the server moves
  outside the tested range.

### Features

- feat: add add-on response dtos
- feat: add addons install, update and uninstall
- feat: add addons list and addons refresh
- feat: add addons upgrade-all and addons settings
- feat: add book and scan-status response dtos
- feat: add books list and books get
- feat: add books reindex and books rescan
- feat: add books write commands
- feat: add bulk request and response types
- feat: add cleanup-missing response models
- feat: add library cleanup-missing command
- feat: add me command
- feat: add metadata lookup commands on systems and books
- feat: add metadata lookup response models
- feat: add metadata lookup service
- feat: add --parent-id and --include-children to systems list
- feat: add query string builder with url encoding
- feat: add strict request DTO for system updates
- feat: add systems batch-update and batch-tag commands
- feat: add systems service over the typed dtos
- feat: add systems update command
- feat: add the library scan commands
- feat: add the version staleness rule and warning text
- feat: add typed dtos for the systems responses
- feat: check the server version daily, not only at login
- feat: expose every systems query parameter as a flag
- feat: generate response shape samples for help-full
- feat: generate the api client from the openapi spec
- feat: generate typed request samples from the kiota models
- feat: persist when the server version was last checked
- feat: print typed request shapes in --help-full
- feat: reach the flag tier of config precedence on systems commands
- feat: read and validate JSON request bodies
- feat: seed a local admin and bind /data for the dev stack
- feat: send requests built by the generated client
- feat: stamp ci builds with a version suffix
- feat: surface the 1.5.5 system container fields
- feat: target grimoire 1.5.5
- feat: target grimoire 1.5.6

### Fixes

- fix: check the root's fields before parsing any value
- fix: correct license copyright to grimoire-cli
- fix: correct metadata-fetch query help and related caveats
- fix: correct rescan help text and stop masking two-cause 404s
- fix: cover enum placeholder and correct its ordering comment
- fix: don't pin the server's rescan metadata_mode default
- fix: don't report login failure for a failed version probe
- fix: drop duplicate rename/clear caveat from batch-update help
- fix: drop the stale one-page-rpgs example from --category help
- fix: fail loudly if the native request conversion returns null
- fix: harden --input/--stdin against bad paths and encoding
- fix: keep a corrupt config, restrict its mode, report write failures
- fix: keep the root path and word the partial-check warning honestly
- fix: log the response body when json parsing fails
- fix: model nullable book flags as bool?
- fix: move the explicit-marker fixture off a real publisher's system
- fix: name the query string in parse-failure messages
- fix: normalize the spec so kiota generates nested models
- fix: pin the dev stack to grimoire 1.5.4 and fix first-run setup
- fix: render enum placeholders as a value set, guard union unwrap
- fix: restore choice-option comment and pin its rendered set
- fix: scope body-validation messages to where the error occurred
- fix: scope the smoke test's rescan to a real path, not a miss
- fix: state batch-update's id rule and align shape ordering
- fix: surface addons update/install 404 and approval facts correctly
- fix: survive a corrupt config and write it atomically
- fix: url-encode the system id in the request path
- fix: use dash-form msbuild properties so windows bash builds work
- fix: warn at login when the version probe fails
- fix: widen file_size and mirror book bool coercion split

### Refactors

- refactor: add typed API client overloads, drop manual deserialize
- refactor: build login and about requests from the generated client
- refactor: build systems requests from the generated client
- refactor: build the login request from the generated body type
- refactor: drop comments that explain what was not done
- refactor: drop the hand-written request surface
- refactor: drop unreachable catch around login version check
- refactor: share the option, body-source and help-render helpers
- refactor: validate request bodies against the generated models

### Tests

- test: add pymupdf fixture generator for the local stack
- test: add smoke test covering login, token persistence and json output
- test: add token, debug-http and log-layout coverage
- test: assert a container's children in the AOT smoke test
- test: assert container behaviour in the smoke test
- test: assert every systems filter and sort in the smoke test
- test: cover books and library commands in the smoke test
- test: cover help rendering and role tagging
- test: cover library cleanup-missing
- test: cover metadata lookup against a fixture source
- test: cover non-ascii query encoding
- test: cover response DTOs in self-test AOT check
- test: cover the add-on commands against a local fixture index
- test: cover token extraction, version compare, stdin password and config resolution
- test: exercise the login body self-test actually sends
- test: fail the smoke test when the cli exits non-zero
- test: group tests by area like abs-cli
- test: harden the smoke test against a stale config
- test: prove bad systems ids exit 2 with no stack trace
- test: restructure the fixture library onto system containers
- test: seed a fixture library for the local stack
- test: tighten role-tag, model-drift and cancel-scan assertions

### Chores

- chore: give the dev stack its own docker network
- chore: rename docker/.env.example to docker/env.example
- chore: scaffold grimoire-cli development environment
- chore: scrub internal references and retire the bootstrap docs
- chore: untrack the devcontainer feature lock
- ci: add release packaging and install scripts
- ci: pin the Kiota generator to the committed lock version
- ci: port the abs-cli release skill
- ci: run the smoke test against a seeded local grimoire

### Docs

- docs: accept the generated client's binary cost
- docs: add api coverage and compatibility references
- docs: add architecture, build, container, testing and release refs
- docs: add auth, config, io and cli-design references
- docs: add enum rendering rule to typed request shapes design
- docs: add login and smoke-test design and plan
- docs: add start-here prompt, fix library bind path under docker-outside-of-docker
- docs: add systems commands design and plan
- docs: add the 1.5.5 and release-skill design and plan
- docs: add the systems write commands design, deferred
- docs: clean up rescan-conflict prose and sync spec with shipped help
- docs: correct bulk and rename claims for v1.5.5
- docs: correct scanner fixture assumptions in spec and plan
- docs: correct stale claims about release plumbing in CLAUDE.md
- docs: correct systems get --id wrinkle, one crash not two
- docs: correct the 422 operation count
- docs: correct the book dto field types in the plan
- docs: correct the category value set and book-desc caveat
- docs: correct the pruning caveat and tighten review notes
- docs: correct the response-shape docstring after generation
- docs: correct the scanner citation to v1.5.6 line numbers
- docs: correct the --server/--token rule for login
- docs: correct the smoke-test steps and the one-page aliases
- docs: correct the stale server/token precedence claim
- docs: correct the v1.5.4 rename and clear-field facts
- docs: describe the version check as daily, not login-time
- docs: design books and library commands
- docs: design library cleanup-missing
- docs: design the add-on commands
- docs: design the metadata lookup commands
- docs: design typed request shapes for --help-full
- docs: distinguish role dependencies from plain authentication
- docs: drop status reporting from the readme
- docs: drop the server-side container news from the roadmap
- docs: extract shared helpers ahead of the books commands
- docs: fix fixture manifest example and other addons doc drift
- docs: fix section docs, model count, and generator checklist
- docs: fix stale citations and comments in the write-commands work
- docs: fix stale references and miscounts from the client migration
- docs: fix the incomplete local-stack reset procedure
- docs: fix truncated string literal in the plan help text
- docs: generate the api client from the openapi spec
- docs: generate the coverage doc in abs-cli's shape
- docs: leave the changelog to the release process
- docs: link the compatibility guide and fix stale references
- docs: make abs-cli the stated reference and record the gaps
- docs: make the roadmap a list of intended work only
- docs: move request fields into --help-full and trim the notes
- docs: move the cross-cutting addon tests to task 4
- docs: pin upstream reference to v1.5.4 and record patch semantics
- docs: plan systems write commands and me
- docs: plan the server version check cadence
- docs: plan typed request shapes ahead of books
- docs: reconcile branch-created documentation inconsistencies
- docs: record case-sensitive category filter in the plan
- docs: record generated-model validation and the kiota workaround
- docs: record library cleanup-missing
- docs: record login and smoke-test completion in handover
- docs: record that rescan never clears a stale is_explicit flag
- docs: record the 1.5.5 container mechanics and coverage
- docs: record the add-on commands
- docs: record the books and library commands
- docs: record the empty --id crash as a known wrinkle
- docs: record the generated api client
- docs: record the main and tag rulesets
- docs: record the metadata lookup commands
- docs: record the override-flag and role-tag conventions
- docs: record the request-shape generator
- docs: record the version check cadence
- docs: record verified write semantics and roadmap state
- docs: refresh readme, handover and start-here for the seeded stack
- docs: remove references to private companion repos
- docs: remove references to the private management repos
- docs: reorder the roadmap around the first release
- docs: restore abs-cli's command implementation conventions
- docs: restore the batch-update rename/clear caveat
- docs: restore the full help-text conventions from abs-cli
- docs: restructure claude.md after abs-cli and move api notes to docs
- docs: rewrite readme after the abs-cli model
- docs: sharpen the role-section test step in the plan
- docs: split resolved wrinkles out and document the tap token
- docs: state server capability, not library organisation
- docs: state why abs-cli is followed, not just that it is
- docs: sync spec's books list notes with finding 3's shipped wording
- docs: tighten systems help text to abs-cli's density
