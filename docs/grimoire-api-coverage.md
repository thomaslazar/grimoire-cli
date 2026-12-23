# Grimoire API coverage

Map of every Grimoire HTTP API operation and the `grimoire-cli` command (if any) that implements it.

- **Reference:** spec fetched live from the pinned stack's `/api/openapi.json` (v1.12.1, 395 paths, 516 operations) and the upstream router source read from the same container. Tested range: `1.12.1` only (`GrimoireApiClient.cs`).
- **Perm** column uses Grimoire's roles (`admin` / `gm or admin` / `not guest`); blank = any authenticated user. `?` = a dependency this script could not resolve.
- **Key** column is the API key permission a route needs (`—`: no key can call it), derived from `backend/api_keys.py` in the same container.
- ✅ = covered by a CLI command · — = not implemented · 🔒 = internal-only (no user-facing verb); 🔒 rows never count as covered.
- **Regenerate with `tools/generate-api-coverage.py`; update `IMPLEMENTED` there in the same PR as any change to which endpoints the CLI calls.**

## Coverage summary

| Tag | Covered / Total |
|-----|-----------------|
| (untagged) | 0 / 1 |
| addons | 8 / 10 |
| api-keys | 0 / 6 |
| armies | 14 / 14 |
| audio | 16 / 17 |
| audio-sets | 0 / 5 |
| auth | 2 / 17 |
| backups | 6 / 6 |
| bookmarks | 0 / 4 |
| books | 23 / 28 |
| campaigns | 105 / 121 |
| characters | 0 / 25 |
| codex | 0 / 11 |
| compendium | 0 / 6 |
| content | 0 / 6 |
| downloads | 1 / 1 |
| duplicates | 13 / 18 |
| favorites | 0 / 3 |
| files | 10 / 17 |
| leagues | 23 / 23 |
| library | 4 / 8 |
| logs | 1 / 1 |
| lookups | 15 / 15 |
| maintenance | 3 / 4 |
| maps | 16 / 24 |
| models | 12 / 12 |
| oauth | 0 / 3 |
| pins | 3 / 3 |
| rulesets | 0 / 17 |
| saved-filters | 0 / 4 |
| search | 2 / 2 |
| settings | 3 / 8 |
| share | 0 / 4 |
| share-links | 0 / 8 |
| stats | 1 / 1 |
| systems | 20 / 20 |
| tags | 7 / 7 |
| themes | 0 / 6 |
| token-frames | 0 / 2 |
| tokens | 12 / 12 |
| users | 0 / 16 |
| **Total** | **320 / 516** |

2 operation(s) are internal-only (🔒) and excluded from covered counts.

## (untagged)

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/{full_path}` | Serve Frontend |  | — | — |

## addons

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/addons` | List add-ons | admin | addons: read | `addons list` ✅ |
| POST | `/api/addons/refresh` | Refresh the add-on index | admin | addons: write | `addons refresh` ✅ |
| PATCH | `/api/addons/settings` | Update add-on settings | admin | — | `addons settings` ✅ |
| PUT | `/api/addons/sources/credential` | Set a private source's access token | admin | — | — |
| DELETE | `/api/addons/sources/credential` | Remove a private source's access token | admin | — | — |
| POST | `/api/addons/update-all` | Update all add-ons | admin | addons: write | `addons upgrade-all` ✅ |
| GET | `/api/addons/verify-index` | Verify an add-on index URL |  | addons: read | `addons verify-index` ✅ |
| PATCH | `/api/addons/{addon_id}` | Enable, disable, or approve an add-on | admin | addons: write | `addons update` ✅ |
| DELETE | `/api/addons/{addon_id}` | Uninstall an add-on | admin | addons: write | `addons uninstall` ✅ |
| POST | `/api/addons/{addon_id}/install` | Install or update an add-on | admin | addons: write | `addons install` ✅ |

## api-keys

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/api-keys` | List your API keys (never their secrets) |  | — | — |
| POST | `/api/api-keys` | Create an API key that acts as you |  | — | — |
| GET | `/api/api-keys/permissions` | List the permissions your keys can be granted |  | — | — |
| PATCH | `/api/api-keys/{key_id}` | Rename a key or change its permissions or expiry |  | — | — |
| DELETE | `/api/api-keys/{key_id}` | Revoke (delete) an API key |  | — | — |
| POST | `/api/api-keys/{key_id}/regenerate` | Issue a new secret for a key |  | — | — |

## armies

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/armies` | List your armies |  | armies: read | `armies list` ✅ |
| POST | `/api/armies` | Build an army by hand |  | armies: write | `armies create` ✅ |
| GET | `/api/armies/games` | The wargames an army can be set to |  | armies: read | `armies games` ✅ |
| GET | `/api/armies/games/{system_id}/factions` | A wargame's factions, for the army form |  | armies: read | `armies factions` ✅ |
| POST | `/api/armies/import` | Import a BattleScribe roster |  | armies: write | `armies import` ✅ |
| PUT | `/api/armies/publication-links` | Link a cited publication to a library book (GM/admin) | gm or admin | armies: write | `armies publication-links set` ✅ |
| DELETE | `/api/armies/publication-links` | Remove a publication link (GM/admin) | gm or admin | armies: write | `armies publication-links remove` ✅ |
| GET | `/api/armies/publication-links/books` | Find wargame books to link a publication to (GM/admin) | gm or admin | armies: read | `armies publication-links books` ✅ |
| GET | `/api/armies/{army_id}` | Get an army |  | armies: read | `armies get` ✅ |
| PATCH | `/api/armies/{army_id}` | Update an army |  | armies: write | `armies update` ✅ |
| DELETE | `/api/armies/{army_id}` | Delete an army |  | armies: write | `armies delete` ✅ |
| GET | `/api/armies/{army_id}/export` | Export an army as its roster file or as text |  | armies: read | `armies export` ✅ |
| GET | `/api/armies/{army_id}/publications` | The publications an army cites, and their library links |  | armies: read | `armies publications` ✅ |
| PUT | `/api/armies/{army_id}/units/{unit_id}/progress` | Set a unit's experience, honours and notes |  | armies: write | `armies progress` ✅ |

## audio

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/audio` | List audio | not guest | audio: read | `audio list` ✅ |
| GET | `/api/audio-folders` | List audio folders | not guest | audio: read | `audio folders list` ✅ |
| PATCH | `/api/audio-folders` | Set tags on an audio folder | gm or admin | audio: write | `audio folders set` ✅ |
| POST | `/api/audio-folders/bulk` | Bulk set audio folder tags | gm or admin | audio: write | `audio folders batch-set` ✅ |
| POST | `/api/audio/bulk` | Bulk update audio tracks | gm or admin | audio: write | `audio batch-update` ✅ |
| POST | `/api/audio/bulk/tags` | Bulk add tags to audio tracks | gm or admin | audio: write | `audio batch-tag` ✅ |
| GET | `/api/audio/groups` | Folders holding matching audio tracks | not guest | audio: read | `audio folder-counts` ✅ |
| GET | `/api/audio/index` | Where each letter starts in the flat list | not guest | audio: read | `audio index` ✅ |
| GET | `/api/audio/{audio_id}` | Get an audio track |  | audio: read | `audio get` ✅ |
| PATCH | `/api/audio/{audio_id}` | Update audio metadata | gm or admin | audio: write | `audio update` ✅ |
| GET | `/api/audio/{audio_id}/artwork` | Audio artwork |  | audio: read | `audio artwork` ✅ |
| GET | `/api/audio/{audio_id}/chapters` | Audio chapter markers |  | audio: read | — |
| GET | `/api/audio/{audio_id}/cover` | Audio cover image | gm or admin | audio: read | `audio cover get` ✅ |
| POST | `/api/audio/{audio_id}/cover` | Upload an audio cover | gm or admin | audio: write | `audio cover upload` ✅ |
| DELETE | `/api/audio/{audio_id}/cover` | Remove an audio cover | gm or admin | audio: write | `audio cover delete` ✅ |
| POST | `/api/audio/{audio_id}/cover/from-source` | Set an audio cover from an existing image | gm or admin | audio: write | `audio cover from-source` ✅ |
| GET | `/api/audio/{audio_id}/file` | Stream/download audio file |  | audio: read | `audio file` ✅ |

## audio-sets

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/audio-sets` | List the user's saved playlists and soundboards |  | personal: read | — |
| POST | `/api/audio-sets` | Save a playlist or soundboard |  | personal: write | — |
| GET | `/api/audio-sets/{set_id}` | Load one saved set, resolved against the library |  | personal: read | — |
| PATCH | `/api/audio-sets/{set_id}` | Rename a saved set or replace its contents |  | personal: write | — |
| DELETE | `/api/audio-sets/{set_id}` | Delete a saved set |  | personal: write | — |

