# Grimoire compatibility

## Matrix

| grimoire-cli | Grimoire | Status |
|---|---|---|
| 0.1.x | 1.5.6 | superseded by 0.2.x |
| 0.2.x | 1.6.2 | superseded by 0.3.x |
| 0.3.0 | 1.7.0 – 1.7.1 | superseded by 0.3.1 |
| 0.3.1 | 1.7.2 | superseded by 0.4.0 |
| 0.4.0 | 1.7.2 – 1.7.3 | superseded by 0.5.0 |
| 0.5.0 | 1.8.0 | superseded by 0.6.0 |
| 0.6.0 | 1.8.0 | superseded by 0.7.0 |
| 0.7.0 | 1.9.0 | superseded by 0.7.1 |
| 0.7.1 | 1.9.0 – 1.9.1 | superseded by 0.7.2 |
| 0.7.2 | 1.9.0 – 1.9.2 | superseded by 0.7.3 |
| 0.7.3 | 1.9.0 – 1.10.0 | superseded by 0.7.4 |
| 0.7.4 | 1.10.1 | superseded by 0.7.5 |
| 0.7.5 | 1.10.1 – 1.10.2 | superseded by 0.7.6 |
| 0.7.6 | 1.10.1 – 1.10.2 | superseded by 0.8.0 |
| 0.8.0 | 1.11.0 | superseded by 0.8.1 |
| 0.8.1 | 1.11.0 – 1.11.1 | superseded by 0.8.2 |
| 0.8.2 | 1.12.0 | superseded by 0.8.3 |
| 0.8.3 | 1.12.1 | current, on `main` |

**The floor rises only when something forces it**, not on every server release.
Each row above records a pairing that was necessary at the time — 1.5.6 → 1.6.0
because the 1.6.x line changed the token lifetime and made the library writable,
1.7.0, 1.7.2, 1.8.0 and then 1.9.0 because each added a flag older servers silently
drop, 1.10.1 because `books cover` needs routes older servers lack, and 1.11.0
because `systems list --game-type` is a flag 1.10.x silently drops (below),
and 1.12.0 because 1.11.x silently drops `systems list --description-chars`,
and 1.12.1 because 1.12.0 silently drops `books links add --category`.
Absent a reason like that, a bump raises `MaxTestedVersion` and leaves the floor
where it is. Whoever stays on an older Grimoire stays on the grimoire-cli release
its row names. Those releases get no further fixes: upstream has no LTS line, so
there is no support branch for a backport to land on.

**Adding a flag that an in-range server would ignore is what forces a floor, so
it is a decision to take deliberately rather than a detail of a bump.** A field
an older Grimoire does not know is dropped by Pydantic rather than rejected, so
the command answers 200 and does nothing — the one failure the version warning
exists to catch.

`main` targets Grimoire 1.12.1. Reaching 1.6.0 was more than a version bump: it
shortened the access token from 30 days to 30 minutes and made the library
writable, which is why the CLI renews its own session
([authentication.md](authentication.md)) and why the `files` endpoints exist at
all. 1.6.1 and 1.6.2 were additive on top of it, the latter adding `model` as a
fifth collection alongside books, maps, tokens and audio.

1.7.0 is additive again. What reaches the shipped commands:

- **Token frames are a third folder marker.** A folder anywhere under `tokens/`
  can declare that its images are token-editor frame art, so `files folder
  create` and `files folder markers` both gained `--frames-container`, and
  `files browse` reports `frames_container` per row. The `/api/token-frames`
  routes that read the marker are unimplemented here.
- **Both markers are now refused where they would be inert.** A container kind
  only means something inside `books/` at a depth where a game system belongs,
  and the frame marker only under `tokens/`; writing either elsewhere used to
  succeed and change nothing about the next scan, and is now a 400. `browse`
  answers the same question up front, per row as `accepts_container_kind` /
  `accepts_frames_marker` and for the browsed folder as
  `children_accept_container_kind` / `children_accept_frames_marker`.
