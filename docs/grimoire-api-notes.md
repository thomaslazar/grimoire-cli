# Grimoire API notes

Behaviour verified against Grimoire **v1.5.6** — the release the live instance
runs — by reading `temp/grimoire/` at that tag and by calling the API. The local
stack runs the `1.10.0` release, so a note measured there says so. Don't
re-derive these, and don't trust the published docs over them. Re-verify after a
server upgrade — see [grimoire-compatibility.md](grimoire-compatibility.md) for
the bump procedure.

`main` upstream carries unreleased work that no instance runs. Pinning the
reference clone to the release tag is not optional; reading `main` is how the
first round of wrong conclusions happened. Bulk endpoints and guarded renames
were both examples of this at v1.5.4 — both shipped in v1.5.5, see below.

## Auth

Measured against `hunterreadca/grimoire:1.6.0` — not the v1.5.6 the
rest of this file describes.

- **`HTTPBearer`.** `POST /api/auth/login` returns `{"token": …, "user": {…}}`
  and sets two HttpOnly cookies: `grimoire_session=<jwt>` (`Path=/`,
  `SameSite=lax`) and `grimoire_refresh=<opaque>` (`Path=/api/auth`,
  `SameSite=strict`). Both carry `Max-Age=2592000` whatever the JWT's real
  life, so cookie lifetime says nothing about expiry.
- **`/api/auth/setup` returns the same body shape.** The key is `token`, not
  `access_token`.
- **The access token lives 30 minutes.** Observed `exp - iat` is 1800s, per
  `ACCESS_TOKEN_EXPIRE_MINUTES` (`backend/config/env.py:706`, v1.10.0,
  env-overridable). Claims
  are `sub`, `username`, `role`, `iat`, `jti`, `exp`, `sid`. v1.5.6 issued a
  single JWT valid 30 days and no refresh token at all.
- **The refresh token is opaque text, not a JWT**, so its expiry cannot be read
  locally. Only the server knows when it dies.
- **`POST /api/auth/refresh` authenticates on the cookie alone** — no bearer
  header, and the spec declares no bearer security on it. It returns the same
  `{"token", "user"}` shape and re-sets both cookies. `sid` is unchanged across
  a refresh: the session persists and only the tokens rotate. `rotate_session`
  also slides `expires_at` 30 days forward, so an actively used session does
  not age out.
- **It tolerates a stale `Authorization` header** — verified 200 with a
  deliberately expired token attached.
- **Replaying a rotated refresh token revokes the session.** `rotate_session`
  moves the old hash into `previous_token_hash`, and `get_active_session` reads
  a hit there as theft (`backend/sessions.py`). Verified: after rotating
  `T0 → T1`, replaying `T0` returned
  `401 {"detail":"Invalid or expired refresh token"}` *and* killed `T1`, valid
  seconds earlier. There is no grace column, timestamp or knob.
- **An expired access token is distinguishable from other 401s.**
  `get_current_user` answers it with `401`,
  `{"detail":"Token expired - please log in again"}` and the header
  `X-Token-Expired: 1`. A missing or malformed token yields
  `{"detail":"Not authenticated"}` or `{"detail":"Invalid token"}` with **no**
  such header.
- **Access tokens are checked against the session table on some requests**,
  as of 1.12.1. A gm or admin token is looked up on every request, a player or
  guest token only on a non-GET/HEAD/OPTIONS one (`auth.py:426-431`,
  `_refresh_role` `:436-470`, v1.12.1). A revoked session is a 401 `"Session
  has ended - please log in again"` and a deleted account a 401 `"User no
  longer exists"` (`:464`, `:468`); neither carries `X-Token-Expired`. A
  player's or guest's reads still stand until the token's own `exp`.
- **Revocation is routine, not exceptional.** A password change revokes all
  other sessions, an admin edit carrying a `revoke_reason` revokes all of a
  user's, and guest promotion or removal from a campaign revoke too. The web UI
  manages sessions directly.
- **The renewal happy path, hand-run against the local stack:** a minted
  expired access token swapped into the config produced `access token expiring
  in -60s, refreshing` → `POST /api/auth/refresh 200` → `token refresh
  succeeded` → the request succeeding, with the rotated cookie written to disk.
  CI does not cover this; the smoke test covers only the retired-session
  failure path.
- Auth endpoints are rate-limited: `AUTH_RATE_LIMIT` defaults to `10/minute`,
  and `RATE_LIMIT_ENABLED=false` disables it (`backend/config/env.py:745`,
  `:756`, v1.10.0, applied in `backend/security.py`). The local
  stack sets the latter. `/api/auth/refresh` is among them, because the cookie
  is a bearer credential.

## Responses

- **Nearly every response is untyped in the spec** — FastAPI without
  `response_model`. Response shapes come from calling the API or reading the
  source, not from the spec. Request bodies *are* typed (`GameSystemUpdate`,
  `BookUpdate`, `RescanRequest`, …).
- **`GET /api/openapi.json` returns 500 when `OPDS_ENABLED=true`** — upstream
  `hunter-read/grimoire#276`. Both the live instance and the local stack run with
  OPDS off so the spec serves.

## PATCH semantics and filtering

Applies to both `PATCH /api/systems/{id}` and `PATCH /api/books/{id}`
(`backend/routers/{systems,books}/core.py`).

- **Nulls are dropped.** Both handlers do `model_dump(exclude_none=True)` and then
  `setattr` what survives, so a JSON `null` is *silently ignored* — a field cannot
  be cleared to null, and a body of nothing but nulls returns 200 having changed
  nothing.