## auth

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/auth/config` | Public auth configuration |  | — | — |
| POST | `/api/auth/guest-login` | Log in as a guest |  | — | — |
| POST | `/api/auth/login` | Log in |  | — | `login` ✅ |
| POST | `/api/auth/logout` | Log out |  | — | — |
| GET | `/api/auth/me` | Get current user |  | — | `me` ✅ |
| GET | `/api/auth/openid/button-icon` | OIDC login-button icon |  | — | — |
| GET | `/api/auth/openid/callback` | OIDC callback |  | — | — |
| POST | `/api/auth/openid/discover` | Fetch OIDC discovery document | admin | — | — |
| POST | `/api/auth/openid/forget-links` | Forget sign-in links from other providers | admin | — | — |
| POST | `/api/auth/openid/keep-links` | Keep sign-in links for the current provider | admin | — | — |
| GET | `/api/auth/openid/login` | Start an OIDC login |  | — | — |
| POST | `/api/auth/refresh` | Refresh the access token |  | — | 🔒 automatic session renewal (all commands) |
| GET | `/api/auth/sessions` | List your active sessions |  | — | — |
| DELETE | `/api/auth/sessions/others` | Log out everywhere else |  | — | — |
| DELETE | `/api/auth/sessions/{session_id}` | Revoke one of your sessions |  | — | — |
| POST | `/api/auth/setup` | First-run admin setup |  | — | — |
| GET | `/api/auth/status` | Check initialization status |  | — | — |

## backups

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/backups` | List backups, newest first | admin | backups: read | `backups list` ✅ |
| POST | `/api/backups` | Create a backup now | admin | backups: write | `backups create` ✅ |
| GET | `/api/backups/settings` | Read backup schedule and retention settings | admin | backups: read | `backups settings get` ✅ |
| PUT | `/api/backups/settings` | Configure backup schedule and retention | admin | — | `backups settings set` ✅ |
| DELETE | `/api/backups/{backup_id}` | Delete a backup archive | admin | backups: write | `backups delete` ✅ |
| GET | `/api/backups/{backup_id}/download` | Download a backup archive | admin | backups: read | `backups download` ✅ |

## bookmarks

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/bookmarks` | List bookmarks for a book |  | personal: read | — |
| POST | `/api/bookmarks` | Create a bookmark |  | personal: write | — |
| PATCH | `/api/bookmarks/{bookmark_id}` | Update bookmark label |  | personal: write | — |
| DELETE | `/api/bookmarks/{bookmark_id}` | Delete a bookmark |  | personal: write | — |

## books

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/books` | List books | not guest | books: read | `books list` ✅ |
| POST | `/api/books/bulk` | Bulk update books | gm or admin | books: write | `books batch-update` ✅ |
| POST | `/api/books/bulk/tags` | Bulk add tags to books | gm or admin | books: write | `books batch-tag` ✅ |
| GET | `/api/books/{book_id}` | Get a book |  | books: read | `books get` ✅ |
| PATCH | `/api/books/{book_id}` | Update book metadata | gm or admin | books: write | `books update` ✅ |
| POST | `/api/books/{book_id}/cover` | Upload a book cover | gm or admin | books: write | `books cover upload` ✅ |
| DELETE | `/api/books/{book_id}/cover` | Remove a book's custom cover | gm or admin | books: write | `books cover delete` ✅ |
| POST | `/api/books/{book_id}/cover/from-source` | Set a book cover from an existing image | gm or admin | books: write | `books cover from-source` ✅ |
| POST | `/api/books/{book_id}/export` | Export pages or cut-outs |  | books: read | — |
| POST | `/api/books/{book_id}/export/save` | Save an export into the library | admin | books: write | — |
| GET | `/api/books/{book_id}/file` | Download book file |  | books: read | `books file` ✅ |
| POST | `/api/books/{book_id}/metadata-fetch` | Fetch metadata for review | gm or admin | books: read | `books metadata-fetch` ✅ |
| POST | `/api/books/{book_id}/metadata-search` | Search a metadata source | gm or admin | books: read | `books metadata-search` ✅ |
| GET | `/api/books/{book_id}/metadata-sources` | List metadata sources | gm or admin | books: read | `books metadata-sources` ✅ |
| GET | `/api/books/{book_id}/page/{page_num}` | Render a PDF page as WebP |  | books: read | `books page` ✅ |
| GET | `/api/books/{book_id}/page/{page_num}/shapes` | Suggest cut-outs on a page |  | books: read | — |
| GET | `/api/books/{book_id}/page/{page_num}/size` | Get a page's size |  | books: read | — |
| GET | `/api/books/{book_id}/page/{page_num}/text` | Get page text |  | books: read | `books page-text` ✅ |
| GET | `/api/books/{book_id}/page/{page_num}/tile` | Render one zoom tile of a page as WebP |  | books: read | — |
| GET | `/api/books/{book_id}/page/{page_num}/words` | Get page word bounding boxes |  | books: read | `books page-words` ✅ |
| POST | `/api/books/{book_id}/reindex` | Re-run OCR on a book (optional DPI override) | gm or admin | books: write | `books reindex` ✅ |
| POST | `/api/books/{book_id}/rescan` | Re-read a book from disk and rebuild its search index | gm or admin | books: write | `books rescan` ✅ |
| GET | `/api/books/{book_id}/systems` | List the other systems a book appears in | not guest | books: read | `books links list` ✅ |
| POST | `/api/books/{book_id}/systems` | Show a book on another system's shelf | gm or admin | books: write | `books links add` ✅ |
| PATCH | `/api/books/{book_id}/systems/{system_id}` | Change a linked book's category on that shelf | gm or admin | books: write | `books links update` ✅ |
| DELETE | `/api/books/{book_id}/systems/{system_id}` | Take a book off another system's shelf | gm or admin | books: write | `books links remove` ✅ |
| GET | `/api/books/{book_id}/thumbnail` | Book cover thumbnail |  | books: read | `books thumbnail` ✅ |
| GET | `/api/books/{book_id}/toc` | PDF table of contents |  | books: read | `books toc` ✅ |