- **Tags can no longer contain `/` or `\`** on any write path — `books update`,
  the `batch-tag` commands and `systems books folders set` all 422 on one. The
  tag routes took `{internal:path}` in exchange, so a slashed tag created before
  the rule is reachable by `tags items` rather than stranded.
- **The add-on index is a list.** `addons list` and `addons settings` answer with
  `index_urls` alongside the singular `index_url`, and each entry carries
  `available_in`, `changelog` and `source_url`. `addons refresh` reports
  per-index `errors`. Setting more than one index and choosing which to install
  from are unimplemented.
- **`search` hits carry `variants`**, and `GET /api/changelog` and the map VTT
  authoring routes are new and unimplemented.

Upstream also fixed the rename path: `files move` and `files rename` matched
index rows on the absolute `filepath`, which is spelled however `LIBRARY_PATH`
is written, so a mismatch renamed the file while relinking nothing and the next
scan inserted a second row. Matching moved to `relative_path`.

**`MinSupportedVersion` moved to 1.7.0 for one reason: `--frames-container`.**
Nothing the CLI calls was removed or renamed, and every other command still
works against 1.6.2 — but 1.6.2's `CreateFolderRequest` and `MarkersRequest` are
plain `BaseModel`s with Pydantic's default `extra='ignore'`, so that flag's field
is dropped and the folder is created with no marker and a 200. A silent no-op is
what the floor warning is for; without the new flag this release would not have
needed one.
`docker/docker-compose.yml` pins the `1.10.1` release tag, so the spec cannot
drift under the committed client between regenerations.

**1.7.1 raised `MaxTestedVersion` and left the floor alone** — the first bump
here to do so, and the shape a bump takes when nothing forces a floor. Its
request surface is unchanged but for one additive response field, so the CLI
reached 1.7.0 and 1.7.1 alike and the supported range was both at the time. What
it changes is behaviour the CLI passes through:

- **`tags list` counts are live.** A tag's `count` now comes from the same
  resolution `/items` uses, so a tag whose carriers are gone reads 0 rather than
  counting dead links. Counts can therefore drop across this upgrade without
  anything having been untagged.
- **Folder-tag rows follow the tree.** `files delete` on a directory now purges
  the folder-tag rows at and beneath it, and `files move` / `files rename` carry
  them onto the new path, descendants included; a collision absorbs the source's
  tags into the existing destination row. On 1.7.0 both left the rows behind,
  stranded on a path that no longer existed (upstream #445). A row for a path
  that was never on disk is still unreachable on either version — nothing walks
  it, because the purge runs only when a real directory is deleted.
- **`ocr_pages_skipped` is new on `books get` and the book rows of
  `systems get`.** Greater than 0 means the book is indexed but only partly
  searchable: those pages exceeded `OCR_PAGE_TIMEOUT` and their text is missing.
  `books reindex` resets it to 0.

**1.7.2 adds one book field and one query parameter**, both optional on the
wire. Carrying the parameter is what moved the floor (below):

- **`product_code` is a new book metadata field** — the publisher's catalogue
  number (`PZO9001`, `TSR 9247`), the identifier most RPG PDFs carry instead of
  an ISBN. It reads back on `books get`, `books list`, the book rows of
  `systems get` and `search`, and `books update` / `books batch-update` accept
  it because the generated model does. An older server drops it and answers 200.
- **`search` gained the `code:` field**, aliased `sku` and `product_code`, and a
  bare query now matches the product code alongside title and filename. Matching
  is blind to spaces and hyphens on both sides, so `code:TSR9247` finds
  `TSR 9247`. On 1.7.0 / 1.7.1 the prefix is unrecognised and searched
  literally, which returns nothing rather than erroring — `search fields`
  answers what the server in front of you actually takes.
- **A quoted phrase is one FTS token**, so `"lucky feat"` and `text:"lucky
  feat"` are phrase searches rather than an implicit AND. Same query, different
  hits, across this upgrade.
- **`GET /api/maps` and `GET /api/tokens` take `sort=path|name`**, carried by
  `maps list --sort` and `tokens list --sort`. Omitting the flag sends no
  parameter and leaves the server on `path`, the order the CLI has always
  returned. This is the flag that moved the floor (below).
- **Map and token thumbnails survive a rename.** Both routes now fall back to
  the path hash when the filename-derived name misses, instead of 404ing for an
  image that is on disk.
- **An add-on update that needs a newer Grimoire is no longer offered.**
  `addons list` reports `update_available: false` and omits the entry from
  `available_in` where the build in the index requires a server past this one.