- **Clearing** works with `""` / `[]` for string and list fields — **except book
  `category`**, as of 1.11.0: the validator trims it, then 422s a blank value
  (`category can't be blank`), one over `CATEGORY_MAX_LENGTH = 100` characters,
  and one holding `/`, `\`, `..` or a control character or starting with a dot
  (`routers/books/_schemas.py:24`, `:126-140`, v1.12.0). In a bulk body that
  422 fails the whole request, not its item. The integer fields (`year` on
  systems; `year`/`month`/`day` on books) **cannot be cleared at all** — `null`
  is dropped and `""` fails Pydantic coercion with a 422.
- **`year` is 0–9999** on both, as of 1.11.0, else 422
  (`routers/books/_schemas.py:55`, `routers/systems/_schemas.py:85`, v1.12.0).
  A book's `month` is 1–12 and `day` 1–31 (`books/_schemas.py:142-154`).
- **`genres` and `tags` must be JSON lists**, as of 1.11.0: a bare string is a
  422 (`books/_schemas.py:110-112`, `systems/_schemas.py:132-133`, v1.12.0;
  `services/tag_service/_catalog.py:75-77`, v1.11.0). 1.10.2 iterated the
  string, storing one entry per character.
- **Unknown keys are silently discarded.** Neither `GameSystemUpdate` nor
  `BookUpdate` sets `model_config`, so Pydantic's default `extra='ignore'` applies:
  a typo'd field name returns `{"status":"ok"}` and changes nothing.
- **The response is `{"status":"ok"}`**, not the updated row. Seeing the result
  takes a follow-up `GET`. As of 1.12.0 a book's response adds `moved_to` (below).
- **A book's changed `category` moves its file**; as of 1.12.0 the response
  says where. `PATCH` commits the edit, then moves the file into the folder for the new
  category and answers `moved_to`, the new library-relative path, or `null`
  when it stayed (`routers/books/core.py:319-335`, v1.12.0); `POST
  /api/books/bulk` adds `moved: [{id, relative_path}]` (`:368-383`,
  `:417-442`). The file stays put when its folders already read as the new
  category — a book in `Maps/Some Series/` set to `map` — on a read-only
  library, in or into a linked folder (`_relocation_target`,
  `services/library_fs/moves.py:67-95`, v1.12.0), and, as of 1.12.1, when
  folder-name category inference is off library-wide or by a
  `.no-auto-category` marker (`moves.py:83-87`, v1.12.1). A failed move is logged and
  the category edit still stands (`_relocate`, `books/core.py:386-414`).
- **`tags` replace, they don't merge** (`tag_service.sync_tags_from_payload`).
  Tags live in shared tables rather than a column (upstream #235). v1.5.4 had no
  additive tag endpoint and no bulk endpoints. **v1.5.5 ships both** (issue
  #270): `POST /api/{books,systems,maps,tokens,audio}/bulk` applies per-item
  edits in one transaction (`run_bulk_update` / `apply_updates`,
  `backend/services/bulk_service.py:47-141`, v1.9.1), and `/bulk/tags` additively
  applies tags across the whole selection the same way (`run_bulk_add_tags`,
  `backend/services/bulk_service.py:144-180`, v1.9.1, request shape in
  `backend/routers/_bulk_schemas.py`). An unresolved id, or a `validate` hook
  rejection (e.g. a system name clash), fails only its own item — reported in
  the response's `errors` — not the whole batch.
- **A tag may not contain `/` or `\`**, as of 1.7.0 (`TAG_FORBIDDEN_CHARS`,
  `services/tag_service/_catalog.py:40`, v1.9.1, applied by every request schema that accepts tags). A
  slash reads as a path separator in `/api/tags/{internal}`, and Grimoire has no
  subtags, so `Storage/Box1` was a flat tag that could be created but never
  renamed or deleted (upstream #430). Validation is on **input only**: the bulk
  add path and the duplicate-merge field copier fold stored tags back in and a
  legacy tag must not 500 an unrelated write, and a `tags.json` bypasses the
  check entirely because Grimoire treats that file as the user's own. The tag
  routes took `{internal:path}` in the same release, so a legacy slashed tag is
  still reachable by `tags items` and can be renamed out of trouble.
- **`GET /api/tags` counts are live, as of 1.7.1** (`routers/tags/core.py`'s
  switch to `tag_service.live_link_counts`). A tag's `count` now comes from the
  same live-resource resolution `/items` uses, so a tag whose carriers are gone
  reads 0 rather than counting dead links. Counts can drop across the 1.7.0 →
  1.7.1 upgrade with nothing having been untagged.
- **Renaming a system was unguarded on v1.5.4.** `name` and `slug` are both
  `unique=True` (`backend/models/library.py:27-28`, v1.9.1); the handler had no
  conflict check, so a duplicate name failed at commit as an opaque 500 rather
  than a 409, and it wrote only `name` — `slug` keeps its old folder-derived
  value regardless, so the two diverge permanently and renaming the folder on
  disk creates a *second* system row instead of updating the first.
  **v1.5.5 guards the rename** (`_apply_rename`,
  `backend/routers/systems/core.py:572-592`, v1.12.0, issue #261/#262): a name clash now
  raises a 409, and a successful rename sets `GameSystem.name_is_custom`
  (`backend/models/library.py:110`, v1.12.0). **As of 1.11.0 `name` and `slug`
  are unique per `game_type`**, not globally (`models/library.py:36-37`,
  v1.12.0), so a role-playing system and an `armory/` wargame may share a name.
  The rename check still compares across both types (`core.py:583-589`), so
  renaming a system to a wargame's name 409s. This supersedes the old "scanner never
  writes `name`" mechanism — the scanner now only skips refreshing `name` from
  the folder when `name_is_custom` is set (`if not system.name_is_custom and
  system.name != name`, `backend/indexer/systems.py:301`, v1.11.0), so an unrenamed
  (default-named) system's display name still tracks a folder rename. The
  slug-divergence behaviour above is unaffected either way; the full rename
  write-up has not been re-verified end-to-end against v1.5.5 beyond this.
- **`GET /api/systems` filters are case-insensitive exact matches**, not
  substrings (`_has_value` in `backend/routers/systems/core.py`): `edition=5`
  matches `5` but never `5e`, and `genre=Cyber` never matches `Cyberpunk`. A list
  field matches if any element equals the value; an empty or null field never
  matches, so a freshly scanned system is excluded from every metadata filter.
  `genre=` tests the `genres` list, not the legacy `genre` string.
- **`category` on `GET /api/systems/{id}` is case-SENSITIVE**, unlike every other
  filter. `core.py:320` (v1.12.1) compares with `==` (`shelf_category(b) == category`) while
  `genre` goes through `_has_value`, which lowercases both sides. So
  `category=Core` returns no books and `category=core` returns them. Verified
  against a running instance.
- **A system's books include books linked onto its shelf**, as of 1.11.0
  (issue #446). `GET /api/systems/{id}` builds `books`, `book_count` and
  `total_page_count` from `book_links.on_shelf` — own books plus linked ones
  (`core.py:243-244`, v1.12.0) — and `GET /api/systems` adds linked counts to
  each row (`core.py:109-112`, `:397-400` for children). A linked row carries
  `is_linked: true` and its home system in `linked_from`. `genre` tests a
  linked book's own values; `category`, as of 1.12.1, the link's category when
  it sets one, else the book's own (`core.py:313-320`, v1.12.1; `GET
  /api/books?system_id=` likewise, `routers/books/core.py:104-122`). The automatic cover is picked from
  own books only (`core.py:263-266`, `:291-294`).
- **`GET /api/systems` lists wargames too**, as of 1.11.0: `game_type`
  (`ttrpg` | `wargame`) narrows it, and omitted means both (`core.py:55-61`,
  `:106-107`, v1.12.0). `systems list --game-type` sends it.
- **`GET /api/systems/{id}?include_books=false` returns `books: []`**, as of
  1.8.0, and computes `book_count` / `total_page_count` in SQL without the
  `explicit`, `category` and `genre` filters, so those three have no effect on
  it (`core.py:255-283`, v1.12.0); with books included the counts follow the
  filtered list (`:314-315`). The default is `true`. Either way the response
  carries `scope_path`, null for a system with no books of its own
  (`_scope_path`, `core.py:339-359`, v1.12.0): the first `category_depth` segments of an own
  book's folder, so `books/{System}`, `armory/{System}` for a wargame, and
  `books/{Container}/shared-library` for a `parent`, `family`, `publisher` or
  `generic` container, whose own books sit in that folder as of 1.11.0
  (`_serializers.py:173-189`, `indexer/constants.py:102-113`, v1.11.0).
- **`GET /api/books` sorts by `title` or `added_at`**, as of 1.8.0
  (`routers/books/core.py:59-83`, v1.10.0). `order` defaults to ascending for `title`
  and to newest first for `added_at`; a null `added_at` sorts last in either
  direction. `added_since` keeps books added at or after it, a naive value
  read as UTC, and a null `added_at` never matches (`:103-109`).

### Tag reads

Read from `backend/routers/tags/` at tag `v1.8.0`; re-read at `v1.9.1`; cites
moved to `v1.12.0`.

- **`GET /api/tags`, `/items` and `/folder-items` refuse guests**, as of 1.8.0:
  all three are `require_not_guest` (`routers/tags/__init__.py:45`, `:66`,
  `:75`).
- **`GET /api/tags/{internal}/items` pages the directly-tagged items only.**
  `limit` defaults to 100 within 0..500 (0 returns just the summary), with
  `offset` (`items.py:116-122`). `counts` is per type and `total` their sum,
  which `offset` pages through; one page runs across the types in the order
  system, book, map, token, audio, model, then by name (`items.py:30`,
  `:152-165`). `resource_type` narrows counts, items and folders to one type.
- **`folders` carries counts, not contents.** Each entry is
  `{resource_type, path, key, count}` (`items.py:186-193`): `path` is for
  display, `key` addresses the folder. As of 1.9.1 a book folder is left out
  for an account that cannot see its system or any book in it
  (`items.py:173-185`).
- **`/items` 404s `Tag not found` for a non-admin who can see none of its
  carriers**, as of 1.11.0: no visible item counts and no folder rows, while the
  tag does carry something (`items.py:79-85`, `:195-198`, v1.12.0). The check
  runs after `resource_type` narrowing but tests carriers of every type, so
  narrowing to a type the tag is not on also 404s instead of returning empty
  counts. An admin gets the empty summary.
- **`GET /api/tags/{internal}/folder-items` lists one tagged folder.**
  `resource_type` and `folder` (the `key`) are required; `limit` is 1..500,
  default 100, plus `offset`; it returns `{total, items}` (`items.py:223-250`).
  It lists everything beneath the folder, subfolders included, tagged or not.
  A folder that does not carry the tag is a 404 (`:239-240`).
- **These counts are per caller; `GET /api/tags`'s are only partly so.**
  `/items` and `/folder-items` drop explicit items for an account that hides
  them and books or systems the caller cannot access (`items.py:46-59`,
  v1.12.0). `GET /api/tags` counts only books and systems the caller can see
  (`routers/tags/core.py:91-101`, v1.9.1; `services/tag_service/_queries.py:37-54`,
  v1.12.0) but still counts explicit items, so a `tags list` count can exceed
  its `/items` `total` for an account that hides them.

### Tag writes

- `PATCH /api/tags/{internal}` re-keys. The internal key follows the new
  display whenever its lowercased form changes, folder `tags.json` entries are
  rewritten onto the new key, and if another tag already owns that key the two
  are **merged**, with the survivor returned
  (`services/tag_service/_admin.py:94-156`, v1.9.1).
- `POST /api/tags/{internal}/merge` moves item links only. Folder tags are
  untouched (`routers/tags/core.py:158-186`, v1.9.1), so a tag carried by a folder is
  still carried by it after the merge and reappears in `tags list`. The 404 is
  about a missing catalog row, not about having no links, and a folder tag
  normally has one, written through the API or registered by a `tags.json`
  scan (`services/tag_service/_folders.py:57`, `indexer/tags.py:83`, v1.9.1) — which is
  why merging a folder-derived tag succeeded when verified live against 1.7.1.
  But `library cleanup-missing` reaches `prune_orphan_tags`
  (`services/tag_service/_admin.py:182`, v1.9.1), which deletes any `Tag` row with no
  `ResourceTag` link (`services/library_cleanup.py:347`, v1.10.0) — a folder tag has
  none by construction, its count being derived at read time — so after a
  cleanup run a tag carried only by folders has no catalog row and `merge`
  404s on it, while `rename` still works because it materialises a row first.
  The target is created if missing; a self-merge 400s.
- `POST /api/tags` is idempotent by internal key and answers 201; `display`
  defaults to the value's own trimmed casing (`_catalog.py:22`, v1.9.1).
- `DELETE /api/tags/{internal}` answers 204 and strips folder associations as
  well as item links; the library is read-only, so a `tags.json` tag returns on
  the next rescan (`routers/tags/core.py:189-207`, v1.9.1).
- `/` and `\` are rejected in a created value, a new display and a merge
  *target*, but not in a merge *source* — merging is the documented way out of
  a tag created before that rule (`_catalog.py:40`, v1.9.1, `routers/tags/_schemas.py`).

## Systems writes and `me`

Verified against v1.5.6, backing `systems update`, `systems batch-update`,
`systems batch-tag` and `me`.

- **`PATCH /api/systems/{id}` answers `{"status":"ok"}`** and echoes nothing
  back (`routers/systems/core.py:554`, v1.12.0); a follow-up `GET` is the only way to
  see the result.
- **The payload that reaches the row has already had nulls and unknown keys
  removed** (`payload = data.model_dump(exclude_none=True)`,
  `routers/systems/core.py:537`, v1.12.0): a JSON `null` is dropped rather than
  clearing the field, so `""` is the only way to clear a string.
- **A rename sets `name_is_custom` permanently**
  (`routers/systems/core.py:592`, v1.12.0), after which the scanner stops re-deriving
  the name from the folder (`indexer/systems.py:301`, v1.11.0). Renaming to the system's
  own current value returns before the flag is touched
  (`routers/systems/core.py:583-584`, v1.12.0), so it stays folder-derived.
- **Bulk update is skip-and-continue.** An unresolved id or a validation
  rejection (e.g. a name clash) is reported in `errors` and does not fail the
  rest of the batch. The transaction commits once, only if at least one item
  applied, and the request is capped at `MAX_BULK_ITEMS = 1000` items
  (`services/bulk_service.py:119-141`, `:36`, v1.9.1).
- **`bulk/tags` merges and never removes** existing tags, and returns the
  full post-merge display-tag set for every updated id
  (`services/bulk_service.py:174-180`, v1.9.1).
- **`GET /api/auth/me` sets a session cookie as a side effect** when called
  with a bearer token and no existing cookie, reusing that token rather than
  minting a new one (`routers/auth/core.py:348-351`, v1.12.0) — a bare read has a
  write side effect on the client's cookie jar.
- **`GET /api/systems/{id}/factions` is not for league guests.** It depends on
  `require_not_guest` (`routers/systems/__init__.py:122`, v1.12.0), so a guest gets 403;
  `armies factions` is their twin. A role-playing system returns an empty `factions` list
  rather than an error (`list_system_factions`, `routers/systems/books.py:459-469`, v1.11.0).

## Content and rescan

- **Content arrives by `POST /api/files/upload` or on the filesystem**, then
  `POST /api/rescan` — see "Files" for the upload, which needs the library
  mounted read-write.
- **`POST /api/rescan`** takes `metadata_mode: new | missing | replace` and a
  `scope` (e.g. `books/<system>/supplements`). `missing` reapplies OPF sidecars
  while treating any populated field as user-protected. Poll `GET /api/scan-status`.
- **A `scope` that resolves to no real directory still answers `scan_started`.**
  `resolve_scope` (`indexer/metadata.py:426-465`, v1.11.0) validates only that the path
  begins with a known collection (`books`/`armory`/`maps`/`tokens`/`audio`/`models`;
  `armoury` reads as `armory`, `:443-444`) and does not escape the library root — it never checks the target exists. A scope typo'd
  or naming a non-existent subtree walks nothing and completes instantly with
  no error, so `scan_started` alone confirms the request was well-formed, not
  that anything was scanned.
- **`books rescan` and `library rescan` share one `running` flag.**
  `rescan_single_book` (`backend/services/library_scan/runner.py:440-459`, v1.10.0,
  backing `POST /api/books/{id}/rescan`) queues the book on the per-book
  re-index queue, whose drain sets the status flag
  (`backend/services/library_scan/reindex_queue.py:133-165`, v1.10.0), and
  `run_rescan_sync` (`backend/services/library_scan/runner.py:462-482`, v1.10.0,
  backing `POST /api/rescan`) guards on and sets the same flag. If a `books rescan` is still
  running in the background, a `library rescan` fired right after it sees the
  flag set and answers `already_running` (CLI exit 3) instead of
  `scan_started`. The reverse guard runs the other way: a `books rescan`
  fired while a `library rescan` is in progress sees the flag already set and
  silently skips the single-book re-read rather than racing the full scan —
  it still answers `rescan_queued`. As of 1.9.1 one fired while another
  book's re-index is draining joins that queue instead. Verified live: calling the two back to
  back without waiting for `GET /api/scan-status`'s `running` to clear
  reproduces both directions.
- **A stale `running` flag blocks nothing.** Every guard reads
  `scan_in_progress` (`services/library_scan/runner.py:83-86`, v1.10.0), which
  discounts a status whose `heartbeat` is more than 300s old (`is_stale`,
  `services/jobs.py:264-285`, `STALE_AFTER_SECONDS` at `:42`, v1.10.0) — the
  remains of a scan whose process died. A running scan refreshes the heartbeat
  every 30s (`HEARTBEAT_INTERVAL_SECONDS`, `:46`). So `POST /api/rescan` starts over a stale status
  (`library/core.py:72`, v1.9.1), as do `cleanup-missing`, sidecar export and the
  duplicate scan, rather than answering `already_running` or 409.
  `POST /api/cancel-scan` clears a stale status outright and answers
  `cleared_stale` instead of `stop_requested` (`library/core.py:109-114`, v1.9.1).
  `GET /api/scan-status` still reports `running: true` until something clears
  it; its `heartbeat` field is what tells the two apart.
- **Editions and language are metadata, not folders.** A new *flat* (non-container)
  folder under `books/` creates a system row with only `name` set; `parent_system`
  / `edition` / `system_family` stay empty until a `PATCH /api/systems/{id}`.
  This no longer covers the whole story from v1.5.5 on: a folder scanned as a
  *container child* gets `parent_system` and `edition` auto-populated at
  creation instead — see "System containers" below. **`system_family` gained a
  folder route in v1.5.6** (upstream #301): a `.system-family-container` fills
  it in on each child. It remains PATCH-only for a shelf that uses no family
  container, which is what `docker/seed.sh`'s fixtures do.

## Scanner behaviour

Backs `docker/seed.sh`'s fixture layout and the `--category` / `--book-sort`
flags on `systems get`.

- **Fixture content:** the scanner keys off extensions in
  `backend/indexer/constants.py` — `.pdf/.epub/.djvu` for books,
  `.png/.jpg/.jpeg/.gif/.webp/.bmp/.tiff/.svg` for images, plus archive and audio
  sets. A handful of tiny generated PDFs and PNGs under
  `docker/library/books/{system}/{category}/` is enough; no real books needed.
- **Categories** come from the folder name under the system
  (`backend/indexer/categories.py`). A folder named `Maps` **directly** under a
  system becomes a map category; at subfolder depth the name is inert. This is
  the `books/` (ttrpg) rule. As of 1.11.0 an `armory/` (wargame) system reads
  its folders with a separate vocabulary (`WARGAME_CATEGORY_MAP`, `army-book`
  default, `indexer/constants.py:183-259`, v1.11.0), and a folder that is not a
  category word is a faction (`indexer/factions.py:1-26`).
- **`shared-library/` is reserved inside a container**, as of 1.11.0: never a
  child system, its books sit on the container's own row with categories
  inferred inside it (`indexer/constants.py:102-113`, `indexer/books.py:262-272`,
  `:389-430`, v1.11.0). Only `parent`, `family`, `publisher` and `generic`
  containers have one.
- **A loose file directly under `books/` is never indexed, but is counted on
  the first import.** `_scan_books` skips anything that isn't a directory
  (`if not system_dir.is_dir() or …: continue`, `backend/indexer/books.py:103`,
  v1.11.0), so a
  stray `foo.pdf` next to the system folders produces no system and no book.
  `_count_eligible_files` doesn't apply the same skip, so it still counts the
  file toward `total_books` — any wait loop polling
  `scanned_books >= total_books` hangs forever with a loose file present.
  As of 1.11.0 the walk count is used only when no rows exist yet: a rescan
  takes each total from the rows the last scan left present
  (`count`, `indexer/scan.py:202-214`; `_count_registered`,
  `indexer/_context.py:119-135`, v1.11.0), so the loose file drops out of it,
  and a reported total never falls below the count scanned (`_context.py:295-297`).
  The total is still off by whatever changed since the last scan, so `running`
  remains the thing to poll.
- **Some folder names map only as the whole name**, as of 1.8.0.
  `CATEGORY_EXACT_NAMES` (`backend/indexer/constants.py:170`, v1.11.0) maps `Player(s)`
  and `GM(s)` / `Game Master(s)` to `core`, `Sheet(s)` to `character-sheet` and
  `Source(s)` to `supplement` — and, as of 1.9.0, `Journal(s)`, `Issue(s)` and
  `Back Issue(s)` to `magazine` — checked before `CATEGORY_MAP`
  (`categories.py:229`, v1.11.0). As one word of a longer name they do nothing:
  `Player Handouts` is still `handout`. `unofficial` joined `homebrew`'s
  keywords (`constants.py:159`, v1.11.0).
- **A name that is not UTF-8 is skipped, not indexed**, as of 1.9.0
  (`backend/filenames.py`, `indexer/_context.py:32-44`, v1.9.1). The scan logs a warning
  and walks on; a skipped folder takes its whole subtree with it, and the
  entry is left out of `total_books`. `files browse` still lists it, flagged
  `unreadable_name` with U+FFFD per bad byte (`routers/files/core.py:234-255`),
  and `downloads archive` leaves it out of a folder zip
  (`routers/downloads/_helpers.py:365-372`, v1.9.1). 1.8.0 aborted the whole scan instead.
- **The first import leaves `added_at` null**, as of 1.8.0
  (`backend/indexer/added_dates.py`). Every item is dated when a scan inserts
  it, except during the first import: until a full, unscoped scan has finished
  over a non-empty library (`scan.py:311-312`, v1.10.0) and no row carries a date
  (`added_dates.py:42`), inserts stay undated, so a fresh install does not
  badge its whole library as new. A freshly seeded local stack is therefore
  entirely undated — `--added-since` matches nothing and `added_at` sorts are
  name order — until something is added after that first scan.

### One-page collections

Verified against v1.5.5 (`backend/indexer/constants.py:272-284`, v1.11.0,
`backend/indexer/categories.py::detect_container_kind`).

The reserved slugs are `one-page-rpgs`, `single-page-rpgs`, `one-shot-rpgs` and
`micro-rpgs`. **`micro-rpgs` is new in v1.5.5** (upstream #262) — it did not
exist in v1.5.4, where recording it as fabricated was correct.

A reserved slug **declares a one-page container on its own**, with no marker
file: `detect_container_kind` returns `"one-page"` for it. Each loose file
directly under such a folder becomes its own single-book system, named by
`prettify_collection_name`, which capitalises any word containing no uppercase
letter — so `Lasers and Feelings.pdf` indexes as `Lasers And Feelings`.

Marker files are tested first, so a `.parent-system-container` in a
reserved-slug folder overrides the one-page flavour.

On v1.5.4 the same folder produced one system whose immediate subfolders became
category labels. Any claim about this behaviour must name a version.

- **Category values are not a closed set.** `CATEGORY_MAP`
  (`backend/indexer/constants.py`) normalises known folder-name aliases
  (`supplements/`, `sourcebook/`, `guide/`, `companion/`, …) onto the canonical
  `core`, `supplement`, `adventure`, `character-sheet`, `map`, `handout`,
  `homebrew`, `starter-set` and, as of 1.9.0, `magazine` (`magazine`, `zine`,
  `fanzine`, `periodical`; checked last, so `Zine Maps` stays `map`,
  `constants.py:161-163`, v1.11.0). A top-level folder that matches none of them
  becomes its own category: `guess_category` (`categories.py:265-299`) falls
  back to the slugified folder name (`Extras/` → `extras`). System-agnostic
  folders go through `agnostic_category` (`categories.py:302`, v1.11.0) instead,
  which slugs the immediate subfolder and yields `uncategorized` for books with
  no subfolder at all. One-page folders no longer take this path in v1.5.5 —
  they're a container (see above), so each loose file gets ordinary category
  inference as its own single-book system.
- **`(nsfw)` in a system folder name sets `is_explicit`** and is stripped from the
  stored name, so `Vampire The Masquerade 5 EN (nsfw)/` becomes a system named
  `Vampire The Masquerade 5 EN` with `is_explicit: true`.
- **`is_explicit` only ever latches on, never off, via rescan.** The
  existing-system branch is `if folder.is_nsfw and not system.is_explicit:
  system.is_explicit = True` (`backend/indexer/systems.py:285-286`, v1.11.0) — removing
  `(nsfw)` from a folder name and rescanning does not clear the flag on that
  system row; only the creation branch (`is_explicit=folder.is_nsfw`, line 268)
  sets it from the folder state. Clearing a stale flag needs a database reset, not a
  rescan. Verified against source, not yet against a live instance.
- **Leading `!`, `$`, `%` are stripped from system folder names**
  (`strip_sort_prefix`), so `!!Dungeons & Dragons/` is stored as
  `Dungeons & Dragons`. Only the contiguous leading run is removed.

### System containers

Verified against v1.5.6; line refs re-read at `v1.9.1`. Every citation is a
file in `temp/grimoire`.

- **Five container kinds as of v1.5.6** (upstream #301, which added the last
  three): `parent` (children are editions of one game), `one-page`,
  `family` (related but distinct systems sharing a lineage), `publisher`
  (one company's systems), and `generic` — a bare `.container` shelf that
  claims no relationship and propagates nothing (`indexer/constants.py`).
- A folder becomes a container via a marker file
  (`.parent-system-container`, `.one-page-container`,
  `.system-family-container`, `.publisher-container`, `.container`), the
  equivalent folder-name suffix, or a reserved one-page slug
  (`indexer/categories.py::detect_container_kind`). A folder carrying more
  than one declaration resolves by `CONTAINER_PRECEDENCE`, most specific
  first, so markers and suffixes can never disagree.
- **Only `parent` sets its children's `parent_system`.** A `family` container
  fills in each child's `system_family`, a `publisher` fills in `publishers`,
  and `generic` propagates nothing.
- A child's display name is `"<container> <folder>"` (`indexer/books.py:200`, v1.11.0), so
  `Shadowrun` + `6 DE` is `Shadowrun 6 DE`.
- `edition` is the child folder name **verbatim** (`indexer/books.py:291`, v1.11.0): a
  folder called `6 DE` yields edition `6 DE`, not `6`.
- `parent_system` is still a free-text column, auto-set to the container's name
  on child creation (`indexer/systems.py:273`, v1.11.0). Both it and the real `parent_id`
  foreign key are returned.
- Sort prefixes are stripped before the container name is used
  (`indexer/systems.py:66`, v1.11.0), so `!!Dungeons & Dragons` yields `Dungeons & Dragons`.
- **Containers nest as of v1.5.6.** `_scan_container` recurses into a child
  that is itself a container (`indexer/books.py:304-312`, v1.11.0), and category depth
  follows it: `system_depth=2 + depth` (`indexer/books.py:354`), where `depth`
  counts the containers above a child. On v1.5.5 that was the constant 3, so
  only one container level worked — any claim that nesting is unavailable
  describes v1.5.5 and earlier.
- **`GET /api/systems` hides container children before applying any filter**
  (`routers/systems/core.py:129-154`, v1.12.0). A filter on metadata only children carry
  returns `[]` with exit 0 unless `include_children=true` is also sent.
- `GET /api/systems/{id}` returns the summary shape plus `books` **and**
  `children` (`routers/systems/core.py:281`, `:334`, v1.12.0).
- `Book.category` is assigned in three places: the new-book insert
  (`indexer/_book_records.py:327`, v1.11.0), a re-home, guarded by
  `if existing.game_system_id != system.id` (`indexer/_book_records.py:221-227`),
  and a detected file move, which takes the category of the new path
  (`indexer/moves.py:301`). An ordinary rescan does **not** re-derive it, so a
  `PATCH category` holds — but converting a folder into a container re-homes
  every book in it and does reset it, as does moving the file on disk.

## Systems have no language field

`GameSystemUpdate` has 19 fields and `serialize_system_summary` returns 34 as of
v1.9.1; neither includes `language`. It exists only on books (`BookUpdate.language`), and
`GET /api/systems` has no `language` query parameter. A system's language can be
expressed only through its name (the `Shadowrun 6 DE` convention), a tag, or
per-book metadata.

As of 1.11.1 a book's `language` is one of a fixed list of 27, stored as the
lowercase English name (`german`). Any case, an ISO 639 code (`de`, `pt-BR`) or
the native name (`Deutsch`) resolves to it; anything else is stored as `""`
without an error, and over 200 characters is a 422 (`models/languages.py`,
`routers/books/_schemas.py:53,93-96`, v1.12.0).

## Add-ons

Verified against v1.5.6, backing the seven `addons` commands.

- **A fresh instance has never fetched the add-on index.** `available()`
  (`backend/addons/install.py:219`, through `_index_entries` at `:198-199`,
  v1.10.0) reads the index straight off `get_cached_index`
  (`backend/addons/registry.py:117`, v1.10.0), which stays empty until
  `refresh_index` first saves one (`backend/addons/install.py:81-148`, v1.10.0) —
  nothing ships bundled with the server. Verified live: `addons list` reports
  `available: []` and a system's `metadata-sources` reports no source until
  `addons refresh` has run at least once.
- **An index URL must be `https://` unless its host reads as local.**
  `index_url_problem` allows plain `http://` only for `localhost`,
  `*.localhost`, or an IP literal that is loopback, private or link-local
  (`backend/addons/urls.py:16-37`, v1.9.1); a private hostname such as a
  compose service name is not local. `addons settings` refuses a bad URL with a
  422 (`routers/addons/_schemas.py:37-51`, v1.10.0), and `refresh_index` checks every
  configured URL before fetching any, so one bad entry fails the whole refresh
  (`backend/addons/install.py:89-94`, v1.10.0). That is why `docker/smoke-test.sh`
  points `--index-url` at `http://addon-index.localhost/index.json`, a network
  alias of the internal `addon-index` service.
- **The index setting is a comma-joined list**, as of 1.7.0. `AddonSettingsUpdate`
  takes `index_urls` as well as `index_url`, and the plural wins when both are
  sent; either way the value is stored in one setting and split back out on read.
  `addons list` and `addons settings` therefore answer with both, `index_url`
  being the first entry (or `default_index_url` when the list is empty). Entries
  gained `available_in`, `changelog` and `source_url`, and `addons refresh`
  reports per-index `errors` alongside its `count`. The CLI still sets one URL:
  `--index-url` writes the singular field, which is the whole list.