## campaigns

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/campaigns` | List campaigns for the current user |  | campaigns: read | `campaigns list` ✅ |
| POST | `/api/campaigns` | Create a campaign |  | campaigns: write | `campaigns create` ✅ |
| GET | `/api/campaigns/admin/by-user/{user_id}` | Admin: list campaigns owned by a user (read-only, minimal fields) | admin | campaigns: read | — |
| GET | `/api/campaigns/calendar/subscription` | Get the caller's calendar subscription URLs |  | — | `campaigns calendar subscription get` ✅ |
| POST | `/api/campaigns/calendar/subscription` | Mint or rotate the caller's calendar feed token |  | — | `campaigns calendar subscription create` ✅ |
| DELETE | `/api/campaigns/calendar/subscription` | Revoke the caller's calendar feed token |  | — | `campaigns calendar subscription revoke` ✅ |
| GET | `/api/campaigns/calendar/{token}/all.ics` | ICS feed of every campaign the token's user belongs to |  | campaigns: read | not wrapped: feeds for calendar apps; subscription returns the URLs |
| GET | `/api/campaigns/calendar/{token}/{campaign_id}.ics` | ICS feed for a single campaign |  | campaigns: read | not wrapped: feeds for calendar apps; subscription returns the URLs |
| GET | `/api/campaigns/invites` | List the current user's pending campaign invitations |  | campaigns: read | `campaigns invites` ✅ |
| GET | `/api/campaigns/resources/search` | Search books, maps, and tokens by name |  | campaigns: read | not wrapped: `search` finds the same items; their ids are what `resources add` takes |
| GET | `/api/campaigns/resources/suggested/{system_id}` | Suggested resources (system books) for the create wizard |  | campaigns: read | not wrapped: `systems books list --category core` gives the same set |
| GET | `/api/campaigns/{campaign_id}` | Get a campaign |  | campaigns: read | `campaigns get` ✅ |
| PATCH | `/api/campaigns/{campaign_id}` | Update a campaign |  | campaigns: write | `campaigns update` ✅ |
| DELETE | `/api/campaigns/{campaign_id}` | Delete a campaign |  | campaigns: write | `campaigns delete` ✅ |
| PUT | `/api/campaigns/{campaign_id}/archive` | Archive or unarchive a campaign |  | campaigns: write | `campaigns archive` / `unarchive` ✅ |
| GET | `/api/campaigns/{campaign_id}/availability` | Get availability chart for upcoming sessions |  | campaigns: read | `campaigns availability get` ✅ |
| PUT | `/api/campaigns/{campaign_id}/availability/{session_date}` | Set availability for a session date |  | campaigns: write | `campaigns availability set` ✅ |
| PUT | `/api/campaigns/{campaign_id}/availability/{session_date}/cancel` | GM: cancel or uncancel a session date |  | campaigns: write | `campaigns availability toggle-cancel` ✅ |
| POST | `/api/campaigns/{campaign_id}/banner` | Upload campaign banner |  | campaigns: write | `campaigns banner upload` ✅ |
| GET | `/api/campaigns/{campaign_id}/banner` | Get campaign banner image |  | campaigns: read | `campaigns banner get` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/banner` | Remove campaign banner |  | campaigns: write | `campaigns banner delete` ✅ |
| PUT | `/api/campaigns/{campaign_id}/banner/focus` | Set the banner focal point |  | campaigns: write | `campaigns banner focus` ✅ |
| POST | `/api/campaigns/{campaign_id}/banner/from-source` | Set the banner from an existing image |  | campaigns: write | `campaigns banner from-source` ✅ |
| GET | `/api/campaigns/{campaign_id}/calendar.ics` | Download a campaign's schedule as an .ics file |  | campaigns: read | `campaigns calendar download` ✅ |
| GET | `/api/campaigns/{campaign_id}/categories` | List categories (optionally filtered by kind) |  | campaigns: read | `campaigns categories list` ✅ |
| POST | `/api/campaigns/{campaign_id}/categories` | Create a category |  | campaigns: write | `campaigns categories create` ✅ |
| PUT | `/api/campaigns/{campaign_id}/categories/reorder` | Reorder categories |  | campaigns: write | `campaigns categories reorder` ✅ |
| PATCH | `/api/campaigns/{campaign_id}/categories/{category_id}` | Rename a category |  | campaigns: write | `campaigns categories update` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/categories/{category_id}` | Delete a category (mode: uncategorize \| delete_items) |  | campaigns: write | `campaigns categories delete` ✅ |
| POST | `/api/campaigns/{campaign_id}/convert-to-group` | Convert a personal campaign into a GM-run group campaign |  | campaigns: write | `campaigns convert-to-group` ✅ |
| GET | `/api/campaigns/{campaign_id}/eligible-members` | List users that can be invited |  | campaigns: read | `campaigns members eligible` ✅ |
| POST | `/api/campaigns/{campaign_id}/files` | Upload a campaign file (owner); links it as a resource |  | campaigns: write | `campaigns files upload` ✅ |
| GET | `/api/campaigns/{campaign_id}/files/{file_id}` | Download a campaign file (honours resource visibility) |  | campaigns: read | `campaigns files get` ✅ |
| PUT | `/api/campaigns/{campaign_id}/files/{file_id}/token` | Replace a campaign image with a new version of the token (owner) |  | campaigns: write | — |
| GET | `/api/campaigns/{campaign_id}/gm-screen` | Get the GM screen's panels |  | campaigns: read | `campaigns gm-screen get` ✅ |
| POST | `/api/campaigns/{campaign_id}/gm-screen/copy` | Copy another campaign's GM screen |  | campaigns: write | `campaigns gm-screen copy` ✅ |
| GET | `/api/campaigns/{campaign_id}/gm-screen/export` | Export the GM screen as a board document |  | campaigns: read | `campaigns gm-screen export` ✅ |
| POST | `/api/campaigns/{campaign_id}/gm-screen/import` | Put a board document on the GM screen |  | campaigns: write | `campaigns gm-screen import` ✅ |
| PUT | `/api/campaigns/{campaign_id}/gm-screen/layout` | Move and resize GM screen panels |  | campaigns: write | `campaigns gm-screen layout` ✅ |
| POST | `/api/campaigns/{campaign_id}/gm-screen/panels` | Add a panel to the GM screen |  | campaigns: write | `campaigns gm-screen panels create` ✅ |
| PATCH | `/api/campaigns/{campaign_id}/gm-screen/panels/{panel_id}` | Update a GM screen panel |  | campaigns: write | `campaigns gm-screen panels update` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/gm-screen/panels/{panel_id}` | Remove a GM screen panel |  | campaigns: write | `campaigns gm-screen panels delete` ✅ |
| GET | `/api/campaigns/{campaign_id}/gm-screen/party` | The party's characters and values for the GM screen |  | campaigns: read | `campaigns gm-screen party` ✅ |
| GET | `/api/campaigns/{campaign_id}/gm-screen/presets` | Browse community GM screen presets |  | campaigns: read | `campaigns gm-screen presets` ✅ |
| POST | `/api/campaigns/{campaign_id}/gm-screen/presets/apply` | Apply a community GM screen preset |  | campaigns: write | `campaigns gm-screen apply-preset` ✅ |
| POST | `/api/campaigns/{campaign_id}/gm-screen/reset` | End a scene or session, or rest: clear marked panels |  | campaigns: write | `campaigns gm-screen reset` ✅ |
| GET | `/api/campaigns/{campaign_id}/gm-screen/sources` | Other campaigns with a GM screen to copy |  | campaigns: read | `campaigns gm-screen sources` ✅ |
| POST | `/api/campaigns/{campaign_id}/guests` | Create a guest invite code for a GM campaign |  | — | `campaigns guests create` ✅ |
| GET | `/api/campaigns/{campaign_id}/guests` | List a campaign's guests and their invite codes |  | — | `campaigns guests list` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/guests/{member_id}` | Remove a guest (deletes the guest account) |  | campaigns: write | `campaigns guests remove` ✅ |
| POST | `/api/campaigns/{campaign_id}/guests/{member_id}/regenerate` | Regenerate a guest's invite code |  | — | `campaigns guests regenerate` ✅ |
| GET | `/api/campaigns/{campaign_id}/guests/{member_id}/share-template` | Get share text and links for a guest invite code |  | — | `campaigns guests share` ✅ |
| POST | `/api/campaigns/{campaign_id}/images` | Upload an image (owner); links it as an image resource for note embedding |  | campaigns: write | `campaigns files upload-image` ✅ |
| POST | `/api/campaigns/{campaign_id}/invite` | Invite a player to a GM campaign |  | campaigns: write | `campaigns members invite` ✅ |
| POST | `/api/campaigns/{campaign_id}/members/{member_id}/art` | Upload a member's character art |  | campaigns: write | `campaigns members art upload` ✅ |
| GET | `/api/campaigns/{campaign_id}/members/{member_id}/art` | Get a member's character art |  | campaigns: read | `campaigns members art get` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/members/{member_id}/art` | Remove a member's character art |  | campaigns: write | `campaigns members art delete` ✅ |
| POST | `/api/campaigns/{campaign_id}/members/{member_id}/sheet` | Upload a member's character sheet |  | campaigns: write | `campaigns members sheet upload` ✅ |
| GET | `/api/campaigns/{campaign_id}/members/{member_id}/sheet` | Download a member's character sheet |  | campaigns: read | `campaigns members sheet get` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/members/{member_id}/sheet` | Remove a member's character sheet |  | campaigns: write | `campaigns members sheet delete` ✅ |
| POST | `/api/campaigns/{campaign_id}/members/{member_id}/sheet/duplicate` | Duplicate a blank sheet into a member's slot |  | campaigns: write | `campaigns members sheet from-source` ✅ |
| POST | `/api/campaigns/{campaign_id}/members/{member_id}/token` | Upload a member's character token |  | campaigns: write | `campaigns members token upload` ✅ |
| GET | `/api/campaigns/{campaign_id}/members/{member_id}/token` | Get a member's character token |  | campaigns: read | `campaigns members token get` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/members/{member_id}/token` | Remove a member's character token |  | campaigns: write | `campaigns members token delete` ✅ |
| PATCH | `/api/campaigns/{campaign_id}/members/{user_id}` | Accept or decline an invitation |  | campaigns: write | `campaigns members update` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/members/{user_id}` | Remove a member |  | campaigns: write | `campaigns members remove` ✅ |
| POST | `/api/campaigns/{campaign_id}/owner/token` | Upload the campaign owner's token |  | campaigns: write | `campaigns owner token upload` ✅ |
| GET | `/api/campaigns/{campaign_id}/owner/token` | Get the campaign owner's token |  | campaigns: read | `campaigns owner token get` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/owner/token` | Remove the campaign owner's token |  | campaigns: write | `campaigns owner token delete` ✅ |
| PUT | `/api/campaigns/{campaign_id}/resource-group-order` | Set the resource panel's group display order (categories + type groups) |  | campaigns: write | `campaigns categories group-order` ✅ |
| GET | `/api/campaigns/{campaign_id}/resources` | List linked resources |  | campaigns: read | `campaigns resources list` ✅ |
| POST | `/api/campaigns/{campaign_id}/resources` | Link a resource to a campaign |  | campaigns: write | `campaigns resources add` ✅ |
| POST | `/api/campaigns/{campaign_id}/resources/bulk` | Link many resources at once |  | campaigns: write | `campaigns resources bulk` ✅ |
| PUT | `/api/campaigns/{campaign_id}/resources/reorder` | Reorder resources (drag-and-drop) |  | campaigns: write | `campaigns resources reorder` ✅ |
| PATCH | `/api/campaigns/{campaign_id}/resources/{resource_id}` | Update resource visibility/category |  | campaigns: write | `campaigns resources update` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/resources/{resource_id}` | Unlink a resource |  | campaigns: write | `campaigns resources remove` ✅ |
| GET | `/api/campaigns/{campaign_id}/schedule` | Get campaign schedule and next sessions |  | campaigns: read | `campaigns schedule get` ✅ |
| PUT | `/api/campaigns/{campaign_id}/schedule` | Create or update campaign schedule |  | campaigns: write | `campaigns schedule set` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/schedule` | Remove campaign schedule |  | campaigns: write | `campaigns schedule delete` ✅ |
| GET | `/api/campaigns/{campaign_id}/sessions` | List session notes |  | campaigns: read | not wrapped: legacy; rolled into session wiki pages on startup |
| POST | `/api/campaigns/{campaign_id}/sessions` | Create a session note |  | campaigns: write | not wrapped: legacy; rolled into session wiki pages on startup |
| GET | `/api/campaigns/{campaign_id}/sessions/search` | Search session notes |  | campaigns: read | not wrapped: legacy; rolled into session wiki pages on startup |
| GET | `/api/campaigns/{campaign_id}/sessions/{session_id}` | Get a session note with all notes |  | campaigns: read | not wrapped: legacy; rolled into session wiki pages on startup |
| PATCH | `/api/campaigns/{campaign_id}/sessions/{session_id}` | Update session title |  | campaigns: write | not wrapped: legacy; rolled into session wiki pages on startup |
| DELETE | `/api/campaigns/{campaign_id}/sessions/{session_id}` | Delete a session note |  | campaigns: write | not wrapped: legacy; rolled into session wiki pages on startup |
| PUT | `/api/campaigns/{campaign_id}/sessions/{session_id}/notes/gm` | Save GM notes (owner only) |  | campaigns: write | not wrapped: legacy; rolled into session wiki pages on startup |
| PUT | `/api/campaigns/{campaign_id}/sessions/{session_id}/notes/player` | Save own player note |  | campaigns: write | not wrapped: legacy; rolled into session wiki pages on startup |
| GET | `/api/campaigns/{campaign_id}/sheet-sources` | List blank sheets a member can duplicate |  | campaigns: read | `campaigns members sheet sources` ✅ |
| GET | `/api/campaigns/{campaign_id}/token-recipes/{kind}/{target_id}` | Get the token editor recipe a stored token was made with |  | campaigns: read | — |
| GET | `/api/campaigns/{campaign_id}/token-recipes/{kind}/{target_id}/source` | Get the device art a token recipe kept |  | campaigns: read | — |
| GET | `/api/campaigns/{campaign_id}/wiki` | List visible wiki pages |  | campaigns: read | `campaigns wiki list` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki` | Create a wiki page |  | campaigns: write | `campaigns wiki create` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/export` | Export campaign wiki (md zip or json bundle) |  | campaigns: read | `campaigns wiki export` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki/import` | Import wiki pages from a file or a picked folder |  | campaigns: write | `campaigns wiki import` ✅ |
| PUT | `/api/campaigns/{campaign_id}/wiki/reorder` | Reorder wiki pages (drag-and-drop) |  | campaigns: write | `campaigns wiki reorder` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/search` | Search wiki pages |  | campaigns: read | `campaigns wiki search` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/templates` | List the campaign's note templates |  | campaigns: read | `campaigns wiki templates list` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki/templates` | Write a new note template |  | campaigns: write | `campaigns wiki templates create` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/templates/browse` | Browse the community note-template catalogue |  | campaigns: read | `campaigns wiki templates catalogue` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki/templates/download/{template_id}` | Download a community note template into the campaign |  | campaigns: write | `campaigns wiki templates install` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki/templates/upload` | Add a note template from an uploaded .md file |  | campaigns: write | `campaigns wiki templates import` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/templates/{template_id}` | Get a note template incl. its body |  | campaigns: read | `campaigns wiki templates get` ✅ |
| PATCH | `/api/campaigns/{campaign_id}/wiki/templates/{template_id}` | Edit a note template |  | campaigns: write | `campaigns wiki templates update` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/wiki/templates/{template_id}` | Delete a note template |  | campaigns: write | `campaigns wiki templates delete` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/templates/{template_id}/export` | Export a note template as a .zip folder |  | campaigns: read | `campaigns wiki templates export` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki/templates/{template_id}/use` | Create a wiki page from a note template |  | campaigns: write | `campaigns wiki templates use` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/titles` | Wiki page titles for [[link]] autocomplete |  | campaigns: read | `campaigns wiki titles` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/trash` | List the wiki's trashed pages |  | campaigns: read | `campaigns wiki trash list` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/wiki/trash/{page_id}` | Delete a trashed wiki page for good |  | campaigns: write | `campaigns wiki trash delete` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki/trash/{page_id}/restore` | Restore a trashed wiki page |  | campaigns: write | `campaigns wiki trash restore` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/{page_id}` | Get a wiki page |  | campaigns: read | `campaigns wiki get` ✅ |
| PATCH | `/api/campaigns/{campaign_id}/wiki/{page_id}` | Update a wiki page |  | campaigns: write | `campaigns wiki update` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/wiki/{page_id}` | Delete a wiki page |  | campaigns: write | `campaigns wiki delete` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki/{page_id}/hide` | Hide a wiki page from your own view |  | campaigns: write | `campaigns wiki hide` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/wiki/{page_id}/hide` | Un-hide a wiki page you had hidden |  | campaigns: write | `campaigns wiki unhide` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/{page_id}/history` | List a wiki page's earlier versions |  | campaigns: read | `campaigns wiki history list` ✅ |
| GET | `/api/campaigns/{campaign_id}/wiki/{page_id}/history/{revision_id}` | Get one version of a wiki page |  | campaigns: read | `campaigns wiki history get` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki/{page_id}/history/{revision_id}/restore` | Restore a wiki page to one of its versions |  | campaigns: write | `campaigns wiki history restore` ✅ |
| POST | `/api/campaigns/{campaign_id}/wiki/{page_id}/pins` | Add a pin to a map page |  | campaigns: write | `campaigns wiki pins create` ✅ |
| PATCH | `/api/campaigns/{campaign_id}/wiki/{page_id}/pins/{pin_id}` | Move or edit a pin on a map page |  | campaigns: write | `campaigns wiki pins update` ✅ |
| DELETE | `/api/campaigns/{campaign_id}/wiki/{page_id}/pins/{pin_id}` | Remove a pin from a map page |  | campaigns: write | `campaigns wiki pins delete` ✅ |

## characters

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/characters` | List the user's characters |  | characters: read | — |
| POST | `/api/characters` | Create a character |  | characters: write | — |
| POST | `/api/characters/import` | Import a character from an exported file |  | characters: write | — |
| POST | `/api/characters/import/external` | Import a character from another tool's file or link |  | characters: write | — |
| GET | `/api/characters/importers` | List installed character importers |  | characters: read | — |
| DELETE | `/api/characters/importers/{importer_id}` | Remove a character importer you installed |  | characters: write | — |
| POST | `/api/characters/importers/{importer_id}/install` | Install a file-only character importer for yourself |  | characters: write | — |
| GET | `/api/characters/schemas` | List installed character schemas |  | characters: read | — |
| POST | `/api/characters/schemas` | Install a pasted character schema |  | characters: write | — |
| GET | `/api/characters/schemas/browse` | Browse the community sheet catalogue |  | characters: read | — |
| POST | `/api/characters/schemas/install/{sheet_id}` | Install a sheet from the catalogue |  | characters: write | — |
| GET | `/api/characters/schemas/updates` | Installed sheets the catalogue has a newer version of |  | characters: read | — |
| GET | `/api/characters/schemas/{schema_id}` | Get a schema and its document |  | characters: read | — |
| DELETE | `/api/characters/schemas/{schema_id}` | Uninstall a schema |  | characters: write | — |
| GET | `/api/characters/{character_id}` | Get a character with computed values |  | characters: read | — |
| PUT | `/api/characters/{character_id}` | Update a character |  | characters: write | — |
| DELETE | `/api/characters/{character_id}` | Delete a character |  | characters: write | — |
| GET | `/api/characters/{character_id}/export` | Export a character as a self-contained file |  | characters: read | — |
| POST | `/api/characters/{character_id}/images/{field}` | Set the picture an image field holds |  | characters: write | — |
| GET | `/api/characters/{character_id}/images/{field}` | An image field's picture |  | characters: read | — |
| DELETE | `/api/characters/{character_id}/images/{field}` | Remove an image field's picture |  | characters: write | — |
| POST | `/api/characters/{character_id}/portrait` | Set a character's portrait |  | characters: write | — |
| GET | `/api/characters/{character_id}/portrait` | A character's portrait image |  | characters: read | — |
| DELETE | `/api/characters/{character_id}/portrait` | Remove a character's portrait |  | characters: write | — |
| POST | `/api/characters/{character_id}/transfer` | Give a character to a player in a campaign you run |  | characters: write | — |