**`MinSupportedVersion` moved to 1.7.2 for one reason: `--sort`.** Same shape as
the 1.7.0 move. `sort` is an unknown query parameter on 1.7.0 and 1.7.1, and
FastAPI ignores it rather than refusing the request, so `--sort name` there
answers 200 with path-ordered rows — the silent no-op the floor warning exists
to catch. Nothing else in 1.7.2 needed a floor: `product_code` rides the
generated body model, and every other command still reaches 1.7.0.

**1.7.3 raised `MaxTestedVersion` and left the floor alone.** Nothing the CLI
sends changed. What moved is around it:

- **API keys.** New `/api/api-keys` routes, and `get_current_user` accepts an
  `X-API-Key` header ahead of any session (`auth.py:303`). A key acts as its
  owner, narrowed to the permissions it was granted; `API_KEYS_ENABLED`
  switches the feature off instance-wide. `login --api-key-stdin` needs 1.7.3;
  the floor stays at 1.7.2 because a key login there fails loudly with a 401
  rather than silently doing nothing. The `/api/api-keys` routes are not
  implemented.
- **The instance-wide stats key is gone.** `/api/settings/api-key` and
  `settings.stats_api_key` are removed, and `GET /api/stats` now takes a session
  or a key with the `stats` permission. `library stats` always sent a session,
  so it is unaffected.
- **`maintenance/cleanup-missing` is tagged `library`**, so a key's library
  permission reaches it. It now lists under library in the coverage table.