### Trusted add-on index URLs

- `GET /api/addons/verify-index` normalizes both the supplied URL and every
  trusted URL before comparing (`addons/constants.py:44-51`, v1.9.1), so a URL differing
  only in normalization still verifies — which is why comparing against
  `addons list`'s `trusted_index_urls` client-side gives the wrong answer. It is
  guarded by `get_current_user` and carries no role; an omitted `url` yields
  `verified: false` rather than an error.

## Metadata lookup

Verified against v1.5.6, backing `systems metadata-sources` / `metadata-search`
/ `metadata-fetch` and their `books` counterparts, both live against the
fixture add-on (`docker/addon-index/fixture-source.yml`) and via
`docker/smoke-test.sh`.

- **An omitted `--query` echoes back the fallback it actually searched.**
  `systems metadata-search --id <SR4>` with no `--query` returned `"query":
  "Shadowrun 4 DE"` — the system's own name, not a placeholder.
- **`fields` came back in exactly the order `only_incoming`, `differs`,
  `same`** for `systems metadata-fetch --identity`: `system_family`
  (`only_incoming`, `current: null`), `parent_system` (`differs`, folder-derived
  `"Shadowrun"` vs. the fixture's `"Shadowrun (fixture)"`), `description`
  (`same`). Grouped by status, not by field-declaration order.
- **A fetch changed nothing.** `systems get` on the same system after both an
  `--identity` and a `--paste` fetch still reported `system_family: ""`, the
  field the fetch had offered a value for.
- **`--paste` resolved to the same `identity` the search returned** (
  `shadowrun-4-de`) for `--paste https://fixture.test/systems/shadowrun-4-de`,
  and the rest of the response was byte-identical to the `--identity` fetch.
- **A `game-system`-targeted add-on does not appear as a book source.**
  `books metadata-sources` on a book under the same system returned `"sources":
  []` while `systems metadata-sources` for that system listed the fixture —
  confirms target filtering, not that the endpoint is simply empty.
- **Grimoire Codex DB is a built-in source**, as of 1.9.0: id `grimoire-codex`,
  listed first, and only while the server has `GRIMOIRE_CODEX_DB_API_TOKEN`
  set (`routers/_metadata_lookup.py:85-88`, v1.10.0, `codex/settings.py:54-57`). A book
  search goes to its `/match` with every signal the book carries (ISBN, hash,
  authors, page count…), not the query alone; a system search is by name
  (`codex/lookup.py:43-70`, v1.10.0). An add-on id that is not a scraper is a 400
  (`addons/service.py:52-58`). Not exercised live: the local stack sets no
  token.
- **File metadata is a built-in book source**, as of 1.9.2: id `file-metadata`,
  listed last for books only (`routers/_metadata_lookup.py:30`, `:108-117`,
  v1.10.0). It reads what the file carries — PDF info, EPUB OPF, a comic's
  `ComicInfo.xml` — via `metadata/embedded.py`. Search yields one candidate,
  identity `file`, or none when the file carries nothing; an unreadable file
  or a system is a 400, never a 502 (`:120-136`, v1.10.0).
- **400, not 502, for both bad-input cases actually seen.** `metadata-fetch
  --identity <unknown>` against a real source returned `Bad request. {"detail":
  "that result is no longer available from the source"}`; `metadata-search
  --source-id <unknown>` returned `Bad request. {"detail":"add-on '<id>' is not
  installed"}`. No 502 was produced in these live runs — the fixture add-on
  never fails, so that path is unverified live.

## System covers

Verified against v1.5.6 by reading `backend/routers/systems/covers.py` and
`backend/routers/systems/__init__.py`, backing `systems cover get|upload|delete`
and `books thumbnail`.

- **Three sources of system cover art, in precedence order**
  (`systems/__init__.py:174-176`, v1.9.1): a `cover.*`/`folder.*` image in the system's
  library folder (library-managed, not reachable through the API), then an
  uploaded cover (`system.cover_image`, under `SYSTEM_COVER_DIR`), then
  neither — `GET` 404s and a client is expected to fall back to
  `cover_book_id`, served by `GET /api/books/{id}/thumbnail`.
- **An upload can succeed and change nothing about what `GET` returns.**
  Folder art always wins over an upload, and `DELETE` never touches folder
  art — it only removes the upload.
- **`POST` is `multipart/form-data`** with the part named `file`
  (`covers.py:118-153`, v1.9.1), FastAPI binding `file: UploadFile = File(...)`. It
  checks `file.content_type` against `image/png`, `image/jpeg`, `image/webp`,
  `image/gif`; caps at 10 MB (413); rejects an empty body; and runs
  `PIL.Image.verify()`, so a disguised file is a 400 even when the declared
  type is right. It replaces any existing upload and answers
  `{"cover_image": "<system-id><ext>"}`. `DELETE` answers `{"status": "ok"}`.
- **Books gained a custom cover in 1.10.1**, with no `GET` of its own:
  `POST`/`DELETE /api/books/{id}/cover` and `POST .../cover/from-source` (gm or
  admin), and `GET /api/books/{id}/thumbnail` serves the custom cover first,
  else the scan-generated thumbnail (`book_cover_path`,
  `services/books/covers.py:97-99`; `routers/books/core.py:543`, v1.10.1). The
  routes mirror the system ones — same types, 10 MB cap, 413 before 400 — but
  re-encode to WebP at most 900px wide (`COVER_MAX_WIDTH`, `covers.py:40`), and
  answer `{cover_image, has_custom_cover, cover_version, has_thumbnail}` for
  all three, including the delete (`routers/books/covers.py:27-35`). The delete
  succeeds with no custom cover set. A rescan never replaces the cover. Each
  write rewrites a `.cover.jpg` sidecar the book already has, after the commit
  and never failing the request (`covers.py:37-47`, `:95`).
- **`has_thumbnail` on book reads is true for a custom cover too**
  (`bool(has_thumbnail or cover_image)`, `routers/books/core.py:132,230`,
  v1.10.1), so it stays the test for whether `books thumbnail` will 404.
- **A book in a system hidden from the reader hides the system's folders too.**
  `books get` cuts the system and container folders out of `relative_path`,
  for the book and each variant, and `books list` sends `game_system_id: ""`
  for it (`services/systems.py:60-89`, `routers/books/core.py:122-141,216`,
  v1.10.2).

### Cover from-source

- **`POST /api/systems/{id}/cover/from-source` accepts `map`, `token`, `book`
  or `audio`; `campaign_file` is rejected by the route's own request schema,
  not by a downstream campaign lookup.** `SystemCoverSourceIn.known_source`
  builds its allowed set as every `services.image_source.SOURCE_TYPES` entry
  except `campaign_file` and raises on anything else
  (`routers/systems/_schemas.py:352-360`, v1.10.0), so sending `campaign_file` here is
  a 422 validation error, never a 400 — the wider `SOURCE_TYPES` tuple in
  `services/image_source.py:33` includes it only for the callers (the banner)
  that do have a campaign in context. Verified live: `campaign_file` answered
  422 with `"source_type must be one of map, token, book, audio"`.
- The bytes are copied in exactly as an upload does, so folder cover art still
  takes precedence (`routers/systems/covers.py:156-181`, v1.9.1).

## System shelf

Read from `backend/routers/systems/books.py` at tag `v1.8.0` and verified against
the 1.8.0 stack; re-read at `v1.11.0`. Backs `systems books list`, `folder-counts` and `facets`.

- **Three routes share one filter set**, `book_browse_params` (`books.py:77-129`):
  `q`, `tags`, `favorites`, `added_since`, `explicit`, `genre`, `product_code`,
  `category`, `folder`, `sort`, `order`. `/books` adds `limit` (1–500, default
  100) and `offset` (`:430-431`); `/book-facets` takes none.
- **Everything starts from the visible shelf** (`ShelfBrowser.base`, `:153-160`):
  the system's books with variants hidden, explicit books dropped for an account
  without explicit permission, access control applied. The system itself 404s
  when hidden (`services/systems.py:92-99`). As of 1.11.0 the shelf includes
  books linked onto it from another system (`:157`, issue #446), so every
  route below, facets included, counts them.
- **`folder` needs `category`** — a 400 otherwise (`:116`). It is the subfolder
  below the category directory, `""` for the category's own. A linked book has
  no folder on this shelf, so `folder=""` matches it as well (`:246-251`).
- **`tags` matches the book's own tags only** (`folder_tags=False`, `:232`),
  unlike the media lists, where a folder's tags count for everything beneath it.
- **`genre` is exact and case-insensitive, `product_code` a prefix**; both take
  `__grim:none__` / `__grim:any__` (`:166-198`).
- **Bare `q` text matches title, filename or product code**
  (`services/book_search.py:151-164`, v1.11.0); field prefixes are the book search
  fields (`services/search_query.py:86-102`), `text:` ignored.
- **`/book-groups` rows are directories, counted directly** (`:300-355`):
  `{category, path, dir, count, first}`. Live on `Das Schwarze Auge 5 DE`:
  `core`/`""` = 2, `core`/`errata` = 1. `first` is the active sort's value for
  the folder's first book, null under `title`, so `sort`/`order` change this
  response. Two directories can share a `(category, path)`. As of 1.11.0
  linked books add one row per category with `path` and `dir` both `""`
  (`:325-334`, `:349-351`), which can share `(category, "")` with the
  category's own directory.
- **`/book-facets` ignores every filter** (`:374-420`): categories, genres,
  upper-cased leading-letter product-code prefixes and tags, over the whole
  visible shelf.

## Book links

Read from `backend/routers/books/links.py` and `services/book_links.py` at tag
`v1.11.0`; `category` at `v1.12.1`. Backs `books links list|add|update|remove`.

- **A link shows a book on a second system's shelf**; it never changes who may
  open it. All three routes answer the book's other systems, sorted by name
  (`links.py:20-67`, `book_links.py:118-133`). `add` and `remove` need gm or
  admin; `list` is open, and 404s an explicit book the caller may not see.
- **`add` is idempotent** and 400s on: a book that is a version (`"Link the
  main version of this book instead"`, `links.py:41-43`), the book's own system,
  and a role-playing book onto a wargame system or the reverse
  (`book_links.py:144-148`).
- **`remove` 404s** with `"The book is not linked to that system"` when no such
  link exists (`links.py:65`).
- **A link can file the book under its own category on that shelf**, as of
  1.12.1 (issue #1062). `add` takes an optional `category`; `PATCH
  /api/books/{id}/systems/{system_id}` (`update`) requires one, and null or
  blank puts the book back under its own (`_book_link_schemas.py:54-71`,
  v1.12.1). It is trimmed, at most 100 characters and held to a book
  category's name rules (`:13`, `:34-51`). The book's own category and file
  are untouched; `update` 404s an unlinked system (`links.py:53-68`). Adding
  an existing link leaves it, category included (`book_links.py:198-204`).
  Every response row carries `category`, null for the book's own.
- **Lists leave out systems hidden from the caller**, and the book's own system
  (`book_links.py:118-133`).

## Folder access rules

Read from `backend/routers/settings/folder_access.py` and
`services/folder_access.py` at tag `v1.11.0`. Backs `files folder access`.

- **The path must be a folder inside `books/` or an armory folder**, not the
  collection itself (`folder_access.py:47-60`); anything else is a 400.
- **`set` 404s on a missing folder and replaces any existing level**; the
  stored path takes the folder's on-disk spelling, so the echoed `path` may
  differ in case from the request (`routers/settings/folder_access.py:116-149`).
  Levels are `gm` and `admin`.
- **`set` demotes campaign shares** of the books it covers to GM-only and league
  shares to organiser-only, except books with an explicit open level; `remove`
  does not restore them (`_demote_campaign_shares`, `:66-104`, `:152-166`). `remove` 404s when the folder has no rule.
- **A book resolves to the stricter** of the folder's level and what its
  system or category gives it; only the book's own level overrides
  (`routers/settings/__init__.py:53-63`).
- **Each rule is `{path, level, exists, books}`**: `books` counts books beneath
  it, `exists` is false once the folder is gone or spelled differently
  (`:48-63`). `list` is sorted by path and wrapped in `{"rules": [...]}`.

## Book folders

Measured against `hunterreadca/grimoire:1.6.0` — the 1.6.0 RC, not the v1.5.6 the
rest of this file describes. Every claim below was observed against that build;
source citations name the shipped backend inside the container. Backs
`systems books folders list|set|delete`.

- **A book folder is a second tagging layer, addressed by path rather than by
  id.** Its path takes the form `{system_id}/{category}/{subfolder…}`; the model
  has three columns, `id`, `path`, `tags` (`backend/models/library.py:281-288`, v1.10.0).
  Tagging one folder covers every book at or below that path, resolved on read by
  `_book_folder_ancestor_paths` (`backend/services/tag_service/_paths.py:81`, v1.9.1). A book
  directly in the category directory (no subfolder) belongs to no folder.
- **The verbs.** `GET` returns `{"folders": [{"path", "tags"}]}` and needs any
  non-guest — the route is `require_not_guest` as of 1.8.0
  (`routers/systems/__init__.py:114`), so it carries no role tag. `PATCH` takes `{"path", "tags"}` and echoes the same shape;
  `DELETE` takes the path as a **query** parameter, not a body, and returns
  `{"status": "deleted"}`. Both writes depend on `require_gm_or_admin`
  (`backend/routers/systems/core.py:387`, `:404`, v1.10.0).
- **A `BookFolder` row exists only once a path has been tagged.**
  `upsert_folder_tags` (`tag_service/_folders.py:62`, v1.9.1) is the only site that inserts one;
  the scanner and indexer never do. Measured: `core/errata` existed on disk with
  a book in it and `GET` returned `{"folders": []}` until a `PATCH` created the
  row. So `list` reports what has been tagged, never what is on disk.
- **The path must belong to the system in the URL.** `_require_owned_folder_path`
  (`core.py:354`, v1.10.0) 404s an unknown system and 400s a path that is not prefixed
  with the system's id or has fewer than three segments. Measured: writing
  `wrong/core/x` returned `400 {"detail": "path must be
  '{system_id}/{category}/{subfolder...}' for this system"}`. v1.5.6 ignored the
  URL's `system_id` on the write, so any system's folder was writable through any
  system's URL; that is no longer true.
- **`PATCH` replaces the tag list**, unlike `books batch-tag` /
  `systems batch-tag`, which are additive. Measured: `["second"]` over
  `["Errata Fixture"]` left only `second`.
- **An empty `tags` clears the folder but keeps the row.** Measured: after
  `{"tags": []}` the folder still appeared in `GET` with an empty list. Removing
  the row is what `DELETE` is for.
- **`DELETE` removes the row and is not idempotent.** Measured:
  `{"status": "deleted"}`, then the folder gone from `GET`, then
  `404 {"detail": "Book folder not found"}` on the same path. Any repeatable
  check must create before it deletes.
- **Read and write return tags differently.** `GET` resolves stored internal keys
  to display casing via `folder_display_tags` (`tag_service/_folders.py:81`, v1.9.1); `PATCH`
  echoes the internal keys straight from `upsert_folder_tags`. Measured:
  `PATCH ["Errata Fixture"]` echoed `["errata fixture"]` and `GET` returned
  `["Errata Fixture"]`. A round trip does not match byte-for-byte.
- **The inheritance never reaches a book's own `tags`.** `tags_for_resource`
  (`tag_service/_resources.py:119`, v1.9.1) reads only the `ResourceTag` join
  table; folder inheritance is resolved separately by `folder_tag_counts`
  (`tag_service/_folder_scopes.py:270`, v1.9.1), which serves the tag catalogue. Measured: with the folder tagged `errata-fixture`,
  `GET /api/books/{id}` reported `"tags": []`. `systems books folders list` and the tag
  catalogue (`GET /api/tags`, `backend/routers/tags/core.py:36`, v1.9.1) are the only
  places the tags surface.
- **The subfolder depth is derived per system and handles nested containers.**
  `system_category_depth` (`tag_service/_paths.py:17`, v1.11.0) walks the whole container chain
  for `2 + <ancestor count>`, plus one for a container's own books, which sit
  in its `shared-library/` as of 1.11.0 (`:26-37`); `system_category_depths` (`:50`) returns every
  system's depth in one query for the bulk resolvers, and both stop on a cycle.
  Measured on a **container child**: with `{system}/core/errata` tagged
  `errata-fixture`, `GET /api/tags/errata-fixture/items` listed the folder under
  `folders` with `path` `errata` — a one-segment display path; on 1.8.0 its
  `key` is the full `{system}/core/errata` — and `GET /api/tags` counted the
  book (`category: "book"`, `count: 1`). v1.5.6's
  hardcoded `parts[3:-1]` disagreed with the frontend by one segment here, so no
  path was correct for both readers
  ([hunter-read/grimoire#357](https://github.com/hunter-read/grimoire/issues/357),
  fixed).

## Cleanup of missing files

Verified against v1.5.6 by reading `backend/routers/maintenance/`, backing
`library cleanup-missing`. As of 1.10.0 the work lives in
`backend/services/library_cleanup.py`; cites below are to that file at v1.10.0.

- **An absent path deletes; a hung one does not.** `_path_exists`
  (`library_cleanup.py:24-41`) runs `os.path.exists` on a daemon thread with a
  5-second join and **returns True if the thread is still alive**, so a stalled
  mount is treated as present and skipped. A directory that is simply gone
  returns False promptly and every row beneath it is removed. The asymmetry is
  deliberate and is the difference between a storage hiccup and data loss.
- **An unmounted library root is refused**, as of 1.9.2. `library_root_unavailable`
  (`:77-88`) is true when `LIBRARY_PATH` is missing, not a
  directory, or empty while the database still holds library rows; the cleanup
  then answers 409 unless `force=true` (`routers/maintenance/core.py:42-45`).
  Only the root is checked, so a missing
  subfolder still reads as deleted. `GET /cleanup-missing/preview` reports the
  same flag with per-collection `missing` and `total` counts, deleting nothing
  (`preview_cleanup`, `:106-117`).
- **It commits every 200 rows**, as of 1.10.0 (`_REMOVE_BATCH = 200`, `:21`;
  `_remove_missing`, `:120-149`), and per pruned system (`:226`), so a failure
  part-way through leaves earlier batches applied; the handler's `except` rolls
  back only the uncommitted remainder (`routers/maintenance/core.py:53-55`). The
  docstring at `:123-127` gives the reason: releasing the write lock between
  batches so a concurrent scanner session is not blocked, without paying a
  full `book_search` scan per book (upstream #748).
- **A book takes its references with it** (`flush`, `:132-136`):
  `purge_many_references` drops the batch's indexed page text, bookmarks,
  favorites, tag links, campaign resource links and, as of 1.11.0, league
  resources and their shares, then the books go
  (`services/library_fs/references.py:100-161`, v1.11.0). The page text now
  lives in `book_pages`, whose delete trigger clears the `book_search` FTS rows
  (`purge_search_rows`, `references.py:74-85`). Bookmarks are user data and a rescan
  does not restore them, nor any hand-entered metadata. A missing map's
  campaign map pages keep pointing at it and show the missing-map placeholder:
  the copy taken on a `files delete` (see "Files") needs the file, which is
  already gone (`references.py:113-119`).
- **Container folders are protected from the orphan sweep.**
  `_prune_orphaned_systems` (`:152`) keeps a system alive if it has
  books — as of 1.11.0 counting books linked onto its shelf, not only its own
  (`book_links.on_shelf`, `library_cleanup.py:197-205`, v1.11.0) — a campaign
  references it, **or it has a surviving child** — the last
  rule phrased over `parent_id` rather than `container_kind`, so container kinds
  added later are covered without changing the function. Without it a container
  (which holds no books of its own) read as an orphan and the
  `GameSystem.children` `delete-orphan` cascade took its editions and their
  books: upstream issue #309, fixed by the release this CLI targets. Systems are
  walked deepest-first so a container emptied earlier in the same pass is still
  collected.
- **Orphaned book covers go too**, as of 1.10.1: custom covers whose book is
  gone are pruned last (`prune_orphan_covers`, `library_cleanup.py:389-391`,
  v1.10.1). The response has no count for them.
- **A running scan is a 409**, not a queue: `"A library scan is already running;
  retry after it completes."` (`routers/maintenance/core.py:17-25`, v1.10.0). A stale scan status does not
  count — see "Content and rescan". `library scan-status` reports the state it
  refers to.
- **Live, against the seeded fixture stack:** two consecutive calls each
  answered `{"removed": {"books": 0, "maps": 0, "tokens": 0, "audio": 0,
  "systems": 0}}` with exit 0. The destructive path is not exercised there —
  every fixture file is present — so the removal counts are unverified live.

## Library statistics

- `GET /api/stats` carries two size fields that are not the same number:
  `total_size_mb` is books only, while `library_size_mb` adds maps, tokens,
  audio and models (`routers/library/_schemas.py:88-90`, `core.py:173-177`,
  v1.10.0). Both scope the book portion to what the caller may see, so a
  restricted book's bytes stay out of either total.
- **`armory_books`**, as of 1.11.0, counts the wargame books and is included
  in `books`, not added to it; it takes the same caller scope. As of 1.11.1 it
  is a copy of `wargame_books`, beside `ttrpg_books`
  (`routers/library/_schemas.py:84-90`, `core.py:204-215`, v1.12.0).
- **`maps`, `tokens` and `audio` take the caller's scope too**, as of 1.12.0:
  rows read from a book shelf (see "Gallery items from book folders") count
  only where the shelf is visible (`_shelved`, `routers/library/core.py:154-156`,
  `:218-221`, v1.12.0). The `*_variants` counts and the `*_size_mb` figures for
  those collections are not narrowed (`:222-245`).
- **Guests are refused**, as of 1.8.0: the route depends on `require_not_guest`
  (`routers/library/core.py:135`, v1.9.1), since the counts describe the whole library.

## First-run users

- Grimoire seeds users from `{DATA_PATH}/users.json` at startup
  (`backend/seed_users.py`): a JSON array of `{username, password, role}` with
  roles `admin|gm|player`, plaintext or a `$bcrypt-sha256$` hash. It then
  writes `users.json.imported`, every password replaced by its hash, and
  deletes `users.json` (`seed_users.py:117-120`, v1.9.1).
- **A plaintext password must pass the new-password rules**: at least
  `PASSWORD_MIN_LENGTH` characters (default 12, env-overridable) and not a
  common password (`config/env.py:713`, `:732`, `passwords.py:53-59`, v1.10.0). A hash skips
  the check (`seed_users.py:123-127`). A failing entry is skipped; if no admin
  entry passes, the whole seed is skipped and `users.json` stays in place
  (`seed_users.py:62-74`). `docker/users.json.example` therefore ships hashes;
  the logins are still `admin/admin`, `gm/gm`, `player/player`.
- That delete is unguarded and the startup call has no `except` around it
  (`backend/main.py:283-287`, v1.10.0), so the file must sit **inside** a
  mounted directory — bind-mounting it as a single file makes the delete fail
  and the container will not start.
- `POST /api/auth/setup` also exists and creates the first admin, failing once any
  user exists. The local stack uses the `users.json` path instead, so no bootstrap
  branch is needed in scripts.

## Controlled vocabularies

Read from `backend/routers/lookups/` at tag `v1.7.1`; route roles re-read at
`v1.8.0`.

- **Systems and books store the vocabulary `name`, not the `id`.** Every usage
  count in `_helpers.py` matches on `name`, case-insensitively and with
  surrounding whitespace stripped (`_matches`). The `id` a lookup read returns
  addresses the vocabulary entry itself, which only `DELETE` needs.
- **No write path validates a value against a vocabulary.**
  `services/bulk_service.py:apply_updates` is a blind `setattr` loop over the
  payload; no lookup table is consulted by `PATCH /api/systems/{id}`,
  `PATCH /api/books/{id}` or either `bulk` endpoint. An unmatched string is
  stored as written, and merely stops matching `?genre=` and the server's own
  usage counts. The five lists are conventions to agree with, not enforced sets.
- **`parent-systems` ships empty.** `migrations/_frozen/lookup_defaults.py`
  (moved from `models/` in 1.10.0) seeds genres, system families, licenses and
  dice materials, but `DEFAULT_PARENT_SYSTEMS` is `()` (`:80`, v1.10.0). A container child's `parent_system` is folder-derived, so values in use
  and values in the vocabulary diverge freely.
- **All five reads are `require_not_guest`**, as of 1.8.0
  (`routers/lookups/__init__.py:51`, `:73`, `:95`, `:117`, `:139`): any
  non-guest. Only the `POST` and `DELETE` on each path are `require_admin`
  (`routers/lookups/core.py`).
- **A `DELETE` strips nothing.** It removes the vocabulary row only; every system
  and book carrying that name keeps it, because the value is a string rather than
  a foreign key. The response field is named `removed_usage` but reports the
  count that *would* have blocked the delete. Deleting a genre cascades to its
  child genres. Verified live against 1.7.1: a forced `licenses delete` against a
  value one system carried returned `{"status":"ok","removed_usage":1}`, matching
  the `usage_count` the unforced attempt's 409 had reported, and the system kept
  the license string afterward.

### Vocabulary writes

- Built-in entries are deletable and not restorable — read from source, not
  verified live: `create` always returns `is_default: false`, so there is no
  way to construct an entry with `is_default: true` to delete and confirm
  against. No delete handler checks `is_default`, and the defaults are seeded
  by one-time migrations (`migrations/versions/0004_expand_metadata.py`,
  `0006_parent_system_licenses.py`) rather than re-seeded on boot.
- `create` matches an existing name case-insensitively (`ilike`) and 409s;
  `genres create` 404s on an unknown `parent_id`, and as of 1.12.0 reads
  `""` as no parent (`routers/lookups/core.py:60-64`, v1.12.0); `dice-materials create`
  coalesces a blank or omitted `group` to `"Custom"` (`core.py:278`).
- Usage is counted by name, case-insensitively. Genres and licenses count
  systems and books; system-families, parent-systems and dice-materials count
  systems only — `Book` has no `system_family`, `parent_system` or
  `dice_materials` column (`routers/lookups/_helpers.py:74-127`).

## Backups

Read from `backend/routers/backups/core.py` and
`backend/services/backup/_config.py` at tag `v1.6.1`; the router and service are
byte-identical to `v1.6.0`.

- **There is no restore endpoint, and no upload.** The six endpoints are list,
  create, settings read/write, delete and download. An archive can be taken and
  fetched; putting one back is out of band.
- **`POST /api/backups` snapshots the database under a read lock**, so writes are
  held off for its duration, and answers **409** when a backup is already in
  flight (`RuntimeError` → `HTTPException(409)`). An `OSError` becomes a 500.
  As of 1.12.0 a file that fails partway into the archive raises
  `IncompleteCopyError`, a `RuntimeError`, so it is a 409 too and the archive
  is discarded; a file that cannot be opened is still skipped
  (`services/backup/_archive.py:97-104`, `_os_cache.py:41`, v1.12.0;
  `routers/backups/core.py:57-59`).
- **The archive does not contain the library.** It holds the database plus
  `campaign_uploads`, `system_covers`, `audio_covers`, `branding` (as of 1.9.0),
  as of 1.9.1 `character_portraits` and `character_images`, as of 1.10.1
  `book_covers` and as of 1.11.0 `army_rosters` (`services/backup/_archive.py:41-50`, v1.12.0), and its own manifest names the excludes:
  `library (mounted read-only; back it up separately)`, `thumbnails` and
  `page_cache`, the last two regenerating on demand. So a backup taken before a
  destructive file operation protects the catalogue, not the files.
- **On PostgreSQL the archive holds no database**, as of 1.11.0: the snapshot
  runs only on SQLite, the manifest's `contents.database` is `null` and its
  excludes name the database (`_archive.py:148-185`, v1.12.0). `GET /api/backups`
  reports it as `includes_database: false` (`routers/backups/core.py:42`).
- **`PUT /api/backups/settings` refuses API keys**, as of 1.11.0: the route is
  marked `api_keys.EXCLUDED` (`routers/backups/__init__.py:44-45`, v1.11.0), so
  under `login --api-key-stdin` it is a 403 `"API keys cannot be used for this
  endpoint"` (`api_keys.py:452`) whatever the key's permissions. The coverage
  table's Key column shows it as `—`.
- **`DELETE` answers 204** with no body, and is irreversible.
- **`PUT /api/backups/settings` is a partial patch despite the method.** Every
  `BackupSettingsPatch` field is optional and omitted ones are left alone. It
  returns the full effective settings rather than `{"status": "ok"}`.
- **`backup_schedule_hour`, `_minute`, `_weekday` and both retentions are
  silently clamped**, not refused: `max(0, min(23, hour))`, `min(59, minute)`,
  `min(6, weekday)`, `max(0, …)`. The response is 200 and reports the clamped
  value, so a caller who does not read it back cannot tell.
- **Four fields are env-lockable** — `backup_schedule`,
  `backup_retention_count`, `backup_retention_gb`, `backup_dir` — and writing a
  locked one is a **400**. The clamped numeric fields are *not* lockable, and
  both retentions are in both sets: they clamp *and* lock.
- **`backup_schedule` is a closed set**: `off`, `hourly`, `daily`, `weekly`.
- **`weekday` is 0=Mon … 6=Sun.**
- **`backup_dir: ""` resets to `DATA_PATH/backups`**, and a non-empty path is
  checked for existence and writability at save time rather than at the next
  scheduled run.
- **`GET /api/backups` reports `directory` and `total_bytes`** alongside the
  rows, and each row's `version` is `"unknown"` when the archive's manifest is
  unreadable — which is what makes a cross-version restore detectable.

## Files

Read from `backend/routers/files/core.py` and `backend/services/library_fs/` at
tag `v1.7.0`; the upload conflict policy re-read at `v1.8.0`.

- **Every write here needs the library mounted read-write.** Grimoire probes
  writability up front with `os.access` (`services/library_fs/paths.py`'s
  `assert_writable`) and answers **409**; each write module also catches `EROFS`
  as a backstop, so an unwritable mount is refused either way. The mount is the
  only thing gating the whole API.
- **`POST /api/files/delete` is *soft* by default and handles folders.**
  `delete_files: false` removes the index entries at or beneath the path —
  `_records_under` matches by path prefix — and leaves every file alone, so the
  next rescan re-adds whatever is still on disk. It skips the writability probe,
  so it works on a read-only library. The library root and the collection folders
  are refused either way. `confirm_name` is read only on the hard path;
  `unindex_path` ignores it.
- **A soft delete also prunes the `GameSystem` row**, as of 1.6.2
  (`deletes.py::_unindex_system_row`) — `_records_under` knows only path-keyed
  file rows, so unindexing a system folder used to forget its books and leave the
  shelf itself standing. The row goes only when it has no books and no child
  systems left, and never when it carries a custom name, a description, a cover,
  or a campaign reference. It is counted in `records`.
- **A hard delete of a system folder drops the row too**, as of 1.9.1, custom
  name, description or cover notwithstanding — only a campaign reference keeps
  it (`deletes.py:371`, `:472`, `:481`, v1.10.0). A container's child system counts as a
  system folder (`folders.py:130-158`, v1.9.1).
- **A path segment over 255 bytes is a 400**, as of 1.9.1
  (`library_fs/paths.py:27`, v1.9.1).
- **Grimoire reads through symbolic links and never writes through one**, as
  of 1.12.0 (upstream #978). A path is resolved with its links followed, so a
  link to a folder outside the library is no longer a 403 "escapes the library
  root"; only a `..` that climbs out still is (`safe_join`,
  `library_fs/paths.py:48-121`, v1.12.0). Any write at or under a link — move,
  rename, hard delete, upload, replace, folder create, scaffold, markers — is a
  **409** `read_only` naming the link (`assert_not_linked`, `paths.py:274-292`,
  called from `assert_writable`, `:257`; `"read_only": 409`,
  `routers/files/core.py:59`), and move, rename and hard delete also refuse a
  folder that holds a link anywhere inside (`assert_holds_no_link`,
  `paths.py:295-311`; `moves.py:595-596`, `:807-808`, `deletes.py:294-295`).
  A soft delete is unaffected. A link counts as content: the folder contents
  check answers `has_content: true` for a folder holding one
  (`deletes.py:456-459`; `routers/files/core.py:467`). `browse` marks
  such rows `linked`, gives a link's own row `link_target` and `broken_link`,
  and reports `writable: false` inside a linked folder
  (`routers/files/core.py:125`, `:229`, `:255-276`; `_schemas.py:59-76`). A
  broken link to a folder lists as a file.
- **`DELETE /api/files/folder` is deliberately not implemented in the CLI.** It
  calls the same `fs.delete_path` with the same arguments as
  `POST /api/files/delete` does under `delete_files: true`, and carries no
  folder-only guard — `delete_path` deletes a plain file just as happily. So it
  offers nothing `files delete --delete-files` does not, while being reachable
  *without* naming the destructive flag. The `files folder` group description
  says where deletion lives instead. Do not add a command for it on a
  coverage-gap sweep.
- **A hard delete is not a trash move.** The file is deleted outright, and its
  index entry goes with its tags, favorites, bookmarks, progress and campaign
  links.
- **Deleting a map leaves each campaign using it a copy**, as of 1.11.0, soft
  or hard, a file or a folder holding maps (`keep_campaign_copies`,
  `services/campaigns/map_copies.py:268-301`, v1.12.0; called from
  `purge_many_references`, `library_fs/references.py:113-119`, and, before the
  unlink, `_delete_file`, `deletes.py:322`). The copy becomes a campaign upload;
  the campaign's map pages are repointed at it with their pins, `[[map:<id>]]`
  embeds become `[[image:<file id>]]`, and the map's resource link is swapped
  for a file resource with the same visibility, shares and category
  (`_copy_into`, `:214-260`). A copy that campaign upload settings refuse
  (`uploads_disabled`, `too_large`), a map that is not an image (`not_image`),
  or a file already gone (`file_missing`) gets no copy: the map pages keep
  pointing at the deleted map and show the missing-map placeholder (`_plan`,
  `:135-180`). A rescan re-adds a soft-deleted map as a new record and does
  not undo the repointing. `GET /api/files/campaign-map-copies?path=` (admin)
  answers the same plan in advance, per campaign and outcome, deleting
  nothing (`routers/files/core.py:471-497`, v1.12.0). `outcome` is `copy`, or
  why not: `too_large`, `uploads_disabled`, `not_image`, `file_missing`
  (`routers/files/_schemas.py:197-213`). As of 1.12.0 `too_large` also counts
  the campaign's token-editor source art against its total
  (`campaign_upload_bytes`, `services/campaigns/upload_quota.py:59-66`).
- **Folder access rules follow the tree too**, as of 1.11.0: a move or rename
  relinks them onto the new path (`folder_access.relink_rules`,
  `library_fs/moves.py:735`, v1.12.0) and a directory delete purges them
  (`deletes.py:361`).
- **A move into a system folder no scan has registered keeps a book's system
  and game type**, as of 1.11.0 (`_relink`, `moves.py:397-411`, v1.12.0):
  both change only when the destination resolves to a known system, so a book
  moved from `books/` into a new `armory/` folder stays a role-playing book on
  its old shelf until a rescan re-homes it. `category` follows the destination,
  unless folder-name inference is off there: then the book keeps its category,
  except that a change of game type makes it uncategorized
  (`moves.py:460-469`, v1.12.1). A wargame book's factions — moved from or to the armory — are
  replaced by those its new folders name, created as the scanner would; with
  no registered wargame system there they are emptied (`_relink_factions`,
  `:436-451`).
- **428 `confirm_required`** guards a folder that still holds content, until
  `confirm_name` matches the folder's own name. An empty folder, or one holding
  only markers and empty descendants, needs no confirmation.
- **The `on_conflict` defaults differ by endpoint**, deliberately: `upload`
  defaults to `rename` (an upload is an explicit "add this"), `move` to `skip` (a
  bulk reorganisation should step over a collision and report it). `move` never
  overwrites — `_dest_for` has no overwrite branch
  (`services/library_fs/moves.py:408-427`, v1.10.0).
- **Both validate `on_conflict`, differently.** `move`'s schema carries
  `pattern="^(skip|rename)$"` and 422s on anything else
  (`routers/files/_schemas.py:93`, v1.10.0); `upload` checks against
  `rename|skip|replace` in the handler and answers **400** (`core.py:440`,
  `:470-474`).
- **`upload` with `on_conflict=replace` overwrites an indexed file in place.**
  As of 1.11.0 that is a book (under `books/` or `armory/`), map, token, audio
  file or model (`_REPLACEABLE`, `services/library_fs/uploads.py:42-49`,
  v1.12.0; `replace_upload`, `:151-208`; `replace_file`, `routers/files/replace.py:30-96`,
  v1.11.0); 1.10.x took books only. The target must be a file already indexed
  at that exact path; anything else — a missing file, a path in a collection
  that has no record there — is a **409** `conflict` whose detail names the
  noun (`"There is no indexed map named '…' there to replace"`,
  `uploads.py:194-196`, v1.12.0), so a typo cannot add a second copy. The record keeps
  its id and everything keyed by it (metadata, tags, bookmarks, favorites,
  campaign links). A book's hash, size, pages, cover and search text are
  rebuilt, the text indexing in the background on `GET /api/scan-status`
  (`_refresh_book`, `replace.py:99-136`); a media file's hash, size, thumbnail,
  a model's triangle count and a track's duration are re-read before the
  response (`_refresh_media`, `replace.py:139-161`). Any type is a **409** while
  a library scan or OCR run is in progress (`replace.py:59-64`); only a book is
  also a **409** `"This book is being re-indexed"` while that same book is, and a
  re-index of other books does not block it (`replace.py:68-77`). A
  `relative_dir` that does not exist is a **404** `not_found` rather than being
  created (`uploads.py:229-232`, v1.12.0). The response adds `record_id`,
  `record_type` (`book|map|token|audio|model`, new in 1.11.0) and
  `replaced: true`, which are `null`, `null` and `false` on the other policies
  (`routers/files/_schemas.py:220-231`, v1.12.0).
- **`upload` is one file per request by design**, so a large import that fails
  partway can report and retry precisely. 8 GiB cap → **413**. The file lands
  under a temporary name and is renamed into place only once fully written.
- **`browse` is DB-aware and bounded.** An entry carrying `record_id` is in the
  catalogue; one without is present on disk but not indexed — which is how "did
  my upload land *and* index?" is answerable at all. `limit` is silently clamped
  to `max(1, min(limit, 2000))`
  and `total`/`truncated` report what was withheld. `child_count` per folder row
  stops at 1000. Each row also carries `accepts_container_kind` and
  `accepts_frames_marker`, and the response carries the same pair about a *new
  child* as `children_accept_container_kind` / `children_accept_frames_marker` —
  computed server-side so the nesting rules stay with the scanner rather than
  being re-derived by a caller.
- **Container kinds** are `parent`, `one-page`, `agnostic`, `family`,
  `publisher`, `generic`. **`one-page` and `agnostic` are singletons** — only one
  of each may exist, recognised only at the top level of `books/`, and `browse`
  reports `singletons_taken` as `{kind: path}`. As of 1.11.0 the armory takes
  the other four but refuses these two with a 400 `invalid`
  (`_assert_kind_fits_collection`, `library_fs/folders.py:215-229`, v1.12.0).
- **A folder marker is refused where it would be inert**, as of 1.7.0
  (`library_fs/folders.py`'s `accepts_container_kind` / `accepts_frames_marker`).
  A container kind says "my children are game systems", which only the books
  scanner reads, so it is allowed only inside `books/` — or, as of 1.11.0,
  `armory/` (`in_book_section`, `library_fs/paths.py:155-157`; message at
  `folders.py:57-60`, v1.12.0) — at a depth reached through
  containers alone — one level deeper is a *system* folder, whose children are
  categories. A `shared-library` folder directly under a `parent`, `family`,
  `publisher` or `generic` container is refused too, as of 1.11.0: it is that
  container's own shelf of books, never a system (`folders.py:437-439`, v1.12.0;
  `SHARED_LIBRARY_FOLDER`, `indexer/constants.py:102-113`, v1.11.0). The frame marker is read only by the `token-frames` walk, so it is
  allowed anywhere under `tokens/` except `tokens/` itself, at any depth and with
  no precedence chain. Anything else is a 400 `invalid`. Both guards cover
  *setting* only: clearing is always allowed, so a marker written by hand in the
  wrong place stays removable through the API.
- **`frames_container` is a third marker, independent of the container kinds.**
  It declares that a token folder's images are token-editor frame art and says
  nothing about how the children relate, so it is reported and set separately
  from `container_kind` on `create`, `markers` and every `browse` row.
- **`scaffold` is idempotent**, creating Core, Supplements, Adventures, Character
  Sheets, Maps, Handouts, Homebrew, Starter Sets and Magazines (nine as of 1.9.0, `library_fs/constants.py:49`, v1.11.0), and reporting `created` and
  `existing`. As of 1.11.0 an `armory/` system gets the wargame set instead —
  Core, Factions, Rules Updates, Missions, Campaigns, Supplements
  (`WARGAME_SCAFFOLD_CATEGORY_FOLDERS`, `constants.py:66-73`; chosen at
  `folders.py:531`, v1.12.0).
- **`scaffold` takes a system folder, not a container.** As of 1.6.2 the guard is
  `is_category_host` rather than a depth test: under `books/` (or, as of 1.11.0,
  `armory/`, `folders.py:385-406`, v1.12.0), at least one level down, and not itself a
  container — a container's children *are* the system
  folders. Anything else is a 400 `invalid`. `browse` answers the same question
  per row and for the browsed folder, as `category_host`, so a caller need not
  re-derive it. The old depth test also mis-read a system nested under two
  containers, creating one category folder instead of eight (upstream #412/#413).
- **Folder-tag rows follow the tree, as of 1.7.1** (`library_fs/deletes.py`'s
  `_purge_folders`, `moves.py`'s `_relink_folders`, upstream #445). Deleting a
  directory now removes the folder-tag rows at and beneath it, and a move or
  rename carries them onto the new path with their descendants; a destination row
  that already exists absorbs the source's tags rather than colliding on the
  unique path. On 1.7.0 both left the row behind — tags silently stopped applying
  to everything inside, while the row lived on as a folder the tags view still
  listed for a directory that no longer existed. **A row for a path that was
  never on disk is unreachable on either version**: the purge runs only from the
  real-directory delete path, so a folder-tag write to a typo'd path is permanent.
  Book folders are deliberately exempt — a `BookFolder.path` is
  `{system_id}/{category}/…` rather than a disk path.
- **`DELETE /api/files/folder` carries a request body**, which is unusual for a
  DELETE and is what the generated builder expects.

## Maps

Read from `backend/routers/maps/core.py` and `_schemas.py` at tag `v1.7.0`, and
measured against the running 1.7.0 stack; the list parameters re-read at
`v1.8.0`.

- **`limit` defaults to 100000, which is also its ceiling**, as of 1.10.0:
  `Query(MAX_MEDIA_LIMIT, le=MAX_MEDIA_LIMIT)` (`maps/core.py:67`,
  `routers/_browse.py:26`, v1.10.0), so an unflagged `GET /api/maps` returns the
  whole library and anything above is a 422. `offset` is capped at
  1 000 000 000 (`MAX_OFFSET`, `_browse.py:22`, `maps/core.py:68`). `tokens`,
  `models` and `audio` declare the same. `books` is the outlier at
  `Query(100, le=500)`. The CLI supplies its own default of 100 here,
  which is the one place `maps list` holds an opinion the server does not.
- **The four media lists share one filter set and page in SQL**, as of 1.8.0.
  `maps`, `tokens`, `audio` and `models` all take `media_browse_params`
  (`routers/_browse.py:37-82`, v1.10.0) and page through `MediaBrowser.page`
  (`services/browse/media.py:221-226`), `folder` or not: `q`, `tags` (JSON
  groups), `favorites`, `added_since`, `folder`, `sort` and `order` (`asc` |
  `desc`, default `asc`). An unknown `sort` is a 422. `maps` adds `map_type`.
  A negative limit reaches SQLite as `LIMIT -1`, unlimited; the CLI refuses one
  with `OptionHelpers.Range(1)`.
- **`/groups` counts a folder's own items, not its subtree**, as of 1.8.0.
  `GET /api/{maps,tokens,audio,models}/groups` takes the list's parameters
  (maps also `map_type`) and returns `{total, groups: [{path, count}]}`
  (`services/browse/media.py:228-247`). `count` is the items directly in
  `path` — the fixture's `battlemaps` reads 2 though three maps sit beneath it —
  unlike `tags items`' `folders[].count`, which covers the subtree. `path` is
  collection-relative, `""` for the root, and only folders with a match appear.
  Groups come back in path order: `sort` and `order` are validated
  (`routers/_browse.py:72-73`, v1.10.0) but change nothing. Backs `<collection> folder-counts`.
- **`sort` defaults to `path`: folder, then `sort_name`** — the natural-sort
  key, not the raw filename (`media.py:192-195`, `:207-208`, v1.9.1). `name` is `sort_name` first,
  then folder. `size`, `added_at`, `title` and `duration` tie-break on
  `sort_name`; `added_at` puts undated rows last in either direction, and
  `title`/`duration` on a collection without that column fall back to the
  `name` order (`media.py:209-219`, v1.9.1). `title` reads an empty title as the
  filename.
- **`added_since` excludes undated rows**, and a naive value is compared as
  UTC (`media.py:158-162`, v1.9.1).
- **`q` matches `%`, `_` and `\` literally**, as of 1.11.0: free text, `title:`,
  `filename:`, `artist:`, `album:` and tag matches all go through `contains`
  (`services/browse/media.py:158-177`, v1.12.0; `tag_query.py`, v1.11.0;
  `services/sql_like.py`). Before, `%` and `_` were wildcards. As of 1.12.0
  only the first 64 field filters in `q` count, all fields together; the rest
  are dropped, not searched as text (`MAX_FILTER_TERMS`,
  `services/search_query.py:150`, `:290-295`, v1.12.0).
- **`folder` is exact and collection-relative.** It matches only items directly
  in that folder, prefixed with the collection's top-level directory as stored
  (`services/browse/paths.py:101-110`); `""` is the collection root and omitting
  it lists everything. Measured on 1.7.0: a map at `relative_path`
  `maps/battlemaps/Crossroads.png` reports `folder_path` `battlemaps`. So
  `folder=battlemaps` returns it and excludes `battlemaps/caves`, while
  `folder=maps/battlemaps` matches nothing and comes back `{"total": 0}` with no
  error. Always pass what `maps get` reports as `folder_path`, never
  `relative_path`. **As of 1.12.0 a leading collection name is stripped**, so
  `folder=maps/battlemaps` matches what `folder=battlemaps` does, and a path
  starting `books/` or `armory/` names a book shelf folder instead
  (`media_starts`, `services/browse/paths.py:184-200`, v1.12.0).
- **An own folder named like a shelf keeps its collection in front**, as of
  1.12.0. A first segment of `Books`, `Armory`, `Armoury` or the collection's
  own name (`maps/Maps/`) is reported as `maps/Armory/Keep` rather than
  `Armory/Keep` — in `folder_path`, `/groups` paths and folder-tag keys, and
  `--folder` must be sent that way (`own_gallery_key`,
  `services/browse/paths.py:152-169`, `:172-181`, v1.12.0). Migration `0081`
  re-keys existing folder-tag rows to match, models included
  (`migrations/versions/0081_book_folder_media.py:13-17`, `:39-44`). **`models get`
  was not updated**: it still derives `folder_path` by dropping the first
  segment (`routers/models/core.py:133-134`, v1.12.0), so for such a folder it
  disagrees with `/groups` and `--folder`, and its `folder_tags` reads empty.
  Maps, tokens and audio use `gallery_folder` (`routers/maps/core.py:73`,
  `tokens/core.py:139`, `audio/core.py:143`).
- **A grid override is cleared by sending `0`, and only the single PATCH
  honours it.** The validator normalises `0` to `None` (`round(v, 2) or None`),
  which `exclude_none=True` would swallow; `update_map` re-applies the clear
  from `model_fields_set`, and `bulk_update_maps` does not. A batch can set a
  grid, never clear one. Measured: `{"grid_px":0}` through `maps update` read
  back as null.
- **An explicit `null` is a silent no-op on the single PATCH.** `update_map`
  dumps with `exclude_none=True`, so `{"description": null}` answers
  `{"status": "ok"}` and changes nothing; `""` is what clears `description`,
  `map_type` or `grid_size`. The grid fields are the exception, re-applied from
  `model_fields_set` as above.
- **The bulk endpoints pass no `validate` hook, so only an unresolved id is a
  per-item error.** `bulk_update_maps` and `bulk_add_map_tags` call
  `bulk_service.run_bulk_update` / `run_bulk_add_tags` without one, and the only
  entry they can append to `errors` is `"Map not found"`. Anything a schema
  rejects — `grid_width`/`grid_height` outside 0-1000, `grid_px` outside 0-2000,
  a tag carrying `/` or `\` (`TAG_FORBIDDEN_CHARS`) — fails Pydantic on the
  envelope, so the request 422s and nothing is written. `books` differs: it
  passes `validate=_apply_access`, which is what makes skip-and-continue true
  there and not here.
- **`grid_warning` is advisory.** `PATCH /api/maps/{id}` answers `{"status",
  "grid_warning"}`, and the warning rides along when a saved override looks
  implausible for the map's pixel dimensions. The write succeeded regardless,
  so the CLI exits 0.
- **`GET /api/maps/{id}` carries two grids.** `grid` is what detection found,
  with its own `source`; `grid_width`/`grid_height`/`grid_px` are the stored
  override. All three null means detection is in charge.
- **Folder-tag inheritance does not reach `GET /api/maps/{id}`.** `get_map`
  resolves `folder_tags` from `MapFolder.filter_by(path=folder_path)` — an exact
  match — while `tags` and `search` bucket by `_ancestor_folder_paths`. Tagging
  `battlemaps` therefore shows up for a map under `battlemaps/caves` in those
  two and reads back as `folder_tags: []` on the map itself.
- **Folder tags read and write differently.** `GET /api/map-folders` resolves to
  display casing; the PATCH and the bulk echo the stored internal keys. Same
  asymmetry as `systems books folders`.
- **Every batch body caps at 1000 and none may be empty.** `items`, `ids`,
  `folders` and `tags` each carry `min_length=1`, so an empty batch is a 422
  rather than a no-op.
- **`map-folders` has no delete**, unlike `systems books folders`, and gains a
  bulk verb book folders have no counterpart for. `tag_service.upsert_folder_tags`
  inserts a row for any path string without checking the tree, so a typo'd path
  creates a row that nothing can ever remove.
- **`GET /api/maps/{id}/page/{n}` re-encodes a raster map as WebP, never
  upscaled.** `render_map_preview` shrinks it to `width` and keeps a narrower
  image at its own size (`services/media/maps.py:257-263`, v1.10.0), so on a
  small map `--width` changes nothing — verified live against a raster fixture
  map, page 1 with and without `--width` byte-identical. SVG streams as stored
  (`routers/maps/core.py:280-291`). Page 2 on an image map 400s with
  `"Image maps have only one page"`.
- **Map page and `vtt/image` answer 304 to a matching `If-None-Match`**, as of
  1.10.0: both send an `ETag` built from the file's content token, checked
  before anything renders (`routers/maps/core.py:262-265`, `:331-333`, v1.10.0).
- **`GET /api/maps/index` is the rail for the sorted list**, as of 1.11.0: one
  entry `{key, label, count, offset}` per run of items sharing a first letter
  (`sort=name`) or an added month (`sort=added_at`). Any other sort answers
  `[]` (`INDEXED_SORTS`, `services/browse/media.py:46`, `:296-353`, v1.12.0).
  Digits and punctuation share `#`; undated items form a last run with an empty
  label; `offset` is the entry's position in the list for the same filters. It
  takes the list's filters but not `limit`/`offset`. `models`, `tokens` and
  `audio` share the service and answer the same.

### Universal VTT routes

- `GET /api/maps/{id}/vtt/data` is JSON, not a download: it is registered with
  `response_model=VttDataResponse` and returns the grid resolution and
  wall/portal/light counts with the embedded image omitted
  (`routers/maps/__init__.py:206-217`, v1.9.1). Its sibling `vtt/image` serves the
  picture. Both 400 unless the map is a `.uvtt`/`.dd2vtt`.
- `GET /api/maps/{id}/export.uvtt` is a download whose payload is JSON: the
  handler returns a `Response` carrying the image as base64 WebP plus the grid
  and any authored geometry (`routers/maps/core.py:345-447`, v1.10.0). A raster map is
  the normal case — verified live, a plain PNG fixture map exported 200
  `application/octet-stream` with top-level keys `format`, `resolution`,
  `image`, `environment`, `lights`, `line_of_sight`, `objects_line_of_sight`,
  `portals`. It 400s for PDF, video and archive maps, and for a raster already
  linked to a Universal VTT sibling.

## Models

Read from `backend/routers/models/core.py` and `_schemas.py` at tag `v1.7.1`,
and measured against the running 1.7.1 stack; re-read at `v1.9.1`.

- **`is_supported` accepts true and false reversibly; only `null` is a
  one-way trip.** The column is tri-state — true, false, or null meaning "the
  scanner could not tell" — and `update_model` applies
  `model_dump(exclude_none=True)` with no `model_fields_set` re-application
  (`core.py:217`), so a sent `null` is dropped and the write answers
  `{"status": "ok"}` having changed nothing. Sending `true` or `false` writes
  normally in either direction, including back over the other value — nothing
  about the field itself is one-way. What cannot happen is returning to
  unknown once set: a model can leave null but never come back to it. Maps
  rescues a sent `0` deliberately (`maps/core.py:623-626`, v1.10.0); nothing here
  rescues a `null`. Measured: `null` after `true` read back as still
  presupported; `false` after `true`, and `true` after `false`, both read back
  changed.
- **Read and write disagree about the same fact.** `Model3DOut` exposes the
  derived pair `is_presupported` / `is_unsupported` (`_schemas.py:45-54, 70-71`),
  both false when unknown; the write path takes the single `is_supported`. The
  field a caller reads is never the field it writes.
- **`GET /api/models` takes the shared media filters**, as on maps
  (`core.py:35-46`), with `limit` capped like maps' (`core.py:36`, v1.10.0).
- **Explicit rows are filtered server-side per account** (`core.py:44-46`), and
  variants never reach the list (`services/browse/media.py:150`).
- **`bulk_update_models` passes no `validate` hook** (`core.py:222-234`), as on
  maps. Only `"Model not found"` reaches `errors`; a schema-invalid item 422s
  the whole batch with nothing written.
- **Supported/unsupported is inferred from the whole relative path — folder or
  filename.** `_detect_support` matches both regexes against the path with the
  filename included (`indexer/media.py:430-442`, v1.10.0), so `goblin_unsupported.stl`
  is detected in an untagged folder; the convention it targets is folder-level,
  `Goblins/Presupported/goblin_a.stl`. Unsupported is tried first, since
  "unsupported" contains "supported".
- **`.stl` is the only format that renders a thumbnail**
  (`indexer/models3d.py:67`); `serve_model_thumbnail` 404s on a miss rather than
  serving a placeholder (`core.py:205`).
- **Folder tags read and write differently**, as on maps: display casing on the
  read (`core.py:95`), stored internal keys echoed by the PATCH and the bulk
  (`core.py:106`, `core.py:256`). `model-folders` has no delete.

## Tokens and audio

Read from `backend/routers/tokens/` and `backend/routers/audio/` at tag
`v1.7.1`, and measured against the running 1.7.1 stack; re-read at `v1.9.1`. The `## Models` facts
about the missing `validate` hook, the dropped `null`, and folder-tag handling
hold unchanged on both; only the differences are recorded here.

- **`audio` has no `is_explicit` at all** — not on the row
  (`audio/core.py:31-53`, v1.10.0), not on `AudioUpdate` (`audio/_schemas.py:11-13`),
  and `list_audio` builds its browser with `hide_explicit=False`
  (`audio/core.py:65`). `tokens` does filter per account (`tokens/core.py:43-45`), as
  `books` and `models` do. A caller cannot hide an audio track from a player
  by marking it explicit, because there is nothing to mark.
- **`audio` carries six scan-derived fields no endpoint can write.**
  `duration`, `title`, `artist`, `album`, `track_number` and `disc_number` are
  read from the file at index time (`indexer/metadata.py:39-90`) and
  appear on the row (`audio/core.py:38-44`); `AudioUpdate` declares only
  `description` and `tags` (`audio/_schemas.py:11-13`). Measured on 1.7.1: a
  tagless WAV indexes with a real `duration` and empty strings for the other
  three. As of 1.9.0 the two numbers are null for no tag, and for a row from
  before 1.9.0 until the next scan reads them once; that read also fills a
  blank title, artist or album, never replacing one (`indexer/media.py:276-301`, v1.10.0).
  They drive `sort=track` (`services/browse/media.py:196-206`).
- **`GET /api/audio/{id}/artwork` resolves three sources, then 404s**
  (`audio/core.py:185-212`, v1.10.0): a cover set deliberately through the UI, then
  folder art, then art embedded in the file. `has_artwork` on the row says
  whether any exists. `has_cover` (`audio/core.py:48`) is true only for the
  first of the three.

### Audio covers

- `GET /api/audio/{id}/cover` serves only the deliberately-set cover and 404s
  when there is none, even on a track with folder or embedded art
  (`routers/audio/covers.py:154-170`). `GET /api/audio/{id}/artwork` is
  the one that resolves all three in order. The split is deliberate upstream: it
  is how an editor tells "a cover was set here" apart from "the folder happens
  to have one". `has_cover` is the read-side signal for whether a set cover
  exists — `audio get`/`audio list` carry it, no `cover` request needed.
- `DELETE /api/audio/{id}/cover` clears the set cover and then **recomputes**
  `has_artwork` from folder art and embedded art (`covers.py:133-151`). As
  observed live, this recompute does not always leave `has_artwork` true: on a
  fixture track with no folder or embedded art, it went `false` → `true` (after
  `from-source`) → `false` (after `delete`), tracking `has_cover` in lockstep.
  That's consistent with the recompute being able to keep `has_artwork` true on
  a track that does have folder or embedded art — this fixture didn't have any
  to exercise that path.
- `POST /api/audio/{id}/cover` checks `content_type` first, then the size
  ceiling, then decodes: an unsupported type is 400, an oversized file 413, an
  empty one 400 (`covers.py:96-114`).
- `AudioCoverSourceIn` excludes `campaign_file` from its allowed set exactly as
  `SystemCoverSourceIn` does (`routers/audio/_schemas.py:121-140`), so the two
  `from-source` verbs behave identically, 422 included.

### Gallery items from book folders

Read from `backend/services/media/` and the media routers at `v1.12.0`.

As of 1.12.0 the admin setting `book_folder_media_in_galleries` (default off,
env-lockable; `services/app_settings.py:76`, `routers/settings/_update.py:230-235`,
v1.12.0) reads maps, tokens and audio inside system folders under `books/` and
`armory/` into those galleries as well as the shelf (upstream #1008). No CLI
command sets it. With it on:

- **Such a row carries `source_system_id`** on `maps|tokens|audio get`, null for
  the collection's own files, and its `folder_path` is the whole shelf path,
  `books/D&D 5e/Maps` (`gallery_folder`, `services/browse/paths.py:222-231`;
  `routers/maps/core.py:185`, `tokens/core.py:161`, `audio/core.py:150`).
- **It answers to the shelf's access rules**, for every role but admin: the
  book's, when a book row holds the same file, else the system, category and
  folder rules it was read under (`services/media/book_folders.py:1-21`,
  `can_read`, `:136-140`). Hidden is a 404 on `get` and on every write —
  update, VTT authoring, audio cover (`services/media/access.py:41-47`,
  `assert_shelf_readable`, `:54-63`; `routers/maps/core.py:593`, `:661`,
  `tokens/core.py:251`, `audio/core.py:246`, `audio/covers.py:56`). In
  `batch-update` and `batch-tag` it is a not-found entry in `errors`, so exit 3
  (`shelf_scope`, `access.py:66-73`; `services/bulk_service.py:84-91`).
- **An explicit system or book hides it** from anyone with explicit content
  off, admins included: a 403 on `get` (`access.py:48-51`).
- **Every read narrows to what the caller can see**: lists, `/groups`,
  `/index` (`services/browse/media.py:192`), search
  (`routers/search/_helpers.py:370`), tags (`routers/tags/items.py:55-56`,
  `services/tag_service/_queries.py:52`), stats (see "Library statistics") and
  folder or tag archive downloads (`routers/downloads/_helpers.py:405`, `:558`).
- **Campaign links follow the shelf.** Adding one the caller cannot see is a
  404 on single add and skipped by bulk and `create`
  (`can_link_resource`, `routers/campaigns/_helpers.py:391-392`;
  `resources.py:161-162`, `:225-226`; `core.py:210-211`); one on a shelf that
  is not open is clamped to `gm` (`_helpers.py:364-367`); and `get` and
  `resources list` drop it for a viewer who cannot see it (`core.py:276`,
  `resources.py:146`).
- **A move carries the shelf.** A moved row takes the system and category of
  its new folder, or none outside `books/` and `armory/`
  (`_relink_source`, `services/library_fs/moves.py:418-434`); moving or
  deleting a book folder moves or purges the gallery folder-tag rows keyed
  under its path (`moves.py:740-746`, `deletes.py:364-373`).

## Search

Read from `backend/routers/search/core.py`, `backend/routers/search/_books.py`,
`backend/routers/search/_helpers.py` and the query parser at tag `v1.6.2`; the
limit behaviour was verified against the running 1.6.1 stack. 1.8.0 moved the
parser to `backend/services/search_query.py`, shared with the media lists'
`q`; 1.10.0 moved `_books.py` to `backend/services/book_search.py`.

`GET /api/search` is not full-text-only. As of 1.6.2 it returns six
independently-populated arrays — `results` (page text), `book_matches`, `maps`,
`tokens`, `audio`, `models` — and `total` counts every row across all of them,
so a book matching by title *and* by page text is counted twice.

- **A book row names its system only when the caller can see it**, as of
  1.10.0. In `results` and `book_matches` alike, `game_system` and
  `game_system_id` are `""` for a system hidden from the caller
  (`routers/search/core.py:104-113`, `services/book_search.py:245-246`, v1.11.0);
  1.9.2 named it regardless.
- **`system:` and `system_id` disagree on linked books**, as of 1.11.0.
  `system_id` scopes to the shelf, linked books included
  (`routers/search/core.py:76-85`, `services/book_search.py:191-193`, v1.11.0);
  `system:` matches `Book.game_system_id`, the home system only
  (`book_search.py:116`), and only among systems the caller can see
  (`:104-115`).
- **`q` is at most 500 characters**, else 422, and only the first 64 terms reach
  the full-text index; the rest are dropped silently (`MAX_QUERY_LENGTH`,
  `MAX_FTS_TERMS`, `services/search_query.py:145-146`, `:179`;
  `routers/search/core.py:33`, v1.12.0). A query the database still cannot run
  is a 400 `Search query is too complex` (`core.py:90-95`). As of 1.12.0 only
  the first 64 field filters count, all fields together; the rest are dropped,
  not searched as text (`MAX_FILTER_TERMS`, `search_query.py:150`, `:290-295`).
- **`%` and `_` match literally** in metadata filters and bare text as of
  1.11.0 (`services/sql_like.py`, v1.11.0); before, they were LIKE wildcards.
- **`limit` bounds `results` alone.** `book_matches` is capped at
  `TITLE_MATCH_LIMIT = 50` and each media set at a literal `.limit(50)`,
  neither reachable from the query string. There is no offset, so those five
  are a hard ceiling rather than a page.
- **`limit` is 1 to 200** (`Query(50, ge=1, le=200)`, `routers/search/core.py:33`,
  v1.10.2). Before 1.10.2 it had no lower bound and reached SQLite as a bare
  `LIMIT :limit`, so `-1` meant unlimited; the CLI guards both with
  `OptionHelpers.Range(1, 200)`.
- **Control characters in `q` are read as spaces** (`services/search_query.py:261-273`,
  v1.12.0); a NUL used to end the FTS5 query early.
- **An unrecognised `field:` prefix is not an error.** It falls through to
  free text and is searched literally, because a colon is ordinary
  punctuation in a title. `q=titel:dsa` answers 200 with every array empty
  and `fields: []`, which is the only way to tell a typo from a genuine miss.
  A recognised metadata filter suppresses the page-text search; `text:`
  forces it back.
- **`campaigns/resources/search` has no command, deliberately.** It is a
  resource picker: `q` is optional so it enumerates a whole type, and its cap
  is 20000 per type rather than 50. Every type it covers already enumerates
  through its own paginated `list` — `books`, `maps`, `tokens`, `audio` — and
  the media lists take the same search syntax through `--query`. Do not add a
  command for it on a coverage-gap sweep.

## Logs

Read from `backend/routers/logs/core.py` and `_schemas.py` at tag `v1.6.2`, and
measured against the running 1.6.2 stack.

- **An in-memory ring buffer of 20 000 entries**, with no disk history behind it.
  Anything older is gone.
- **DEBUG is always available regardless of `LOG_LEVEL`.** The env var governs
  console output; the handler feeding this buffer is installed at DEBUG. So the
  endpoint returns detail an operator cannot see in `docker logs`.
- **`level` is a minimum and hierarchical.** On a freshly booted stack: `debug`
  totalled 107, `info` 8, `error` 0.
- **A page is taken from the newest end and returned oldest-first.** With the
  eight `info` entries at seq `[1, 2, 7, 9, 10, 100, 102, 103]`, `limit=2` gave
  `[102, 103]`, `limit=2&offset=2` gave `[10, 100]`, and `limit=3&offset=5` gave
  `[1, 2, 7]`.
- **`offset` is ignored once `after_seq` is set** — `after_seq=100` and
  `after_seq=100&offset=2` returned the identical page.
- **`max_seq` tracks the whole buffer, not the filtered set.** `level=error`
  returned `entries: []` with `max_seq: 107`, so a poll filtered to a level that
  matches nothing still advances the cursor.
- **A poll truncates from the oldest end.** With `after_seq` set the handler
  returns `new[-limit:]` (`config/logs.py:168`, v1.10.0) — the *newest* `limit` of what is
  new, not the oldest. Measured: 96 entries arrived and a poll with `limit=3`
  returned seq `[1471, 1472, 1473]`, skipping 93 that advancing the cursor then
  loses for good. A caller catching up on a backlog must raise `limit`.
- **`total` counts what matches `level`**, not what the page holds.

## Duplicates

Read from `backend/routers/duplicates/__init__.py`, `core.py`, `detection.py`,
`_helpers.py`, `backend/models/variants.py`, `backend/services/variants.py` and
`backend/services/library_fs/deletes.py` at tag `v1.6.2`, and verified against
the running 1.6.2 stack.

- **`DELETE /items/{resource_type}/{item_id}` deletes the file by default.**
  `DeleteItemRequest.delete_file` is `True`, and an omitted body becomes
  `DeleteItemRequest()`, so a bodyless call removes the file. That is the inverse
  of `POST /api/files/delete`, which is soft by default — and deliberate:
  `delete_file: false` keeps the file, which the next library scan re-indexes,
  putting the duplicate back. The CLI requires the value rather than defaulting
  it either way.
- **What `delete` removes does not depend on the flag.** The row goes either way,
  and `purge_references` takes the `book_pages` page rows, bookmarks, favorites,
  tags, and campaign resource links with their shares; `_purge_derived` drops the
  thumbnail and page cache. `--delete-file` decides only whether the file leaves
  the disk, with its sidecars. `ENOENT` is tolerated, so a record whose file is
  already gone still deletes and reports `file_deleted: false`; `EROFS` is a 409
  with nothing committed.
- **`/link` validates per child, not per request.** `validate_kind` and every
  structural guard run inside the loop, so a bad id, a repeated id or an
  unaccepted kind lands in `errors` while the remaining children commit at
  HTTP 200 — the exit-3 contract. Capped at 20 children.
- **`mergeable_fields` never reaches the client.** `/compare` declares
  `response_model=CompareResult`, which omits it; the `CompareResponse` model
  that carries it is unused by the route. Verified: a compare response holds only
  `differences`, `items`, `page_count_min`, `resource_type` and
  `suggested_parent_id`. So nothing exposes the copyable set, and the only way to
  learn it is the 400 from `/merge-metadata`, which lists it.
- **`/dismiss` takes 2 to 500 `member_ids` and a `note` of at most 2000
  characters**, as of 1.12.0; past either is a 422. Every pair among the members
  is recorded (`MAX_DISMISS_MEMBERS`, `routers/duplicates/_schemas.py:281-289`,
  v1.12.0).
- **`/unlink` with neither `ids` nor `parent_id` is a silent no-op**, answering
  `200 {"unlinked": []}`. `parent_id` wins when both are given.
- **`variant_label` is trimmed to 120 characters silently**
  (`services/variants.py:261`, v1.9.1), on both `/link` and `/promote`.
- **A main version can describe itself**, as of 1.9.0 (upstream #556). Its own
  `variant_kind`/`variant_label` name it in the picker; both empty means "Main
  version". `/link` sets them from `parent_kind`/`parent_label` only when at
  least one child linked, an omitted one leaving the stored value
  (`routers/duplicates/core.py:78-90`, v1.9.1); a bad kind lands in `errors`. `/promote`
  no longer clears the promoted copy's kind and label
  (`services/variants.py:392-394`, v1.9.1). Detail responses carry the main's as
  `variant_main_kind`/`variant_main_label`/`variant_main_filename`. The
  standalone `POST /api/duplicates/describe` is not wrapped.
- **`/groups` has no lower bound on `limit`.** Declared `Query(50, le=200)`; a
  negative value slices to an empty page and answers 200.
- **`/scan` has two conflict paths.** A *library* scan in flight is a 409; a
  *duplicate* scan in flight is `200 {"status": "already_running"}` with nothing
  started — as of 1.10.0 that includes one holding the job's lock on another
  worker, which a Valkey-less status cannot see (`detection.py:46-50`, v1.10.0).
  `/cancel-scan` answers `not_running`, `stop_requested` or `cleared_stale`, all
  200; without Valkey, a status that reads idle while the lock is held is asked
  to stop and answers `stop_requested` (`:75-80`).
- **A duplicate scan whose heartbeat went stale blocks nothing** (upstream #304,
  new in 1.6.2). `ScanStatus.heartbeat` is what distinguishes a slow scan from an
  abandoned one: `/scan` calls `force_clear` and starts anyway
  (`detection.py:48-52`, v1.10.0), and `/cancel-scan` clears the record outright and reports
  `cleared_stale` (`detection.py:82-85`, v1.10.0). Before that a killed worker left `running`
  true for good and refused every later scan.
- **`resource_type` is a body or query field on twelve of the thirteen routes** —
  only the item delete carries it in the path. So one command group covers books,
  maps, tokens, audio and models without those command groups existing.
- **`model` joined the vocabulary in 1.6.2**, and with it four variant kinds
  (`presupported`, `unsupported`, `split`, `merged`) and its own mergeable set
  (`description`, `is_explicit`, `is_supported`, `tags`). The four existing
  collections' kind and mergeable sets are unchanged: 1.6.2 moved them into
  `models/collections.py` verbatim.

## Book reading

Read from `backend/routers/books/pages.py` and `backend/indexer/formats.py` at
tag `v1.7.1`, and verified against the 1.7.1 stack; re-read at `v1.10.0`. Backs `books file`,
`books page`, `books toc`, `books page-text` and `books page-words`.

- `GET /api/books/{id}/page/{n}/text` reads the `book_pages` row for that
  page and only extracts live when there is none
  (`routers/books/pages.py:172-204`, v1.11.0). Its format gate is `can_index`, not an
  `application/` MIME prefix, so `text/plain` and `text/markdown` books are
  readable too (`:175-179`).
- `GET /api/books/{id}/page/{n}/words` answers **200 with an empty overlay**
  (`{"width": 0, "height": 0, "words": []}`) for any book outside the `fitz`
  format family (`routers/books/pages.py:215-218`). Only PDF, EPUB and DjVu are
  `fitz`; `.txt`/`.md`/`.rtf` and the comic archives all get the empty overlay
  (`indexer/formats.py:64-83`, v1.10.0). Its `page-text` sibling only 404s for the
  comic family — the text family is `can_index`, so `page-text` succeeds there
  while `page-words` still returns the empty overlay. An empty result
  therefore does not distinguish "not a renderable document" from "no words on
  this page"; `width` does.
- A page outside the book is **400 with the real page count** in the message,
  not 404 (`routers/books/pages.py:198-199`; `render/ops.py:40-41` via
  `routers/_render_errors.py:21-22`).
- `GET /api/books/{id}/toc` covers EPUB as well as PDF: the handler gates on
  `is_fitz_mime`, and PyMuPDF exposes an EPUB's nav document through the same
  API as a PDF outline (`routers/books/pages.py:59-68`). Its 404 is bare, so an
  unknown id and an unopenable format are indistinguishable from the response.
- `GET /api/books/{id}/file` and `GET /api/books/{id}/page/{n}` both **write on
  a missing file**: they set the book's `is_missing` to true and commit before
  raising 404 (`routers/books/core.py:480-484`; `pages.py:128, 138, 159`
  through `_mark_missing`, `:33-38`, the file route's one site and the page
  route's three). A read that
  mutates is worth knowing about when a scripted sweep hits a library whose
  files have moved.
- `GET /api/books/{id}/page/{n}` defaults `width` to **1200**, where the maps
  equivalent defaults to 1600; both cap at 3000 (`pages.py:104`). Measured live:
  the same fixture page rendered at 8444 bytes with no `--width` and 1476 bytes
  with `--width 400` — a genuine re-render, not a passthrough. It renders PDF,
  EPUB and DjVu, serves a comic archive's page as the stored image member
  without rendering (`pages.py:134-144`), and serves a single-page image book
  as stored on page 1 only (`pages.py:122-132`). That makes it the one page
  read that works on a comic.
- **A render can be refused with 503**, as of 1.10.0. A page not yet in the
  render cache counts against `RENDER_QUEUE_LIMIT` (default 16 per app process,
  env-overridable, `config/env.py:418-432`); past it the request answers 503
  with `Retry-After: 1` at once (`routers/books/_render_cache.py:45-61`,
  v1.10.0). Cache hits and the 304 path are never refused. Map pages do not go
  through this cache, so they have no such 503.

## Archive downloads

Read from `backend/routers/downloads/` at tag `v1.7.1`, and verified against the
1.7.1 stack. Backs `downloads archive`.

- `GET /api/downloads/archive` selects among eleven scopes through `type`, each
  requiring a different combination of `id`, `category`, `tag`,
  `resource_type` and `folder` (`routers/downloads/core.py:27-146`). A missing
  one is 400 naming both the flag and the type.
- `library_folder` is admin-only, checked inside the handler rather than on the
  route, and reads a folder as it sits on disk — including files the scanner
  never indexed, unfiltered by book visibility, because nothing in it resolves
  through a book row (`core.py:131-141`). As of 1.12.0 it follows linked
  folders, and any scope may include a file reached through a link in the
  library (`library_links.walk`, `routers/downloads/_helpers.py:488`;
  `_safe_filepath`, `:39-62`, v1.12.0).
- **`map_folder`, `token_folder` and `audio_folder` take the gallery's folder
  name**, as of 1.12.0: what `get` reports as `folder_path`, subfolders
  included, so a book shelf folder is its whole path (`_files_for_gallery_folder`,
  `routers/downloads/_helpers.py:394-418`, v1.12.0).
- `_archive_response` checks the files list **before** the format, so an empty
  scope answers 404 even when `fmt` is invalid too — an unsupported format only
  surfaces as its own 400 against a scope that resolves to at least one file
  (`routers/downloads/_helpers.py:100-103`, v1.9.1). An unknown `fmt` is 400 listing the
  valid ones; an unknown `type` is a separate 400 from the handler itself.
- The archive is built entirely in memory before any of it is sent: `_stream_zip`
  and `_stream_tar` write the whole thing into a `BytesIO`, then `seek(0)` and
  yield it in 64 KiB chunks (`_helpers.py:74-92`, v1.9.1). Only the headers go out
  early — the client's request timeout covers the full server-side build, not
  just the time to first byte.

## Pins

Read from `backend/routers/pins/` at tag `v1.11.0`. Backs `pins`.

- **The router needs a non-guest**, with no role beyond that
  (`routers/pins/__init__.py:8`, v1.11.0).
- **`list` wraps the rows** as `{"pins": [...]}`, oldest first, optionally for
  one `collection`; an unknown collection is a 400 (`core.py:27-39`, v1.11.0).
- **`target` is trimmed and stripped of slashes** before it is stored; blank is
  rejected, and it may be at most 1000 UTF-8 bytes. For `systems` it is a system
  id, for the other collections a folder path relative to that collection
  (`_schemas.py:25-34`, v1.11.0).
- **Adding is idempotent**: a pin already held returns the existing one rather
  than a 409, including when two requests race. A collection holds at most 100
  per user; past that is a 400 (`core.py:42-75`, v1.11.0).
- **Another user's pin is a 404**, the same as a missing one (`core.py:78-88`,
  v1.11.0).

## Campaigns

Read from `backend/routers/campaigns/` at tag `v1.7.2`, and verified against the
1.7.2 stack; cites re-read at `v1.8.0`. Cites are relative to that directory. Backs `campaigns`, `campaigns resources`, `campaigns categories` and
`campaigns files`.

- **Writes are gated on ownership, not role.** Every write calls
  `assert_can_manage` (`_helpers.py:182-201`, v1.10.0): 403 unless the caller owns the
  campaign — no admin override — and the owner's campaign access is enabled and
  the campaign is not archived. None of it is a route dependency, so no
  campaign command carries a role tag. As of 1.12.1, bringing people in —
  `members invite`, `members eligible`, `guests create` — also needs the owner
  to be gm or admin, checked in the handler, and is a 400 on a personal
  campaign (`assert_can_add_people`, `members.py:33-47`, v1.12.1).
- **Membership answers are the invitee's own**, as of 1.12.1: only the invited
  user may send `status` (403 otherwise, `members.py:137-139`). `accepted`
  needs an open invitation (409); `declined` deletes the row — leaving, for a
  member — and answers `{"user_id", "status": "declined"}` (`:165-173`). A
  user who declined can be invited again; a guest account cannot be invited
  (400) (`:97`, `:109-116`). A departing member's or guest's characters leave
  the campaign with GM edit turned off (`detach_member_characters`, `:50-63`).
- **The campaign storage total counts token-editor source art**, as of 1.12.0:
  `campaign_upload_bytes` adds the device art kept with member, owner and
  file tokens to the files' sizes, so `files upload` and `images upload` can
  413 "Campaign upload storage limit reached" sooner than the files alone
  suggest. A write that does not grow the campaign always passes. Admins are
  exempt (`services/campaigns/upload_quota.py:36-84`;
  `routers/campaigns/uploads.py:692-693`, `:779-780`, v1.12.0).
- `create` checks roles itself (`core.py:154-157`, v1.10.0): guests are refused, and
  `is_gm_campaign: true` needs gm or admin.
- **`GET /campaigns/{id}` hides guest codes from everyone but the owner's
  session**, as of 1.8.0: `members[].guest_code` is nulled for any other
  caller, and for the owner calling with an API key (`_helpers.py:301-313`,
  v1.10.0), since a guest's code is their login.
- **An invalid `visibility` is silently `gm` on add and bulk**
  (`resources.py:164,214`), but a 400 on update (`resources.py:252`). The CLI's
  `--visibility` choice set catches it on add; bulk JSON does not.
- **Bulk has no errors field.** It skips duplicates and unknown types silently
  and returns only the rows it created (`resources.py:195-234`); the single add
  409s on a duplicate instead (`resources.py:161-162`). `resources bulk` exits 3
  when fewer rows come back than were sent.
- **`GET /resources` sorts by visibility first** — public, private, gm — then
  `sort_order`, then name (`resources.py:139`), so a manual order holds only
  within one visibility bucket.
- **Reorder skips and keeps.** `resources reorder` and `categories reorder`
  renumber the ids given from 0, skip unknown ones, and leave unlisted rows at
  their old `sort_order`, where they can collide (`resources.py:278-288`,
  `categories.py:134-145`).
- **`resource-group-order` drops what it does not know.** Its docstring says
  unknown and type-group keys are "stored verbatim"; the code keeps only
  `_TYPE_GROUP_KEYS` and this campaign's resource categories, dedupes, and
  returns what it kept (`categories.py:155-183`). `type:model` is not in
  `_TYPE_GROUP_KEYS` (`categories.py:27`), so the models group cannot be
  placed. Verified live: `cat:<id> type:book type:model` stores
  `["cat:<id>", "type:book"]`.
- **`delete_items` orphans uploads.** Deleting a category with
  `mode=delete_items` deletes its link rows directly (`categories.py:231-233`),
  skipping the file cleanup that `DELETE /resources/{id}` does for a `file`
  link (`resources.py:300-302`), so the upload stays on disk.
- **Delete removes its files**, as of 1.11.1: `delete_campaign` queues the
  banner, uploads and members' uploads for removal once the delete commits
  (`core.py:408`, v1.12.0); removing a member or guest does the same for their
  uploads (`members.py:161`, `guests.py:172`, v1.11.1). Before 1.11.1 the rows
  went and the files stayed under `campaign_uploads/`.
- **Deleting a parent campaign keeps its children**, as of 1.11.0:
  `delete_campaign` calls `detach_child_campaigns` (`core.py:410`, v1.12.0), which
  nulls `parent_campaign_id` on every child (`services/campaigns/user_data.py:279-290`).
  Before 1.11.0 the foreign key failed and the delete was a 500.
- **A parent must be another campaign of the owner's**, as of 1.11.0.
  `check_parent_campaign` (`_helpers.py:262-279`, v1.12.0) answers 404 for any
  id that is not one of the owner's campaigns, so ids cannot be probed, and 400
  for the campaign itself. `create` checks every non-empty value
  (`core.py:177`, v1.12.0); `update` only a value that changes the parent
  (`core.py:309-311`), so an existing bad link can be saved around.
- **Names are trimmed and bounded**, as of 1.11.0: `CampaignCreate.name` and
  `CampaignUpdate.name` are `Name` (`_schemas.py:43,56`, v1.12.0;
  `routers/_names.py`), so a blank name or one over 255 characters is a 422.
- **A locked campaign refuses every write under `/campaigns/{id}/`**, as of
  1.11.0. `require_writable_campaign` is a router dependency
  (`__init__.py:206-210`, v1.12.0; `_writable.py:55-81`): for the owner and
  accepted members it answers 403 while the owner's campaign access is disabled
  and 409 while the campaign is archived, on any POST, PUT, PATCH or DELETE.
  Before 1.11.0 member-level writes — wiki update, delete and reorder,
  availability, member art, token and sheet — checked only the archive. The
  exceptions are marked `writable_while`: archive/unarchive and delete run while
  archived (`core.py:354,385`, v1.12.0); member status runs while access is disabled and
  then allows only a pure decline (`members.py:123`, `:140-148`, v1.12.1); member remove
  always runs and re-checks only the owner removing someone else
  (`members.py:207`, `:223`, v1.12.1); wiki hide/unhide always run (`wiki.py:554,592`,
  v1.12.0), though as of 1.11.1 unhide 403s a non-member (`wiki.py:610-612`).
- **Sharing with an unknown user id is a 400**, as of 1.11.0:
  `require_known_users` (`_helpers.py:240-252`, v1.12.0) answers "Can't share
  with a user who doesn't exist" before anything is kept. It guards resource
  shares (`resources.py:112`, v1.12.0, so one bad id fails all of `resources
  bulk`), resources sent with `create` (`core.py:225`; the campaign is only
  flushed, so it is not created either) and wiki share lists (`wiki.py:281`).
- **A file is also readable as a map page's picture**, as of 1.11.0:
  `can_read_campaign_file` falls back to `_shown_on_readable_map_page`
  (`_file_access.py:40`, `:76-87`, v1.12.0), so a gm or unlinked file is readable by
  anyone who can read a map page whose `map_file_id` it is. Removing a file
  resource deletes the file (`resources.py:309-310`), and such a page then
  resolves to `missing` (`_wiki_maps.py:145-153`).
- **Deleting a library map moves campaigns onto a copy**, as of 1.11.0
  (`services/campaigns/map_copies.py:218-301`, v1.12.0): each campaign using it
  gets the file as a new upload. A `map` resource link is replaced by a `file`
  link — new link id, same visibility, shares and category; map pages switch to
  `map_file_id`; `[[map:<id>]]` embeds become `[[image:<file-id>]]`. The copy is
  bound by the upload settings; a refused or failed copy leaves the page
  resolving to `missing`.
- **Banner images are capped at 40 megapixels**, as of 1.11.0: an upload over
  `COVER_MAX_SOURCE_PIXELS` is 400 "Image is too large" (`uploads.py:127-139`,
  `:278`, v1.11.0); a `campaign_file` source over it is 400 "Source image could
  not be processed" (`uploads.py:318-322`). Library sources are not capped.

## Campaign wiki

Read from `backend/routers/campaigns/wiki.py`, `_wiki_helpers.py`, `_helpers.py`
and `wikilinks.py`, and from `frontend/src/components/campaigns/EmbedCard.jsx`,
at tag `v1.8.0`; starred items verified against the 1.8.0 stack. Backs
`campaigns wiki`.

- **No route carries a role dependency**; access is decided per page in the
  handlers. Reading needs campaign membership. Editing: the author; any member
  for a `group` page; write-shared users for a `members` page — campaign
  ownership alone grants nothing (`_wiki_helpers.py:69-88`, v1.9.1). Deleting: the
  author; as of 1.12.1 also the campaign owner, on a page they can see whose
  author is gone or that is an empty top-level stub (`can_delete_page`,
  `_wiki_helpers.py:180-214`, v1.12.1). Only the author changes `visibility`
  or sharing — on an author-less page the owner, who becomes its author
  (`acts_as_author`, `:167-177`; `_claim_authorless`, `wiki.py:397`, `:517`,
  `:578`).
- **A personal campaign stores every page as `gm`** whatever is sent, and
  refuses `hide` with a 409 (`wiki.py:262-330`, `:519-554`, v1.9.1).
- **Locked campaigns refuse create, update, delete and reorder**: 409 while
  archived, 403 while the owner's campaign access is disabled (see
  `## Campaigns`); hide and unhide still work (`wiki.py:554,592`, v1.12.0).
- **`page_type` takes `map`**, as of 1.11.0 (`wiki.py:65`, v1.12.0). `map_id` /
  `map_file_id` set the picture of a map page only and are ignored on any other
  type; choosing one clears the other (`_wiki_maps.py:89-119`). Deleting a page
  unlinks the map pins pointing at it if it was `group`, otherwise keeps them as
  GM-only (owner deleting their own page) or deletes them
  (`wiki.py:527`, `_wiki_maps.py:248-285`).
- **A map page's picture must be an image the campaign already has**, as of
  1.11.0. `map_id` must be a library image map (png, jpg, jpeg, gif, webp,
  bmp) linked to the campaign, else 400 `Unknown map`, `A map page can only
  show an image map` or `Link the map to the campaign first`; `map_file_id`
  must be one of the campaign's image files, else 400 (`_wiki_maps.py:63-86`,
  v1.11.0). A map page needs no picture to take pins. `get` returns `map`,
  whose `source` is `library`, `file`, `missing` (the map left the library
  with no campaign copy) or `none` (never given one), and `pins`
  (`wiki.py:257-258`, `_wiki_maps.py:122-153`). As of 1.11.1 a picture the
  caller cannot read is `hidden`, with `id` and `name` null
  (`_wiki_maps.py:122,167,182`, v1.11.1).
- **Pins have no list route and no role dependency**, as of 1.11.0
  (`wiki_pins.py`, v1.11.0). Whoever can edit the map page manages its pins,
  else 403, and a page that is not a map page is a 400 (`:33-42`). Only the
  campaign owner sets `gm`, else 403 (`:45-50`). A pin the caller
  can't see answers 404, as for a missing one: a `gm` pin to a non-owner, or a
  pin linking a page the caller can't read (`:89-93`, `_wiki_maps.py:163-177`).
  `target_title` reuses a visible page of that slug or creates a stub with the
  map page's visibility; `target_page_id` must be a visible page other than
  the map page, else 400 (`_wiki_maps.py:288-334`). On PATCH a non-blank
  `target_title` wins over `target_page_id`, `target_page_id: ""` unlinks, and
  `""` clears `icon`/`icon_color` (`wiki_pins.py:113-127`). `x`/`y` are fractions of the
  picture, 0 to 1 (`_schemas.py:232-259`). GM pins are left out of backlinks
  (`_wiki_maps.py:220-245`).
- **A title holding `|`, `[`, `]` or a line break is a 400**, as of 1.11.0
  (`check_page_title`, `_wiki_helpers.py:28-33`; `wiki.py:313,386`, v1.12.0).
  Update checks only a changed title, so an older page keeps saving.
- **Saving re-parses the body.\*** An unknown *unpinned* `[[Title]]` (including
  `[[Title|label]]`) creates an empty stub page, authored by the saver, with the
  saving page's visibility (`_wiki_helpers.py:209-220`, v1.9.1). A pinned
  `[[T:id-<missing>]]` creates none. A prefix that is not reserved —
  `[[npc:goblin]]` — is a title and gets a stub. As of 1.11.0 a `[[…]]` inside
  a fenced code block neither links nor stubs (`iter_links`,
  `text/wikilinks.py`, v1.11.0), and a stub's title has `|`, `[`, `]` and line
  breaks collapsed to spaces (`clean_title`, `_wiki_helpers.py:256`). As of
  1.12.1 a link found only inside `||…||` makes a `gm` stub, and only on the
  owner's save; one save makes at most 50 stubs, later ones on a later save
  (`rebuild_links`, `_wiki_helpers.py:393`, `:448`, `:460`, v1.12.1). An
  `autosave` save makes none (`wiki.py:386-389`, `:591-594`).
- **`autosave` and `base_body`**, new in 1.12.1. `autosave: true` on create
  forces `gm` visibility (`wiki.py:345`); on update of a group campaign's page
  it is a 409 unless the page is and stays `gm` (`:450-456`). `base_body` is
  the body the edit started from; when the stored body no longer reads that
  way — for a non-owner, with secrets stripped and their pipes escaped — the
  update is a 412 `"This page was changed somewhere else"` (`:457-465`).
  `body` and `base_body` are normalised to `\n` line endings first
  (`clean_wiki_body`, `_schemas.py:153-167`).
- **Embeds are never links.\*** `[[book:<id>]]`, `[[book:<id>:<page>]]`,
  `[[map:<id>]]`, `[[token:<id>]]`, `[[audio:<id>]]`, `[[model:<id>]]` take
  library ids; `[[image:<file-id>]]` and `[[file:<file-id>]]` take campaign file
  ids. The frontend renders them (`EmbedCard.tsx`, v1.9.1); its picker offers only items
  linked to the campaign (`GrimoireEmbedPicker.jsx:23-26`, v1.9.1).
- **A rename rewrites inbound `[[Old Title]]` links** in other pages
  (`rewrite_inbound_titles`). As of 1.11.0 fenced code is left untouched, and a
  page where the rewrite would re-pair the GM's `||` markers keeps its old link
  text (`_wiki_helpers.py:401-413`, v1.12.0).
- **Delete moves children up to the deleted page's parent**, and an unknown page
  id is a silent 204 (`wiki.py:467-516`, v1.9.1). As of 1.12.1 a non-member is
  a 403 first (`wiki.py:609`), and the page goes to the trash (below) with its
  pins recorded so a restore brings them back (`wiki.py:647`,
  `wiki_trash.py:60-110`, v1.12.1).
- **`||text||` belongs to the campaign owner** (`_helpers.py:15-64`, v1.12.0). `get`
  strips it for anyone else, leaving no marker; a non-owner's `||…||` is stored
  as literal text; a non-owner's save re-weaves stored secrets by position
  (`merge_gm_secrets`, `:84`). A secret whose surrounding text was rewritten on
  both sides is appended at the end; as of 1.12.0 so is one inside a changed
  stretch too large to compare character by character (`:162-165`, v1.12.0).
  As of 1.11.0 a `|` after a backslash is never a marker (`_helpers.py:23`);
  markers pair inside a code fence first, then in prose, and a leftover single
  `||` stays literal (`:36-71`). A non-owner's save whose fences would re-cut
  the stored secrets is a 400 (`:214-224`).
- **Search is a plain case-insensitive substring** over title and body; hidden
  pages are excluded, and non-owners do not match on secret text
  (`wiki.py:579-618`, v1.9.1). As of 1.11.0 `%`, `_` and `\` match literally
  for everyone (`contains`, `wiki.py:627-632`, v1.12.0; `services/sql_like.py`).
- **Reorder re-deals only the slots of pages the caller can edit**; unknown,
  invisible and read-only ids are dropped and keep their slots
  (`wiki.py:100-167`, v1.9.1).

### Wiki trash and history

Read from `backend/routers/campaigns/wiki_trash.py`, `wiki_history.py` and
`services/campaigns/wiki_history.py` at tag `v1.12.1`. Backs `campaigns wiki
trash` and `campaigns wiki history`. No route carries a role dependency
(`_routes_wiki.py:96-116`, `:229-249`); every write still meets the
campaign's archived/locked guard.

- **A deleted page stays in the trash 30 days** (`TRASH_DAYS`,
  `services/campaigns/wiki_history.py:26`); expired rows are purged when the
  trash is listed (`wiki_trash.py:174`). Listing needs campaign membership and
  shows only pages the caller could read, newest delete first (`:165-197`).
- **Purge (`DELETE .../trash/{page_id}`)** is for whoever could delete the
  page; restore also for whoever deleted it (`_TrashAccess`,
  `wiki_trash.py:142-152`). A trashed page the caller can't read is a 404
  (`:200-210`). Purge takes the page's history with it (`:368-381`).
- **Restore brings the page back under its own id**, with its shares and pins;
  under its old parent only if that still exists and the caller can edit it,
  else at the top level (`_restore_parent`, `:220-229`). 409 when a page with
  that id is already in the wiki (`:327`).
- **History lists versions the caller may read, newest first**: one saved while
  the page was `gm` is for its author alone, one saved while `members` for the
  author and those it was shared with; another is a 404 (`_revision_visible`,
  `wiki_history.py:39-60`). Non-owners read bodies without secrets (`:126`).
- **One page keeps at most 200 versions** (`MAX_REVISIONS_PER_PAGE`,
  `services/campaigns/wiki_history.py:23`), and saves by the same editor at the
  same visibility within 10 minutes of a version's first save replace it
  (`COALESCE_WINDOW`, `:20`, `:116-124`).
- **Restoring a version is a save** with that version's title and body, as the
  caller reads it: a non-owner restores the text they can see and the owner's
  current secrets are woven back in. It never merges into the previous version,
  so it can be undone (`restore_revision`, `wiki_history.py:134-156`).

### Session notes are legacy

Read from `backend/main.py`, `wiki_migration.py`, `session_creator.py` and
`frontend/src/api.js` at tag `v1.8.0`, and verified against the 1.8.0 stack by
restarting it. Why `campaigns` has no session-note commands.

- **Every startup rolls session notes into wiki pages** and deletes them
  (`main.py:296`, `wiki_migration.py:26-130`, v1.10.0). GM internal notes become a `gm`
  page "<title> - GM Notes", GM external notes a `group` page "<title>", and
  each player's note a `group` page "<title> - <name>'s Notes" authored by that
  player. All of them get `page_type: session` and `session_date`, filed under
  a "Session Notes" parent page. Sessions with no notes are dropped. Verified:
  a session with GM notes was gone from `GET /sessions` after a restart, with
  those pages in its place.
- **The web UI no longer calls the `/sessions` routes.**
  `frontend/src/api/campaigns.ts:274-310` (v1.9.1) defines them, but no component uses them. The session log is session-type
  wiki pages, which `campaigns wiki create` / `update` already write.
- **`session_creator.py` still auto-creates empty session notes** the day before
  a scheduled GM-campaign session (`:17-45`). The next startup drops them as
  empty.

### Scheduling and calendar

Read from `backend/routers/campaigns/schedule.py`, `calendar.py` and
`_schemas.py` at tag `v1.8.0`; verified against the 1.8.0 stack.

- **Cancelling a date is a toggle.** `PUT availability/{date}/cancel` flips
  `is_cancelled` on every row for that date (`schedule.py:291-333`, v1.10.0); a second
  call undoes the first. It flips the caller's own row and copies that value
  to the rest; a caller with no row for the date is first recorded as
  available (`schedule.py:306-330`, v1.10.0). As of 1.11.1 it admits the owner
  only (`schedule.py:392-394`, v1.12.0); before, any admin too.
- **`availability` `user_id` sets another member's row.**
  `AvailabilityUpdate.user_id` is `Optional[str]` (`_schemas.py:181`, v1.9.1);
  as of 1.12.1 only the owner may name another user, anyone else is a 403
  (`schedule.py:333-336`, v1.12.1); `is_cancelled` likewise (`:347-349`). As of 1.11.1 a user who is neither the
  owner nor an accepted member is a 404 (`schedule.py:336-339`, v1.12.0).
- **`frequency: rotation`**, new in 1.12.0, takes `rotation`, one weekday list
  per week of a 2-4 week cycle, and `rotation_reference`, a date in the cycle's
  first week, defaulting to the day it is saved. A week may be empty; a cycle
  with no session day, a week count outside 2-4 or a day outside 0-6 is a 400.
  `days` is overwritten with the union of the weeks
  (`routers/campaigns/schedule.py:69-82`, `:174-177`, `:215-219`;
  `_rotation_sessions`, `services/campaigns/schedule.py:143-176`, v1.12.0).
- **Calendar subscription is session only.** The three
  `/calendar/subscription` routes carry `x-api-key-access: none`; minting
  also needs `BASE_URL` (400 otherwise).
- **The token feeds are not wrapped.** `/calendar/{token}/all.ics` and
  `/calendar/{token}/{campaign_id}.ics` authenticate by the token in the path
  for calendar apps; `subscription` returns their URLs, and
  `{id}/calendar.ics` serves the same events to an authenticated caller. As of
  1.12.0 a guest's feed URL 404s once guest access is off or their invite is
  gone, as their session does (`calendar.py:200-204`, v1.12.0).

## GM screen

Read from `backend/routers/campaigns/gm_screen.py` and
`backend/services/gm_screen/` at tag `v1.11.0`. Backs `campaigns gm-screen`.

- **Only the campaign owner**, anyone else a 403; no role dependency on the
  routes. Writes also refuse a locked campaign: 409 while archived, 403 while
  the GM's campaign access is disabled (`gm_screen.py:46-58`; `_helpers.py:289-313`,
  v1.11.0).
- **Panel `config` and `state` are cleaned forgivingly.** Unknown keys and bad
  values become defaults; only an unknown kind is refused
  (`services/gm_screen/panels.py:1-21`, v1.11.0).
- **`panels update` replaces `config` and `state` whole**, not key by key; only
  the fields sent change. A new `config` re-cleans the state against it
  (`gm_screen.py:205-242`, v1.11.0).
- **`reset`** clears what each panel marks with `resets` for that scope;
  `session` also clears `scene` (`panels.py:433-437`, `reset_state` `panels.py:440-464`, v1.11.0).
- **`layout` skips an id not on the board** rather than failing
  (`gm_screen.py:258-278`, v1.11.0).
- **A board document is `{format: "grimoire://gm-screen/v1", name, panels}`**,
  and only `panels` is read: it must be a non-empty list of known kinds
  (`boards.py:42-89`, v1.11.0).
- **`export` drops a note's `page_id`** and keeps the slug, as an id means
  nothing in another campaign (`boards.py:92-115`, v1.11.0).
- **`import`, `copy` and `apply-preset` share `_add_board`**: `replace: true`
  (the default) deletes the board first, `false` puts the new panels below it.
  A board holds at most 60 panels, over that a 400 (`gm_screen.py:126-134`,
  v1.11.0).
- **`copy` takes setup, not values**: counters back to start, clocks unticked,
  initiative empty; notes match by slug. A source you don't own or this very
  campaign is a 404, an empty source board a 400 (`gm_screen.py:337-359`,
  v1.11.0).
- **Presets** need external downloads enabled, else 403; an unknown preset is
  a 404 and a failed download a 502 (`gm_screen.py:389-418`, v1.11.0).

## Armies

Read from `backend/routers/armies/` and `backend/routers/leagues/` at `v1.11.0`.
Cites are relative to `backend/`; `A/` is `routers/armies/`, `L/` is
`routers/leagues/`. Backs `armies` and `leagues`.

- **No role tag on any of it, bar four routes.** Every `/armies` and `/leagues`
  route depends on `require_wargame_access` (`A/__init__.py:36`,
  `L/__init__.py:42`): full accounts and league guests pass, a campaign guest gets
  403 (`auth.py:523-526`, v1.11.0). Only `POST /leagues` (`L/core.py:48`) and the
  three `/armies/publication-links` routes (`A/core.py:260,269,286`, v1.12.0) need
  `require_gm_or_admin` (`auth.py:468-473`, v1.11.0).
- **Army access is owner, admin, or a league-mate of a registered army.** A
  viewer who may not see it gets 404 "Army not found"; only the owner or an admin
  may change it, else 403 (`A/_helpers.py:24-60`, v1.11.0). An army only past
  games reference is no longer viewable by league members.
- **`armies list` is the caller's own armies**, admins included
  (`A/core.py:30-41`, v1.12.0).
- **`create`/`update` check the system and faction** (`A/_helpers.py:63-90`,
  v1.11.0): a faction outside the library, a faction of another system, or a
  system that is not a visible wargame is a 400; a faction alone sets the system;
  `""` clears either. At most 500 units, each named (`services/armies/manual.py:60-84`, v1.11.0).
- **`update` is partial.** A different `game_system_id` without `faction_id`
  clears the faction (`A/core.py:145-151`, v1.12.0). `units` replaces a hand-built army's whole
  list (omitted unit ids get new uuids, old progress entries stay) and is a 400 on
  an imported army (`A/core.py:161-166`, v1.12.0).
- **`import` sniffs content, not the extension**: `PK` is a zip needing a `.ros`
  member, anything else is XML (`services/armies/battlescribe.py:63-95`, v1.11.0).
  Over 20 MiB is a 413 (`A/core.py:83-85`, v1.12.0); a non-roster is a 400. System and faction
  are matched by name on a best effort, otherwise null
  (`services/armies/matching.py:16-55`, v1.11.0).
- **`progress` replaces the unit's whole entry** (omitted fields reset to
  `0`, `[]`, `""`) and does not check the unit id; it is truncated to 64
  characters (`A/core.py:182-187`, v1.12.0). Unit ids are
  `data.forces[].units[].id`, recursively.
- **`export --format roster` is a 404 for a hand-built army**
  (`A/core.py:216-227`, v1.12.0). Both formats send `Content-Disposition`.
- **`delete` un-registers the army and blanks it in past games**; the games stay
  (`ondelete="SET NULL"`, `models/leagues.py:83-85,147-154`, v1.11.0).
- **`publications` gives a league guest empty `suggestions`**
  (`services/armies/links.py:109-136`, v1.11.0).
- **`publication-links set` is a global upsert**, keyed on `system_name`
  (trimmed, lower-cased) plus `publication`, shared by every army that cites it;
  an unseen book is a 404 (`A/core.py:268-277`, v1.12.0; `services/armies/links.py:155-174`, v1.11.0).
  `remove` takes query params and is 204 even when no link existed
  (`A/core.py:283-292`, v1.12.0; `services/armies/links.py:177-181`, v1.11.0). `books` lists
  wargame books only, at most 10 (`services/armies/links.py:139-152`, v1.11.0).
- **Names are stripped and a blank is a 422; `""` ids are read as null**
  (`routers/_names.py:15-22`, v1.11.0).
- **API keys cover both tags** under the `armies` permission (`api_keys.py:117-119`,
  v1.11.0), except the four guest routes marked `api_keys.EXCLUDED` (list, create,
  regenerate, share; `L/__init__.py:148-182`): an API key gets 403 there, a session
  token does not. `DELETE …/guests/{user_id}` is not excluded (`L/__init__.py:184-194`, v1.11.0).

## Leagues

- **Organiser checks are in the handlers.** A caller outside the league gets 404
  "League not found"; a member who is not the organiser gets 403 on a
  manage route (`L/_helpers.py:39-46`, v1.11.0). An admin counts as organiser of
  every league (`L/_helpers.py:31-32`, v1.11.0), and so does the creator.
  As of 1.12.1 adding people — `eligible`, `members add`, `guests create` —
  also needs the organiser to be gm or admin now, else 403 "Only GMs and
  admins can add people to a league" (`get_league_to_add_people`,
  `L/_helpers.py:49-59`; `L/core.py:118`, `:135`; `L/guests.py:123`, v1.12.1).
- **The organiser is not a member until added**, so is absent from the standings
  and cannot play a game (`L/core.py:46-52`, v1.11.0). `points_limit` is stored,
  never enforced.
- **`leagues list`** shows leagues you organise or belong to, every league for an
  admin (`L/core.py:33-43`, v1.11.0).
- **`update` is partial** (`L/core.py:76-88`, v1.11.0): null `status` and points
  are ignored, `game_system_id` `""` clears it. `status: "finished"` is a label
  only, nothing reads it. Standings are computed on read, so changing win, draw
  or loss points re-scores them retroactively (`L/_helpers.py:178-182`, v1.11.0).
- **`delete` removes shares, games and memberships**; armies and guest accounts
  stay (`L/core.py:91-105`, v1.11.0).
- **`eligible` lists full accounts that are not yet members** (the organiser
  included) (`L/core.py:111-124`, v1.11.0).
- **`members add` is idempotent**; an unknown user or a guest is a 404
  (`L/core.py:135-141`, v1.11.0). **`members remove`** with your own id leaves;
  removing anyone else needs the organiser (`L/core.py:151-153`, v1.11.0). It
  drops the army registration and the member's private book shares; games stay
  and the leaver drops out of the standings (`L/_helpers.py:186-199`, v1.11.0).
- **`members army` takes the member's own army only**: the army must belong to
  that member (400 "That army is not theirs"), even for the organiser; an
  omitted or `""` army clears (`L/core.py:168-178`, v1.11.0). Registering makes
  the army readable by every league member.
- **`games create`/`update` share `GameIn`**; `update` is replace-whole
  (`L/core.py:197-200`, v1.11.0). A non-organiser must be one of the two players
  (`L/core.py:209-212`, v1.11.0); changing a game needs the organiser, recorder or a
  player (`L/core.py:233-239`, v1.11.0). Both players must be current members and
  differ (400). The result is read from both scores, else must be given, and a
  contradiction is a 400 (`services/leagues.py:19-40`, v1.11.0). A player's army is
  snapshotted when logged; `update` re-snapshots a slot whose player changed
  (`L/core.py:201-206`, v1.11.0). `update` also runs `_plays_in` on the request body
  (`L/core.py:252`, v1.11.0), so a recorder who is neither organiser nor admin can
  edit only if the body names them as a player; `delete` has no such check.
- **Standings** count current members only; sort is points, score difference,
  score for, name (`services/leagues.py:43-94`, v1.11.0).
- **Guests need guest access on server-side**: `guests create` is 403 otherwise,
  checked before the league lookup (`L/guests.py:39-41`, v1.11.0). `guest_code` is
  null unless you are an admin or organiser of every league the guest is in.
  `regenerate` revokes the guest's sessions (`L/guests.py:172-173`, v1.11.0) and is 403 for a
  guest in other organisers' leagues (`L/guests.py:68-70`, v1.11.0). `remove` keeps the
  account and its sessions: the guest can still sign in to their armies
  (`L/guests.py:184-189`, v1.11.0).
- **`books add` clamps restricted books to `organizer`** whatever
  `visibility` asked (`L/books.py:41-51`, v1.11.0); check the response. Default
  visibility is `organizer`; an already shared book is a 409
  (`L/books.py:194-200`, v1.11.0). Shares apply only to `private` and must be
  current members (`L/books.py:205-211`, v1.11.0).
- **`books update` keeps or replaces shares**: a non-`private` result deletes
  them all, `private` with `shared_user_ids` replaces them, omitted keeps them
  (`L/books.py:229-236`, v1.11.0). `update` and `remove` take the league-resource
  `id`, not `book_id`; unknown is a 404 (`L/books.py:99-103`, v1.11.0).
- **`books reorder` takes league-resource ids**; unknown ids are ignored and
  unlisted ones keep their old order (`L/books.py:241-257`, v1.11.0).
- **`books list` shows a member only public and shared-with-them books**;
  the organiser sees all, with `shared_user_ids` (`L/books.py:93-96`, v1.11.0).