## codex

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/codex/books/{book_id}/compare` | Compare a book with Grimoire Codex DB | gm or admin | codex: read | — |
| DELETE | `/api/codex/books/{book_id}/link` | Unlink a book from Grimoire Codex DB | gm or admin | codex: write | — |
| POST | `/api/codex/books/{book_id}/submit` | Send a book to Grimoire Codex DB | gm or admin | codex: write | — |
| POST | `/api/codex/collection/sync` | Sync the Grimoire Codex DB collection | admin | codex: write | — |
| GET | `/api/codex/settings` | Get Grimoire Codex DB settings | admin | codex: read | — |
| PUT | `/api/codex/settings` | Update Grimoire Codex DB settings | admin | codex: write | — |
| GET | `/api/codex/status` | Grimoire Codex DB status | not guest | codex: read | — |
| GET | `/api/codex/systems/{system_id}/compare` | Compare a game system with Grimoire Codex DB | gm or admin | codex: read | — |
| DELETE | `/api/codex/systems/{system_id}/link` | Unlink a game system from Grimoire Codex DB | gm or admin | codex: write | — |
| POST | `/api/codex/systems/{system_id}/submit` | Send a game system to Grimoire Codex DB | gm or admin | codex: write | — |
| POST | `/api/codex/test` | Test the Grimoire Codex DB connection | admin | codex: write | — |

## compendium

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/compendium/search` | Search the compendium of every system you can see |  | systems: read | — |
| GET | `/api/systems/{system_id}/compendium` | A system's linked packs and sheets, and the content types they hold |  | systems: read | — |
| PUT | `/api/systems/{system_id}/compendium/links` | Link content packs and character sheets to a system (GM or admin) | gm or admin | systems: write | — |
| GET | `/api/systems/{system_id}/compendium/search` | Search every content type in a system's compendium |  | systems: read | — |
| GET | `/api/systems/{system_id}/compendium/{content_type}` | Browse one content type in a system's compendium |  | systems: read | — |
| GET | `/api/systems/{system_id}/compendium/{content_type}/{entry_id}` | One compendium entry |  | systems: read | — |