- **Moving a book keeps its search text.** On 1.7.2 a move, through `files
  move` / `files rename` or one the scan detected on disk, deleted the book's
  FTS rows but left it marked indexed, so its page text dropped out of `search`
  for good (upstream #503). Migration 0037 re-queues the books earlier moves
  emptied, so the first scan after upgrading may re-read or re-OCR some books.

**`MinSupportedVersion` moved to 1.8.0 for the list filters.** 1.8.0 moved
gallery filtering, sorting and folder grouping onto the server (upstream #221),
and every new parameter is unknown to 1.7.3, which FastAPI ignores rather than
refuses — `maps list --query forest` there answers 200 with every map. The floor
is the only signal. What reaches the shipped commands:

- **Media list filters.** `maps`, `tokens`, `audio` and `models list` share one
  parameter set (`routers/_browse.py`): `--query`, `--tags`, `--favorites`,
  `--added-since`, `--folder`, `--sort` (now `path|name|size|added_at|title|duration`)
  and `--order`. `path` and `name` both order by a natural-sort key now, and
  `audio` / `models list` default to `path` where they sorted by filename.
- **`books list`** gains `--sort title|added_at`, `--order` and `--added-since`.
- **`systems get`** gains `--include-books`, and the response gains `scope_path`.
- **`tags items` is paged.** It returned every item; 1.8.0 returns 100 unless
  `--limit` says otherwise, so the flag is what keeps the rest reachable.
  `folders[]` now carries a count and a `key` rather than the items, which come
  from the new `tags folder-items`.
- **`files upload --on-conflict replace`** overwrites an indexed book's file and
  keeps its id. An unknown value is now a 400 rather than a silent rename.
- **`library cancel-scan`** answers `cleared_stale` for a scan whose heartbeat
  stopped, and a stale flag no longer blocks `rescan`, `cleanup-missing` or
  `duplicates scan`.
- **Guests lose a few reads** — `stats`, `tags`, the lookup vocabularies and
  the archive download now need a non-guest account. No role tag changes: the
  default carries none.

The `characters`, `content` and `rulesets` routes, the media `/groups` routes and
the system shelf routes (`/books`, `/book-groups`, `/book-facets`) are new and not
implemented.

**1.9.1 raised `MaxTestedVersion` and left the floor alone.** Nothing the CLI
sends was added or removed. What moved around it:

- **Token-in-URL auth is gone**, and a session cookie counts only for GET and
  HEAD (`auth.py:351-353`, `385-391`). The CLI always sends `Authorization:
  Bearer`, so nothing changes for it; the spec's `?token` parameter vanished
  from every route.
- **GM and admin tokens are re-checked on every request** (`auth.py:409-454`).
  A role change, deleted account or revoked session is an immediate 401
  without `X-Token-Expired`, so the CLI does not try to refresh.
- **`/api/openapi.json` needs a session** unless `API_DOCS=public`, which the
  local stack sets so the generators can fetch it.
- **Plain-http add-on index URLs are refused** unless the host is local or
  private (`addons/urls.py:26-38`). The fixture index is served as
  `addon-index.localhost` for that reason.
- **Seeded passwords must be long and uncommon** (`seed_users.py:62-72`), so
  `docker/users.json.example` ships bcrypt-sha256 hashes, which skip the check.
- **Visibility is enforced more widely.** An explicit book a user may not see is
  a 404 on `books get`; a system or book outside a GM's reach is a 404 on its
  writes; `tags` counts and `library stats` are scoped to the caller.
- **`campaigns availability set --user-id` works**, for the owner or an admin.

**1.9.2 raised `MaxTestedVersion` and left the floor alone.**

- **`library cleanup-missing` refuses an unmounted library.** A library root
  that is missing or empty while the database holds rows is a 409, unless
  `--force` (`routers/maintenance/core.py`, `_helpers.py:72-83`). On 1.9.1 the
  server ignores `force`, but it also never refuses, so the flag forces no
  floor. The response gains a `models` count.
- **`GET /api/maintenance/cleanup-missing/preview`** is a new dry run, and the
  Codex compare routes are new; neither is implemented here.

**1.10.0 raised `MaxTestedVersion` and left the floor alone.** No request a
command sends changed; the help text did.

- **Media `--limit` is capped at 100000** (`routers/_browse.py`); the CLI now
  enforces it. 1.9.x had no ceiling but the same default, so nothing is lost.
- **`library scan-status`** gains the `reconciling` and `pruning` phases and
  `step_done` / `step_total`. **`library cleanup-missing`** commits every 200
  rows rather than per row (`services/library_cleanup.py`).
- **`books reindex`** gates on `can_reocr`, now on every book, rather than on
  image-only PDFs.
- **Add-on script approval carries over** an install or upgrade while the
  script and its env names are unchanged (`addons/install.py`).
- **Codex collection sync, character transfer and schema updates** are new;
  none is implemented here.

**1.10.1 raised the floor to itself.**

- **`books cover upload | from-source | delete`** wrap the new
  `/api/books/{id}/cover` routes; an older server answers them 404. Reading
  the cover stays `books thumbnail`, which now serves a custom cover first
  (`services/books/covers.py:97-99`).
- **Read responses gain fields:** books carry `has_custom_cover`,
  `cover_version`, `access_level` and `effective_access_level`; systems carry
  `access_level`. `has_thumbnail` is also true for a custom cover.
- **Backups include book covers**, and `library cleanup-missing` prunes
  orphaned ones.

**1.10.2 raised `MaxTestedVersion` and left the floor alone.** No route was
added or removed; the help text and two bounds changed.

- **Every page route takes a page from 1 to 1000000** (`routers/_page_num.py`);
  the CLI now enforces it on `books page | page-text | page-words` and
  `maps page`. 1.10.1 had no bound, so nothing valid is lost.
- **`addons update --script-approved true`** on an add-on with no script is a
  400, not a 404, and a refused call saves neither flag
  (`routers/addons/core.py:283-302`).
- **`books cover upload`** refuses an image over 40 megapixels with a 400
  (`services/books/covers.py:43,126`).
- **`books update` / `batch-update`** 422 a category that is not one folder
  name (`routers/books/_schemas.py:100-109`).
- **Campaign resources respect book access.** `campaigns resources add` 404s a
  book the caller cannot read; `bulk` and `campaigns create` skip it, and
  `create` now forces a restricted book to `gm` as `bulk` does
  (`routers/campaigns/_helpers.py:251-289`). Lists leave such books out.

**1.11.0 raised `MaxTestedVersion` and left the floor alone.** The bump adds no
command or flag; the 68 new routes (armies, leagues, GM screen, wiki map pins,
book↔system links, folder access rules, media `index`) are left for later
work. One route went: `PUT /api/themes/source`, which the CLI never wrapped.
Behaviour under existing commands changed, and the help text follows it:

- **`books update` / `batch-update`** can no longer clear `category`: `""` is a
  422 (`routers/books/_schemas.py:107-121`). `year` is bounded to 0–9999 on
  books and systems.
- **`campaigns delete`** on a parent campaign detaches its children instead of
  failing with a 500 (`routers/campaigns/core.py:406`). Campaign writes 403
  while the GM's campaign access is disabled, beside the 409 while archived
  (`routers/campaigns/_writable.py`).
- **`files upload --on-conflict replace`** overwrites maps, tokens, audio and
  models as well as books (`services/library_fs/uploads.py:41`).
- **Deleting a library map** copies it into every campaign that uses it and
  rewrites their links (`services/campaigns/map_copies.py`).
- **A second library tree, `armory/`,** holds wargame systems; book counts on
  a system include books linked onto its shelf from elsewhere; admin folder
  access rules can hide books from non-admins. All three surface in existing
  list, count and search output.
- **Search** treats `%` and `_` literally, caps `q` at 500 characters and
  answers an over-complex query with a 400.

**0.8.0 raised the floor to 1.11.0.** It wraps the new routes listed above;
an older server answers those 404. Two inputs instead pass silently on 1.10.x:

- **`systems list --game-type`**: 1.10.x has no `game_type` filter
  (`routers/systems/core.py` at v1.10.2), so `--game-type wargame` returns 200
  with every role-playing system.
- **`campaigns wiki create` with `"page_type":"map"`**: 1.10.x knows only
  `note` and `session` (`routers/campaigns/_schemas.py:190` at v1.10.2), so the
  page is saved as a `note` and its `map_id` is dropped.

**1.11.1 raised `MaxTestedVersion` and left the floor alone.** No route the
CLI wraps was added or re-gated; the only new routes are `/api/oauth/requests`,
which the CLI does not wrap. Behaviour under existing commands changed, and the
help text follows it:

- **`campaigns availability toggle-cancel`** admits the owner only; admins no
  longer pass (`routers/campaigns/schedule.py:361-363`). **`availability set
  --user-id`** 404s a user who is not in the campaign (`schedule.py:305-308`).
- **`books update` / `batch-update`** resolve `language` against a fixed list;
  an unknown value is stored as `""` without an error (`models/languages.py`).
- **Deleting a campaign, member or guest** removes their uploaded files from
  disk (`routers/campaigns/core.py:407`, `members.py:161`, `guests.py:172`).
- **`campaigns schedule set`** validates its fields (HH:MM times, `monthly_week`,
  at most 7 `days`, 600 `custom_dates`) with a 400 (`schedule.py:132-151`);
  wiki page and template bodies over 1,000,000 characters are a 422.
- **Paths and parents hide what the caller cannot see**: `relative_path`,
  `parent_id`/`parent_name` and `scope_path` stop at a hidden container
  (`services/reader_paths.py`). A wiki map page whose picture the caller cannot
  read reports `source: hidden`.
- **An unrouted `/api` path is a JSON 404**, not the SPA's HTML 200
  (`backend/spa_fallback.py`), so `systems get --id ""` now exits 2 with the
  not-found hint rather than a not-JSON error.

**0.8.3 raised the floor to 1.12.1.** It wraps the new routes below; an older
server answers those 404 or 405. One input instead passes silently on 1.12.0:

- **`books links add --category`**: 1.12.0's `BookSystemLinkCreate` has no
  `category`, so the link is made under the book's own category
  (`routers/_book_link_schemas.py:59` at v1.12.1).
- **`books links update`**, **`campaigns wiki history`** and **`campaigns wiki
  trash`** are new routes.
- **`campaigns wiki delete`** moves the page to a 30-day trash rather than
  deleting it (`routers/campaigns/wiki.py:641-647`).
- **`campaigns wiki update`** takes `base_body` (412 when the page changed) and
  `autosave` (`routers/campaigns/wiki.py:450-465`).
- **GM and admin tokens are checked against the session on every request**, and
  player and guest tokens on every write: a revoked session or deleted account
  is a 401 without `X-Token-Expired` (`auth.py:436-470`).

**0.8.2 raised the floor to 1.12.0.** It wraps the new routes below; an older
server answers those 404 or 405. One input instead passes silently on 1.11.x:

- **`systems list --description-chars`**: 1.11.x has no such query parameter,
  so it returns 200 with full descriptions (`routers/systems/core.py:64` at
  v1.12.0).
- **`systems delete` and `campaigns owner token`** are new routes.
- **`books update` / `batch-update`** with a changed `category` now move the
  file and answer `moved_to` / `moved` (`routers/books/core.py:325-335`).
- **A token upload** without the editor's `recipe` clears the stored recipe
  (`routers/campaigns/uploads.py:474-476`).
- **Input caps**: 1000 batch items (`services/bulk_service.py:36`), 500
  `shared_user_ids` per item (`routers/campaigns/_schemas.py:13`), 200 book
  `tags` (`routers/books/_schemas.py:24`).
- **`backups create`** answers 409 when a file fails partway into the archive
  (`routers/backups/core.py:57-59`).

## Runtime check

`src/GrimoireCli/Api/GrimoireApiClient.cs` defines `MinSupportedVersion` and
`MaxTestedVersion`, both currently `"1.12.1"`. A check runs before the first
request of any command, calling `GET /api/about` and comparing the reported
version against that range. It is throttled to once every 24 hours — a
config with a recent `lastVersionCheck` skips the probe entirely — and
`login` always forces one regardless of how recently the last check ran.
Both fields live in the config file (`lastVersionCheck`, `lastServerVersion`;
see [configuration.md](configuration.md)) so the cadence persists across
invocations.

- Below `MinSupportedVersion` → a warning on stderr that some features may
  not work.
- Above `MaxTestedVersion` → a warning on stderr that the server is newer
  than anything this CLI has been tested against.
- Inside the range → nothing (a debug line only, under `--debug`).
- No numeric component to compare (e.g. the literal `nightly`) → skipped
  silently, with a debug line only.

A probe that fails — unreachable server, non-2xx, unparseable body — is
silent except under `--debug`, and leaves `lastVersionCheck` untouched so the
next invocation retries rather than waiting out the full window.

Either way the CLI **never refuses to run** — the warning is advisory, not a
hard gate.

### Known limitation: one server, one slot

`lastVersionCheck` / `lastServerVersion` are a single slot in the config
file, not keyed by server. Pointing `GRIMOIRE_SERVER` at a
second instance records that instance's version into the same slot, which
can suppress the check for the original server for up to 24 hours and, if
the two are alternated, can print a warning claiming the server "moved"
between versions that is not true of either one. This is warn-only, so
nothing breaks — but treat the record as belonging to whichever server was
checked most recently, not to any one server in particular.

## Handling a Grimoire release

1. Pin the reference clone to the new tag:

   ```bash
   git -C temp/grimoire fetch --depth 1 origin tag vX.Y.Z
   git -C temp/grimoire checkout vX.Y.Z
   ```

2. **Bump the Grimoire image tag in `docker/docker-compose.yml` and restart the
   stack on the new version first** — the client is regenerated from a running
   server, never a file on disk:

   ```bash
   docker compose -f docker/docker-compose.yml up -d --wait
   ```

3. **Regenerate the committed client and review the diff.** This is the
   authoritative list of what changed in the request surface — paths, methods,
   query parameters and every request body — and it beats reading release
   notes. Regenerating in place is what makes the diff exist at all: the
   previous output has to already be in git for `git diff` to show anything.

   ```bash
   bash tools/generate-api-client.sh
   git diff src/GrimoireCli/Generated
   ```

4. Diff the serializers backing the response shapes the spec still types as
   `{}` — the generator cannot see those, and stdout is a byte passthrough
   with no DTO to update, but a field the exit-code readers
   (`ReadStringProperty`, `HasItems`) key on, or documented behaviour in
   [grimoire-api-notes.md](grimoire-api-notes.md), can still change shape
   underneath them:

   ```bash
   git -C temp/grimoire diff vOLD..vNEW -- backend/routers/ backend/models/ backend/services/
   ```

   Scope it no tighter than that. A release can move a documented rule out of
   `core.py` entirely: 1.6.2 changed the scaffold guard in
   `services/library_fs/folders.py`, the duplicate-scan statuses in
   `routers/duplicates/detection.py` and the mergeable-field sets in
   `models/collections.py`, none of which a `*/core.py` glob reaches.

5. Update flags and help text to match. Regenerate the `--help-full` sample
   file, now downstream of the client regeneration in step 3:

   ```bash
   dotnet run --project tools/GenerateJsonExamples -- src/GrimoireCli/Commands/JsonExamples.g.cs
   ```

   Re-run `bash docker/seed.sh` and `bash docker/smoke-test.sh`. Update
   `MinSupportedVersion` / `MaxTestedVersion` in `GrimoireApiClient.cs`, the
   matrix above, and the compatibility line in `README.md` — all in the same
   PR as the code change, alongside the regenerated
   `src/GrimoireCli/Generated/`.