## content

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/content/packs` | List installed content packs |  | characters: read | — |
| POST | `/api/content/packs/reload` | Re-read content packs from disk (admin) | admin | characters: write | — |
| GET | `/api/content/{schema_id}/resolve` | Resolve many entry references at once |  | characters: read | — |
| GET | `/api/content/{schema_id}/types` | The content types a schema declares |  | characters: read | — |
| GET | `/api/content/{schema_id}/{content_type}` | Browse a content type |  | characters: read | — |
| GET | `/api/content/{schema_id}/{content_type}/{entry_id}` | One catalog entry |  | characters: read | — |

## downloads

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/downloads/archive` | Download an archive of files | not guest | downloads: read | `downloads archive` ✅ |

## duplicates

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| POST | `/api/duplicates/cancel-scan` | Stop a running duplicate scan | admin | duplicates: write | `duplicates cancel-scan` ✅ |
| GET | `/api/duplicates/compare` | Side-by-side comparison of two to four items | admin | duplicates: read | `duplicates compare` ✅ |
| POST | `/api/duplicates/describe` | Set the kind and label one version shows in the picker | admin | duplicates: write | — |
| POST | `/api/duplicates/dismiss` | Mark a group as not duplicates | admin | duplicates: write | `duplicates dismiss` ✅ |
| GET | `/api/duplicates/dismissals` | List dismissed groups | admin | duplicates: read | `duplicates dismissals` ✅ |
| DELETE | `/api/duplicates/dismissals/{dismissal_id}` | Undo a dismissal | admin | duplicates: write | `duplicates undismiss` ✅ |
| GET | `/api/duplicates/groups` | Candidate duplicate groups from the last scan | admin | duplicates: read | `duplicates groups` ✅ |
| DELETE | `/api/duplicates/items/{resource_type}/{item_id}` | Delete one duplicate record, and optionally its file | admin | duplicates: write | `duplicates delete` ✅ |
| POST | `/api/duplicates/link` | File items under a parent as its variants | admin | duplicates: write | `duplicates link` ✅ |
| POST | `/api/duplicates/merge` | Merge copies into one, moving everything that points at them | admin | duplicates: write | — |
| POST | `/api/duplicates/merge-batch` | Run several merges behind one confirmation | admin | duplicates: write | — |
| POST | `/api/duplicates/merge-metadata` | Copy metadata fields from one copy onto another | admin | duplicates: write | `duplicates merge-metadata` ✅ |
| POST | `/api/duplicates/promote` | Make a different copy the main version of an existing family | admin | duplicates: write | `duplicates promote` ✅ |
| POST | `/api/duplicates/scan` | Start a duplicate-detection scan | admin | duplicates: write | `duplicates scan` ✅ |
| GET | `/api/duplicates/scan-status` | Progress of the duplicate-detection scan | admin | duplicates: read | `duplicates scan-status` ✅ |
| POST | `/api/duplicates/unlink` | Promote variants back to standalone entries | admin | duplicates: write | `duplicates unlink` ✅ |
| GET | `/api/naming/variant-rules` | List the library's variant filename rules | admin | duplicates: read | — |
| PUT | `/api/naming/variant-rules` | Replace the library's variant filename rules | admin | duplicates: write | — |

## favorites

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/favorites` | List current user's favorites |  | personal: read | — |
| POST | `/api/favorites` | Add a favorite |  | personal: write | — |
| DELETE | `/api/favorites/{item_type}/{item_id}` | Remove a favorite |  | personal: write | — |

## files

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/files/browse` | List a library folder with indexing state | admin | files: read | `files browse` ✅ |
| GET | `/api/files/campaign-map-copies` | Campaigns that use a map a delete would remove, and whether each keeps a copy | admin | files: read | `files campaign-map-copies` ✅ |
| POST | `/api/files/delete` | Remove a file or folder from the index, or from disk | admin | files: write | `files delete` ✅ |
| POST | `/api/files/folder` | Create a folder, optionally as a container or NSFW | admin | files: write | `files folder create` ✅ |
| DELETE | `/api/files/folder` | Delete a folder, recursively when confirmed by name | admin | files: write | — |
| GET | `/api/files/folder/contents` | Report whether a folder holds content | admin | files: read | `files folder contents` ✅ |
| PUT | `/api/files/folder/markers` | Set a folder's container/NSFW markers | admin | files: write | `files folder markers` ✅ |
| POST | `/api/files/folder/scaffold` | Create the standard category folders in a system folder | admin | files: write | `files folder scaffold` ✅ |
| POST | `/api/files/move` | Move files or folders, preserving their metadata | admin | files: write | `files move` ✅ |
| POST | `/api/files/rename` | Rename a file or folder on disk | admin | files: write | `files rename` ✅ |
| POST | `/api/files/upload` | Upload a single file into a library folder | admin | files: write | `files upload` ✅ |
| POST | `/api/naming/apply-titles` | Set books' titles from their filenames | admin | files: write | — |
| GET | `/api/naming/folders` | List folder naming patterns | admin | files: read | — |
| PUT | `/api/naming/folders` | Set a folder's naming pattern | admin | files: write | — |
| DELETE | `/api/naming/folders` | Remove a folder's naming pattern | admin | files: write | — |
| POST | `/api/naming/preview` | Preview a naming pattern against the books it governs | admin | files: read | — |
| POST | `/api/naming/rename` | Rename books' files onto the folder's naming pattern | admin | files: write | — |

## leagues

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/leagues` | List your leagues |  | armies: read | `leagues list` ✅ |
| POST | `/api/leagues` | Create a league (GM/admin) | gm or admin | armies: write | `leagues create` ✅ |
| GET | `/api/leagues/{league_id}` | Get a league |  | armies: read | `leagues get` ✅ |
| PATCH | `/api/leagues/{league_id}` | Update a league |  | armies: write | `leagues update` ✅ |
| DELETE | `/api/leagues/{league_id}` | Delete a league |  | armies: write | `leagues delete` ✅ |
| GET | `/api/leagues/{league_id}/books` | Books shared with the league |  | armies: read | `leagues books list` ✅ |
| POST | `/api/leagues/{league_id}/books` | Share a book with the league (organiser) |  | armies: write | `leagues books add` ✅ |
| PUT | `/api/leagues/{league_id}/books/order` | Reorder the league's books (organiser) |  | armies: write | `leagues books reorder` ✅ |
| GET | `/api/leagues/{league_id}/books/search` | Find library books to share (organiser) |  | armies: read | `leagues books search` ✅ |
| PATCH | `/api/leagues/{league_id}/books/{resource_id}` | Change who a shared book reaches (organiser) |  | armies: write | `leagues books update` ✅ |
| DELETE | `/api/leagues/{league_id}/books/{resource_id}` | Stop sharing a book (organiser) |  | armies: write | `leagues books remove` ✅ |
| GET | `/api/leagues/{league_id}/eligible-members` | Users the organiser can add |  | armies: read | `leagues eligible` ✅ |
| POST | `/api/leagues/{league_id}/games` | Log a game |  | armies: write | `leagues games create` ✅ |
| PUT | `/api/leagues/{league_id}/games/{game_id}` | Edit a game |  | armies: write | `leagues games update` ✅ |
| DELETE | `/api/leagues/{league_id}/games/{game_id}` | Delete a game |  | armies: write | `leagues games delete` ✅ |
| GET | `/api/leagues/{league_id}/guests` | List the league's guests |  | — | `leagues guests list` ✅ |
| POST | `/api/leagues/{league_id}/guests` | Invite a guest |  | — | `leagues guests create` ✅ |
| DELETE | `/api/leagues/{league_id}/guests/{user_id}` | Remove a guest from the league |  | armies: write | `leagues guests remove` ✅ |
| POST | `/api/leagues/{league_id}/guests/{user_id}/regenerate` | Give a guest a new code |  | — | `leagues guests regenerate` ✅ |
| GET | `/api/leagues/{league_id}/guests/{user_id}/share` | Invite text for a guest's code |  | — | `leagues guests share` ✅ |
| POST | `/api/leagues/{league_id}/members` | Add a member |  | armies: write | `leagues members add` ✅ |
| DELETE | `/api/leagues/{league_id}/members/{user_id}` | Remove a member, or leave |  | armies: write | `leagues members remove` ✅ |
| PUT | `/api/leagues/{league_id}/members/{user_id}/army` | Register the army a member plays |  | armies: write | `leagues members army` ✅ |

## library

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/about` | Build information |  | library: read | 🔒 24-hour version check (all commands), forced at login |
| POST | `/api/cancel-scan` | Cancel running scan | admin | library: write | `library cancel-scan` ✅ |
| GET | `/api/changelog` | Release changelog |  | library: read | — |
| GET | `/api/latest-release` | Latest published release |  | library: read | — |
| POST | `/api/maintenance/cleanup-missing` | Remove DB entries for missing files | admin | library: write | `library cleanup-missing` ✅ |
| GET | `/api/maintenance/cleanup-missing/preview` | Preview which DB entries a cleanup would remove | admin | library: read | — |
| POST | `/api/rescan` | Rescan and reindex library | admin | library: write | `library rescan` ✅ |
| GET | `/api/scan-status` | Scan status | admin | library: read | `library scan-status` ✅ |

## logs

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/logs` | Application logs | admin | logs: read | `logs` ✅ |

## lookups

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/dice-materials` | List all dice/materials | not guest | lookups: read | `dice-materials list` ✅ |
| POST | `/api/dice-materials` | Create a custom dice/material (admin) | admin | lookups: write | `dice-materials create` ✅ |
| DELETE | `/api/dice-materials/{material_id}` | Delete a dice/material (admin; blocked if in use unless force=true) | admin | lookups: write | `dice-materials delete` ✅ |
| GET | `/api/genres` | List all genres (tiered) | not guest | lookups: read | `genres list` ✅ |
| POST | `/api/genres` | Create a custom genre (admin) | admin | lookups: write | `genres create` ✅ |
| DELETE | `/api/genres/{genre_id}` | Delete a genre (admin; blocked if in use unless force=true) | admin | lookups: write | `genres delete` ✅ |
| GET | `/api/licenses` | List all licenses | not guest | lookups: read | `licenses list` ✅ |
| POST | `/api/licenses` | Create a custom license (admin) | admin | lookups: write | `licenses create` ✅ |
| DELETE | `/api/licenses/{license_id}` | Delete a license (admin; blocked if in use unless force=true) | admin | lookups: write | `licenses delete` ✅ |
| GET | `/api/parent-systems` | List all parent systems | not guest | lookups: read | `parent-systems list` ✅ |
| POST | `/api/parent-systems` | Create a custom parent system (admin) | admin | lookups: write | `parent-systems create` ✅ |
| DELETE | `/api/parent-systems/{parent_id}` | Delete a parent system (admin; blocked if in use unless force=true) | admin | lookups: write | `parent-systems delete` ✅ |
| GET | `/api/system-families` | List all system families | not guest | lookups: read | `system-families list` ✅ |
| POST | `/api/system-families` | Create a custom system family (admin) | admin | lookups: write | `system-families create` ✅ |
| DELETE | `/api/system-families/{family_id}` | Delete a system family (admin; blocked if in use unless force=true) | admin | lookups: write | `system-families delete` ✅ |

## maintenance

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/health` | Liveness/readiness probe |  | maintenance: read | — |
| POST | `/api/maintenance/sidecars/export` | Write metadata sidecars for the whole library | admin | maintenance: write | `sidecars export` ✅ |
| GET | `/api/maintenance/sidecars/settings` | Read metadata sidecar export settings | admin | maintenance: read | `sidecars settings get` ✅ |
| PUT | `/api/maintenance/sidecars/settings` | Configure metadata sidecar export | admin | maintenance: write | `sidecars settings set` ✅ |

## maps

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/map-folders` | List map folders | not guest | maps: read | `maps folders list` ✅ |
| PATCH | `/api/map-folders` | Set tags on a map folder | gm or admin | maps: write | `maps folders set` ✅ |
| POST | `/api/map-folders/bulk` | Bulk set map folder tags | gm or admin | maps: write | `maps folders batch-set` ✅ |
| GET | `/api/maps` | List maps | not guest | maps: read | `maps list` ✅ |
| POST | `/api/maps/bulk` | Bulk update maps | gm or admin | maps: write | `maps batch-update` ✅ |
| POST | `/api/maps/bulk/tags` | Bulk add tags to maps | gm or admin | maps: write | `maps batch-tag` ✅ |
| GET | `/api/maps/groups` | Folders holding matching maps | not guest | maps: read | `maps folder-counts` ✅ |
| GET | `/api/maps/index` | Where each letter starts in the flat list | not guest | maps: read | `maps index` ✅ |
| GET | `/api/maps/{map_id}` | Get a map |  | maps: read | `maps get` ✅ |
| PATCH | `/api/maps/{map_id}` | Update map metadata | gm or admin | maps: write | `maps update` ✅ |
| POST | `/api/maps/{map_id}/export` | Export map pages or cut-outs |  | maps: read | — |
| GET | `/api/maps/{map_id}/export.uvtt` | Export a map as Universal VTT |  | maps: read | `maps vtt export` ✅ |
| POST | `/api/maps/{map_id}/export/save` | Save a map export into the library | admin | maps: write | — |
| GET | `/api/maps/{map_id}/file` | Download map file |  | maps: read | `maps file` ✅ |
| GET | `/api/maps/{map_id}/otfbm` | OTFBM setup for a map |  | maps: read | — |
| GET | `/api/maps/{map_id}/otfbm/image` | Export a map as an OTFBM background |  | maps: read | — |
| GET | `/api/maps/{map_id}/page/{page_num}` | Render a map page |  | maps: read | `maps page` ✅ |
| GET | `/api/maps/{map_id}/page/{page_num}/shapes` | Suggest cut-outs on a map page |  | maps: read | — |
| GET | `/api/maps/{map_id}/page/{page_num}/size` | Get a map page's size |  | maps: read | — |
| GET | `/api/maps/{map_id}/thumbnail` | Map thumbnail |  | maps: read | `maps thumbnail` ✅ |
| GET | `/api/maps/{map_id}/vtt/authoring` | Get authored Universal VTT geometry |  | maps: read | — |
| PUT | `/api/maps/{map_id}/vtt/authoring` | Replace authored Universal VTT geometry | gm or admin | maps: write | — |
| GET | `/api/maps/{map_id}/vtt/data` | Universal VTT grid and feature data |  | maps: read | `maps vtt data` ✅ |
| GET | `/api/maps/{map_id}/vtt/image` | Universal VTT map image |  | maps: read | `maps vtt image` ✅ |

## models

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/model-folders` | List model folders | not guest | models: read | `models folders list` ✅ |
| PATCH | `/api/model-folders` | Set tags on a model folder | gm or admin | models: write | `models folders set` ✅ |
| POST | `/api/model-folders/bulk` | Bulk set model folder tags | gm or admin | models: write | `models folders batch-set` ✅ |
| GET | `/api/models` | List 3D models | not guest | models: read | `models list` ✅ |
| POST | `/api/models/bulk` | Bulk update models | gm or admin | models: write | `models batch-update` ✅ |
| POST | `/api/models/bulk/tags` | Bulk add tags to models | gm or admin | models: write | `models batch-tag` ✅ |
| GET | `/api/models/groups` | Folders holding matching 3D models | not guest | models: read | `models folder-counts` ✅ |
| GET | `/api/models/index` | Where each letter starts in the flat list | not guest | models: read | `models index` ✅ |
| GET | `/api/models/{model_id}` | Get a 3D model |  | models: read | `models get` ✅ |
| PATCH | `/api/models/{model_id}` | Update model metadata | gm or admin | models: write | `models update` ✅ |
| GET | `/api/models/{model_id}/file` | Download model file |  | models: read | `models file` ✅ |
| GET | `/api/models/{model_id}/thumbnail` | Model thumbnail |  | models: read | `models thumbnail` ✅ |

## oauth

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/oauth/requests/{request_id}` | Describe a pending MCP sign-in request |  | — | — |
| POST | `/api/oauth/requests/{request_id}/approve` | Approve a pending MCP sign-in request |  | — | — |
| POST | `/api/oauth/requests/{request_id}/deny` | Deny a pending MCP sign-in request |  | — | — |

## pins

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/pins` | List the user's pins |  | personal: read | `pins list` ✅ |
| POST | `/api/pins` | Pin a folder or game system |  | personal: write | `pins add` ✅ |
| DELETE | `/api/pins/{pin_id}` | Unpin |  | personal: write | `pins remove` ✅ |

## rulesets

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/rulesets` | List rulesets this user can read |  | characters: read | — |
| POST | `/api/rulesets` | Create a ruleset for a campaign, or for the server |  | characters: write | — |
| GET | `/api/rulesets/installable` | Content packs that can be imported into a ruleset |  | characters: read | — |
| GET | `/api/rulesets/packs/browse` | Browse the community catalogue of content packs |  | characters: read | — |
| POST | `/api/rulesets/packs/install/{pack_id}` | Install a content pack from the catalogue (admin) |  | characters: write | — |
| DELETE | `/api/rulesets/packs/{pack_id}` | Uninstall a content pack (admin) |  | characters: write | — |
| GET | `/api/rulesets/{ruleset_id}` | One ruleset |  | characters: read | — |
| PUT | `/api/rulesets/{ruleset_id}` | Rename a ruleset or change its credit |  | characters: write | — |
| DELETE | `/api/rulesets/{ruleset_id}` | Delete a ruleset and its entries |  | characters: write | — |
| GET | `/api/rulesets/{ruleset_id}/entries` | A ruleset's entries |  | characters: read | — |
| POST | `/api/rulesets/{ruleset_id}/entries` | Write an entry |  | characters: write | — |
| GET | `/api/rulesets/{ruleset_id}/entries/{entry_row_id}` | One entry |  | characters: read | — |
| PUT | `/api/rulesets/{ruleset_id}/entries/{entry_row_id}` | Edit an entry |  | characters: write | — |
| DELETE | `/api/rulesets/{ruleset_id}/entries/{entry_row_id}` | Delete an entry |  | characters: write | — |
| GET | `/api/rulesets/{ruleset_id}/export` | Export a ruleset |  | characters: read | — |
| POST | `/api/rulesets/{ruleset_id}/fork` | Copy a catalogue entry into this ruleset |  | characters: write | — |
| POST | `/api/rulesets/{ruleset_id}/import` | Import content into a ruleset |  | characters: write | — |

## saved-filters

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/saved-filters` | List the user's saved filters |  | personal: read | — |
| POST | `/api/saved-filters` | Create/overwrite a saved filter |  | personal: write | — |
| PATCH | `/api/saved-filters/{filter_id}` | Rename, re-save state, or set default |  | personal: write | — |
| DELETE | `/api/saved-filters/{filter_id}` | Delete a saved filter |  | personal: write | — |

## search

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/search` | Full-text search | not guest | search: read | `search` ✅ |
| GET | `/api/search/fields` | Searchable fields | not guest | search: read | `search fields` ✅ |

## settings

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/settings` | Get app settings | admin | settings: read | — |
| PATCH | `/api/settings` | Update app settings | admin | settings: write | — |
| GET | `/api/settings/folder-access` | List folder access restrictions | admin | settings: read | `files folder access list` ✅ |
| PUT | `/api/settings/folder-access` | Restrict a folder | admin | settings: write | `files folder access set` ✅ |
| DELETE | `/api/settings/folder-access` | Lift a folder's restriction | admin | settings: write | `files folder access remove` ✅ |
| POST | `/api/settings/oidc-button-icon` | Upload the OIDC login-button icon | admin | — | — |
| DELETE | `/api/settings/oidc-button-icon` | Remove the OIDC login-button icon | admin | — | — |
| GET | `/api/settings/ui` | UI settings (any authenticated user) |  | settings: read | — |

## share

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/share/{token}` | Fetch a shared item |  | — | — |
| GET | `/api/share/{token}/meta` | Describe a share link |  | — | — |
| POST | `/api/share/{token}/unlock` | Unlock a password-protected share link |  | — | — |
| GET | `/api/share/{token}/{filename}` | Fetch a shared item by filename |  | — | — |

## share-links

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/share-links` | List my share links | not guest | share-links: read | — |
| POST | `/api/share-links` | Create a share link | not guest | share-links: write | — |
| GET | `/api/share-links/all` | List every share link | admin | — | — |
| GET | `/api/share-links/permission` | Whether I may create share links | not guest | share-links: read | — |
| GET | `/api/share-links/users/{user_id}` | List a user's share links | admin | — | — |
| PATCH | `/api/share-links/{link_id}` | Change a share link | not guest | share-links: write | — |
| DELETE | `/api/share-links/{link_id}` | Delete a share link | not guest | share-links: write | — |
| POST | `/api/share-links/{link_id}/revoke` | Revoke a share link | not guest | share-links: write | — |

## stats

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/stats` | Library statistics | not guest | stats: read | `library stats` ✅ |

## systems

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/systems` | List all game systems | not guest | systems: read | `systems list` ✅ |
| POST | `/api/systems/bulk` | Bulk update game systems | gm or admin | systems: write | `systems batch-update` ✅ |
| POST | `/api/systems/bulk/tags` | Bulk add tags to game systems | gm or admin | systems: write | `systems batch-tag` ✅ |
| GET | `/api/systems/{system_id}` | Get a game system | not guest | systems: read | `systems get` ✅ |
| PATCH | `/api/systems/{system_id}` | Update game system metadata | gm or admin | systems: write | `systems update` ✅ |
| DELETE | `/api/systems/{system_id}` | Delete an empty game system | gm or admin | systems: write | `systems delete` ✅ |
| GET | `/api/systems/{system_id}/book-facets` | Filter options for a system's shelf | not guest | systems: read | `systems books facets` ✅ |
| GET | `/api/systems/{system_id}/book-folders` | List book folders | not guest | systems: read | `systems books folders list` ✅ |
| PATCH | `/api/systems/{system_id}/book-folders` | Set tags on a book folder | gm or admin | systems: write | `systems books folders set` ✅ |
| DELETE | `/api/systems/{system_id}/book-folders` | Delete a book folder | gm or admin | systems: write | `systems books folders delete` ✅ |
| GET | `/api/systems/{system_id}/book-groups` | Folders on a system's shelf | not guest | systems: read | `systems books folder-counts` ✅ |
| GET | `/api/systems/{system_id}/books` | A page of a system's books | not guest | systems: read | `systems books list` ✅ |
| GET | `/api/systems/{system_id}/cover` | System cover image | not guest | systems: read | `systems cover get` ✅ |
| POST | `/api/systems/{system_id}/cover` | Upload a system cover | gm or admin | systems: write | `systems cover upload` ✅ |
| DELETE | `/api/systems/{system_id}/cover` | Remove an uploaded system cover | gm or admin | systems: write | `systems cover delete` ✅ |
| POST | `/api/systems/{system_id}/cover/from-source` | Set a system cover from an existing image | gm or admin | systems: write | `systems cover from-source` ✅ |
| GET | `/api/systems/{system_id}/factions` | List a wargame system's factions | not guest | systems: read | `systems factions` ✅ |
| POST | `/api/systems/{system_id}/metadata-fetch` | Fetch metadata for review | gm or admin | systems: read | `systems metadata-fetch` ✅ |
| POST | `/api/systems/{system_id}/metadata-search` | Search a metadata source | gm or admin | systems: read | `systems metadata-search` ✅ |
| GET | `/api/systems/{system_id}/metadata-sources` | List metadata sources | gm or admin | systems: read | `systems metadata-sources` ✅ |

## tags

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/tags` | List tags | not guest | tags: read | `tags list` ✅ |
| POST | `/api/tags` | Create a tag | gm or admin | tags: write | `tags create` ✅ |
| PATCH | `/api/tags/{internal}` | Rename a tag's display value | gm or admin | tags: write | `tags rename` ✅ |
| DELETE | `/api/tags/{internal}` | Delete a tag | gm or admin | tags: write | `tags delete` ✅ |
| GET | `/api/tags/{internal}/folder-items` | Items inside a tagged folder | not guest | tags: read | `tags folder-items` ✅ |
| GET | `/api/tags/{internal}/items` | Items carrying a tag | not guest | tags: read | `tags items` ✅ |
| POST | `/api/tags/{internal}/merge` | Merge a tag into another | gm or admin | tags: write | `tags merge` ✅ |

## themes

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/themes` | List installed themes |  | personal: read | — |
| POST | `/api/themes` | Install a pasted or uploaded theme |  | personal: write | — |
| GET | `/api/themes/browse` | Browse the community catalogue |  | personal: read | — |
| POST | `/api/themes/install/{theme_id}` | Install a theme from the catalogue |  | personal: write | — |
| PUT | `/api/themes/selection` | Set the active mode and theme |  | personal: write | — |
| DELETE | `/api/themes/{theme_id}` | Uninstall a theme |  | personal: write | — |

## token-frames

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/token-frames` | List token frames | not guest | tokens: read | — |
| GET | `/api/token-frames/{frame_id}/file` | Serve a token frame image | not guest | tokens: read | — |

## tokens

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/token-folders` | List token folders | not guest | tokens: read | `tokens folders list` ✅ |
| PATCH | `/api/token-folders` | Set tags on a token folder | gm or admin | tokens: write | `tokens folders set` ✅ |
| POST | `/api/token-folders/bulk` | Bulk set token folder tags | gm or admin | tokens: write | `tokens folders batch-set` ✅ |
| GET | `/api/tokens` | List tokens | not guest | tokens: read | `tokens list` ✅ |
| POST | `/api/tokens/bulk` | Bulk update tokens | gm or admin | tokens: write | `tokens batch-update` ✅ |
| POST | `/api/tokens/bulk/tags` | Bulk add tags to tokens | gm or admin | tokens: write | `tokens batch-tag` ✅ |
| GET | `/api/tokens/groups` | Folders holding matching tokens | not guest | tokens: read | `tokens folder-counts` ✅ |
| GET | `/api/tokens/index` | Where each letter starts in the flat list | not guest | tokens: read | `tokens index` ✅ |
| GET | `/api/tokens/{token_id}` | Get a token |  | tokens: read | `tokens get` ✅ |
| PATCH | `/api/tokens/{token_id}` | Update token metadata | gm or admin | tokens: write | `tokens update` ✅ |
| GET | `/api/tokens/{token_id}/file` | Download token file |  | tokens: read | `tokens file` ✅ |
| GET | `/api/tokens/{token_id}/thumbnail` | Token thumbnail |  | tokens: read | `tokens thumbnail` ✅ |

## users

| Method | Path | Description | Perm | Key | CLI |
|--------|------|-------------|------|-----|-----|
| GET | `/api/users` | List all users | admin | users: read | — |
| POST | `/api/users` | Create a user | admin | users: write | — |
| GET | `/api/users/guests` | List guest accounts | admin | users: read | — |
| DELETE | `/api/users/me` | Delete own account |  | — | — |
| GET | `/api/users/me/opds` | Get OPDS feed status |  | — | — |
| DELETE | `/api/users/me/opds` | Revoke OPDS token |  | — | — |
| POST | `/api/users/me/opds/generate` | Generate/regenerate OPDS token |  | — | — |
| PATCH | `/api/users/me/password` | Change own password |  | — | — |
| PATCH | `/api/users/me/preferences` | Update own preferences |  | users: write | — |
| PATCH | `/api/users/{user_id}` | Update user role or password | admin | users: write | — |
| DELETE | `/api/users/{user_id}` | Delete a user | admin | users: write | — |
| GET | `/api/users/{user_id}/access-grants` | List a user's access grants | admin | users: read | — |
| POST | `/api/users/{user_id}/access-grants` | Grant a user access to a restricted system or book | admin | users: write | — |
| DELETE | `/api/users/{user_id}/access-grants/{grant_id}` | Revoke an access grant | admin | users: write | — |
| POST | `/api/users/{user_id}/convert` | Convert a guest to a permanent user | admin | users: write | — |
| POST | `/api/users/{user_id}/merge` | Merge guest accounts into one account | admin | users: write | — |
