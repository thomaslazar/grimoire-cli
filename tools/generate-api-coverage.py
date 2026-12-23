#!/usr/bin/env python3
"""Regenerate docs/grimoire-api-coverage.md from the live spec and the upstream source.

Two inputs, both required:

  the local stack's /api/openapi.json   paths, methods, summaries — fetched from
                               the running container, which pins the exact
                               release this CLI targets. No snapshot file is kept
                               anywhere: a file has to be remembered and can be
                               stale, whereas the container cannot disagree with
                               itself. Start it first:
                                 docker compose -f docker/docker-compose.yml up -d --wait
  the same container's /app/backend   the router source, read for the role each
                               route requires. It comes from the container for
                               the same reason the spec does, and the reason is
                               stronger here: two inputs from one image cannot
                               disagree about which routes exist, whereas a
                               source tree pinned to a different version resolves
                               every route it has never heard of to a blank Perm
                               cell — which this table's own legend reads as "any
                               authenticated user".

Roles are not in the spec: only 10 of 178 operations mention one in their
description, while the rest carry it as a FastAPI dependency at the route
registration (``dependencies=[Depends(require_not_guest)]``) or on the handler.
This script reads those registrations with ``ast`` so the Perm column is derived
rather than transcribed.

Usage: tools/generate-api-coverage.py [output-path]
"""
import ast
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import urllib.error
import urllib.request
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
SERVER = os.environ.get("GRIMOIRE_SERVER", "http://host.docker.internal:9481")
SPEC_URL = f"{SERVER}/api/openapi.json"
DEFAULT_OUT = REPO / "docs" / "grimoire-api-coverage.md"

# Commands that implement an operation, keyed by "METHOD /path". Update this in
# the same PR as any change to which endpoints the CLI calls.

def tested_range() -> str:
    """The supported server range, read from the constants that enforce it.

    The spec's own `info.version` is the build the table was generated from,
    which is a different thing: it tracks the stack the CLI develops against,
    while these constants track what the version gate actually accepts.
    """
    source = (REPO / "src" / "GrimoireCli" / "Api" / "GrimoireApiClient.cs").read_text(
        encoding="utf-8"
    )
    found = {}
    for name in ("MinSupportedVersion", "MaxTestedVersion"):
        match = re.search(rf'{name}\s*=\s*"([^"]+)"', source)
        if match is None:
            return "unknown"
        found[name] = match.group(1)
    low, high = found["MinSupportedVersion"], found["MaxTestedVersion"]
    return f"`{low}` only" if low == high else f"`{low}`-`{high}`"


def router_source() -> Path:
    """Extract the running stack's own backend tree to a temporary directory.

    Returns a root holding ``backend/``, the layout ``dependency_roles`` walks.
    """
    container = subprocess.run(
        ["docker", "compose", "-f", str(REPO / "docker" / "docker-compose.yml"), "ps", "-q", "grimoire"],
        capture_output=True, text=True,
    ).stdout.strip()
    if not container:
        sys.exit(
            "the grimoire container is not running — start the stack first:\n"
            "  docker compose -f docker/docker-compose.yml up -d --wait"
        )
    root = Path(tempfile.mkdtemp(prefix="grimoire-routers-"))
    copy = subprocess.run(
        ["docker", "cp", f"{container}:/app/backend", str(root / "backend")],
        capture_output=True, text=True,
    )
    if copy.returncode != 0:
        sys.exit(f"could not read /app/backend from the container: {copy.stderr.strip()}")
    return root

IMPLEMENTED = {
    "POST /api/auth/login": "`login` ✅",
    "POST /api/auth/refresh": "🔒 automatic session renewal (all commands)",
    "GET /api/auth/me": "`me` ✅",
    "GET /api/about": "🔒 24-hour version check (all commands), forced at login",
    "GET /api/systems": "`systems list` ✅",
    "GET /api/systems/{system_id}": "`systems get` ✅",
    "PATCH /api/systems/{system_id}": "`systems update` ✅",
    "POST /api/systems/bulk": "`systems batch-update` ✅",
    "POST /api/systems/bulk/tags": "`systems batch-tag` ✅",
    "DELETE /api/systems/{system_id}": "`systems delete` ✅",
    "GET /api/books": "`books list` ✅",
    "GET /api/books/{book_id}": "`books get` ✅",
    "PATCH /api/books/{book_id}": "`books update` ✅",
    "POST /api/books/bulk": "`books batch-update` ✅",
    "POST /api/books/bulk/tags": "`books batch-tag` ✅",
    "POST /api/books/{book_id}/reindex": "`books reindex` ✅",
    "POST /api/books/{book_id}/rescan": "`books rescan` ✅",
    "POST /api/rescan": "`library rescan` ✅",
    "GET /api/scan-status": "`library scan-status` ✅",
    "POST /api/cancel-scan": "`library cancel-scan` ✅",
    "POST /api/maintenance/cleanup-missing": "`library cleanup-missing` ✅",
    "GET /api/maintenance/sidecars/settings": "`sidecars settings get` ✅",
    "PUT /api/maintenance/sidecars/settings": "`sidecars settings set` ✅",
    "POST /api/maintenance/sidecars/export": "`sidecars export` ✅",
    "GET /api/stats": "`library stats` ✅",
    "GET /api/addons": "`addons list` ✅",
    "POST /api/addons/refresh": "`addons refresh` ✅",
    "POST /api/addons/{addon_id}/install": "`addons install` ✅",
    "PATCH /api/addons/{addon_id}": "`addons update` ✅",
    "DELETE /api/addons/{addon_id}": "`addons uninstall` ✅",
    "POST /api/addons/update-all": "`addons upgrade-all` ✅",
    "PATCH /api/addons/settings": "`addons settings` ✅",
    "GET /api/addons/verify-index": "`addons verify-index` ✅",
    "GET /api/backups": "`backups list` ✅",
    "POST /api/backups": "`backups create` ✅",
    "GET /api/backups/settings": "`backups settings get` ✅",
    "PUT /api/backups/settings": "`backups settings set` ✅",
    "DELETE /api/backups/{backup_id}": "`backups delete` ✅",
    "GET /api/backups/{backup_id}/download": "`backups download` ✅",
    "GET /api/maps/index": "`maps index` ✅",
    "GET /api/tokens/index": "`tokens index` ✅",
    "GET /api/models/index": "`models index` ✅",
    "GET /api/audio/index": "`audio index` ✅",
    "GET /api/files/campaign-map-copies": "`files campaign-map-copies` ✅",
    "GET /api/books/{book_id}/systems": "`books links list` ✅",
    "POST /api/books/{book_id}/systems": "`books links add` ✅",
    "PATCH /api/books/{book_id}/systems/{system_id}": "`books links update` ✅",
    "DELETE /api/books/{book_id}/systems/{system_id}": "`books links remove` ✅",
    "GET /api/settings/folder-access": "`files folder access list` ✅",
    "PUT /api/settings/folder-access": "`files folder access set` ✅",
    "DELETE /api/settings/folder-access": "`files folder access remove` ✅",
    "GET /api/files/browse": "`files browse` ✅",
    "POST /api/files/upload": "`files upload` ✅",
    "POST /api/files/move": "`files move` ✅",
    "POST /api/files/rename": "`files rename` ✅",
    "POST /api/files/delete": "`files delete` ✅",
    "POST /api/files/folder": "`files folder create` ✅",
    "PUT /api/files/folder/markers": "`files folder markers` ✅",
    "POST /api/files/folder/scaffold": "`files folder scaffold` ✅",
    "GET /api/files/folder/contents": "`files folder contents` ✅",
    "GET /api/maps": "`maps list` ✅",
    "GET /api/maps/groups": "`maps folder-counts` ✅",
    "GET /api/maps/{map_id}": "`maps get` ✅",
    "GET /api/maps/{map_id}/thumbnail": "`maps thumbnail` ✅",
    "GET /api/maps/{map_id}/file": "`maps file` ✅",
    "GET /api/maps/{map_id}/page/{page_num}": "`maps page` ✅",
    "GET /api/maps/{map_id}/vtt/image": "`maps vtt image` ✅",
    "GET /api/maps/{map_id}/vtt/data": "`maps vtt data` ✅",
    "GET /api/maps/{map_id}/export.uvtt": "`maps vtt export` ✅",
    "PATCH /api/maps/{map_id}": "`maps update` ✅",
    "POST /api/maps/bulk": "`maps batch-update` ✅",
    "POST /api/maps/bulk/tags": "`maps batch-tag` ✅",
    "GET /api/map-folders": "`maps folders list` ✅",
    "PATCH /api/map-folders": "`maps folders set` ✅",
    "POST /api/map-folders/bulk": "`maps folders batch-set` ✅",
    "GET /api/models": "`models list` ✅",
    "GET /api/models/groups": "`models folder-counts` ✅",
    "GET /api/models/{model_id}": "`models get` ✅",
    "GET /api/models/{model_id}/thumbnail": "`models thumbnail` ✅",
    "GET /api/models/{model_id}/file": "`models file` ✅",
    "PATCH /api/models/{model_id}": "`models update` ✅",
    "POST /api/models/bulk": "`models batch-update` ✅",
    "POST /api/models/bulk/tags": "`models batch-tag` ✅",
    "GET /api/model-folders": "`models folders list` ✅",
    "PATCH /api/model-folders": "`models folders set` ✅",
    "POST /api/model-folders/bulk": "`models folders batch-set` ✅",
    "GET /api/tokens": "`tokens list` ✅",
    "GET /api/tokens/groups": "`tokens folder-counts` ✅",
    "GET /api/tokens/{token_id}": "`tokens get` ✅",
    "GET /api/tokens/{token_id}/thumbnail": "`tokens thumbnail` ✅",
    "GET /api/tokens/{token_id}/file": "`tokens file` ✅",
    "PATCH /api/tokens/{token_id}": "`tokens update` ✅",
    "POST /api/tokens/bulk": "`tokens batch-update` ✅",
    "POST /api/tokens/bulk/tags": "`tokens batch-tag` ✅",
    "GET /api/token-folders": "`tokens folders list` ✅",
    "PATCH /api/token-folders": "`tokens folders set` ✅",
    "POST /api/token-folders/bulk": "`tokens folders batch-set` ✅",
    "GET /api/audio": "`audio list` ✅",
    "GET /api/audio/groups": "`audio folder-counts` ✅",
    "GET /api/audio/{audio_id}": "`audio get` ✅",
    "GET /api/audio/{audio_id}/artwork": "`audio artwork` ✅",
    "GET /api/audio/{audio_id}/cover": "`audio cover get` ✅",
    "POST /api/audio/{audio_id}/cover": "`audio cover upload` ✅",
    "DELETE /api/audio/{audio_id}/cover": "`audio cover delete` ✅",
    "POST /api/audio/{audio_id}/cover/from-source": "`audio cover from-source` ✅",
    "GET /api/audio/{audio_id}/file": "`audio file` ✅",
    "PATCH /api/audio/{audio_id}": "`audio update` ✅",
    "POST /api/audio/bulk": "`audio batch-update` ✅",
    "POST /api/audio/bulk/tags": "`audio batch-tag` ✅",
    "GET /api/audio-folders": "`audio folders list` ✅",
    "PATCH /api/audio-folders": "`audio folders set` ✅",
    "POST /api/audio-folders/bulk": "`audio folders batch-set` ✅",
    "GET /api/systems/{system_id}/metadata-sources": "`systems metadata-sources` ✅",
    "POST /api/systems/{system_id}/metadata-search": "`systems metadata-search` ✅",
    "POST /api/systems/{system_id}/metadata-fetch": "`systems metadata-fetch` ✅",
    "GET /api/books/{book_id}/metadata-sources": "`books metadata-sources` ✅",
    "POST /api/books/{book_id}/metadata-search": "`books metadata-search` ✅",
    "POST /api/books/{book_id}/metadata-fetch": "`books metadata-fetch` ✅",
    "GET /api/systems/{system_id}/cover": "`systems cover get` ✅",
    "POST /api/systems/{system_id}/cover": "`systems cover upload` ✅",
    "DELETE /api/systems/{system_id}/cover": "`systems cover delete` ✅",
    "POST /api/systems/{system_id}/cover/from-source": "`systems cover from-source` ✅",
    "GET /api/systems/{system_id}/books": "`systems books list` ✅",
    "GET /api/systems/{system_id}/book-groups": "`systems books folder-counts` ✅",
    "GET /api/systems/{system_id}/book-facets": "`systems books facets` ✅",
    "GET /api/systems/{system_id}/book-folders": "`systems books folders list` ✅",
    "PATCH /api/systems/{system_id}/book-folders": "`systems books folders set` ✅",
    "DELETE /api/systems/{system_id}/book-folders": "`systems books folders delete` ✅",
    "GET /api/books/{book_id}/thumbnail": "`books thumbnail` ✅",
    "POST /api/books/{book_id}/cover": "`books cover upload` ✅",
    "DELETE /api/books/{book_id}/cover": "`books cover delete` ✅",
    "POST /api/books/{book_id}/cover/from-source": "`books cover from-source` ✅",
    "GET /api/books/{book_id}/file": "`books file` ✅",
    "GET /api/books/{book_id}/page/{page_num}": "`books page` ✅",
    "GET /api/books/{book_id}/toc": "`books toc` ✅",
    "GET /api/books/{book_id}/page/{page_num}/text": "`books page-text` ✅",
    "GET /api/books/{book_id}/page/{page_num}/words": "`books page-words` ✅",
    "GET /api/genres": "`genres list` ✅",
    "POST /api/genres": "`genres create` ✅",
    "DELETE /api/genres/{genre_id}": "`genres delete` ✅",
    "GET /api/licenses": "`licenses list` ✅",
    "POST /api/licenses": "`licenses create` ✅",
    "DELETE /api/licenses/{license_id}": "`licenses delete` ✅",
    "GET /api/parent-systems": "`parent-systems list` ✅",
    "POST /api/parent-systems": "`parent-systems create` ✅",
    "DELETE /api/parent-systems/{parent_id}": "`parent-systems delete` ✅",
    "GET /api/system-families": "`system-families list` ✅",
    "POST /api/system-families": "`system-families create` ✅",
    "DELETE /api/system-families/{family_id}": "`system-families delete` ✅",
    "GET /api/dice-materials": "`dice-materials list` ✅",
    "POST /api/dice-materials": "`dice-materials create` ✅",
    "DELETE /api/dice-materials/{material_id}": "`dice-materials delete` ✅",
    "GET /api/search": "`search` ✅",
    "GET /api/search/fields": "`search fields` ✅",
    "GET /api/logs": "`logs` ✅",
    "GET /api/tags": "`tags list` ✅",
    "GET /api/tags/{internal}/items": "`tags items` ✅",
    "GET /api/tags/{internal}/folder-items": "`tags folder-items` ✅",
    "POST /api/tags": "`tags create` ✅",
    "PATCH /api/tags/{internal}": "`tags rename` ✅",
    "DELETE /api/tags/{internal}": "`tags delete` ✅",
    "POST /api/tags/{internal}/merge": "`tags merge` ✅",
    "POST /api/duplicates/link": "`duplicates link` ✅",
    "POST /api/duplicates/promote": "`duplicates promote` ✅",
    "POST /api/duplicates/unlink": "`duplicates unlink` ✅",
    "POST /api/duplicates/merge-metadata": "`duplicates merge-metadata` ✅",
    "DELETE /api/duplicates/items/{resource_type}/{item_id}": "`duplicates delete` ✅",
    "GET /api/duplicates/compare": "`duplicates compare` ✅",
    "POST /api/duplicates/scan": "`duplicates scan` ✅",
    "GET /api/duplicates/scan-status": "`duplicates scan-status` ✅",
    "POST /api/duplicates/cancel-scan": "`duplicates cancel-scan` ✅",
    "GET /api/duplicates/groups": "`duplicates groups` ✅",
    "POST /api/duplicates/dismiss": "`duplicates dismiss` ✅",
    "GET /api/duplicates/dismissals": "`duplicates dismissals` ✅",
    "DELETE /api/duplicates/dismissals/{dismissal_id}": "`duplicates undismiss` ✅",
    "GET /api/downloads/archive": "`downloads archive` ✅",
    "GET /api/campaigns": "`campaigns list` ✅",
    "POST /api/campaigns": "`campaigns create` ✅",
    "GET /api/campaigns/{campaign_id}": "`campaigns get` ✅",
    "PATCH /api/campaigns/{campaign_id}": "`campaigns update` ✅",
    "PUT /api/campaigns/{campaign_id}/archive": "`campaigns archive` / `unarchive` ✅",
    "POST /api/campaigns/{campaign_id}/convert-to-group": "`campaigns convert-to-group` ✅",
    "DELETE /api/campaigns/{campaign_id}": "`campaigns delete` ✅",
    "GET /api/campaigns/{campaign_id}/resources": "`campaigns resources list` ✅",
    "POST /api/campaigns/{campaign_id}/resources": "`campaigns resources add` ✅",
    "POST /api/campaigns/{campaign_id}/resources/bulk": "`campaigns resources bulk` ✅",
    "PATCH /api/campaigns/{campaign_id}/resources/{resource_id}": "`campaigns resources update` ✅",
    "DELETE /api/campaigns/{campaign_id}/resources/{resource_id}": "`campaigns resources remove` ✅",
    "PUT /api/campaigns/{campaign_id}/resources/reorder": "`campaigns resources reorder` ✅",
    "GET /api/campaigns/{campaign_id}/categories": "`campaigns categories list` ✅",
    "POST /api/campaigns/{campaign_id}/categories": "`campaigns categories create` ✅",
    "PATCH /api/campaigns/{campaign_id}/categories/{category_id}": "`campaigns categories update` ✅",
    "DELETE /api/campaigns/{campaign_id}/categories/{category_id}": "`campaigns categories delete` ✅",
    "PUT /api/campaigns/{campaign_id}/categories/reorder": "`campaigns categories reorder` ✅",
    "PUT /api/campaigns/{campaign_id}/resource-group-order": "`campaigns categories group-order` ✅",
    "POST /api/campaigns/{campaign_id}/files": "`campaigns files upload` ✅",
    "POST /api/campaigns/{campaign_id}/images": "`campaigns files upload-image` ✅",
    "GET /api/campaigns/{campaign_id}/banner": "`campaigns banner get` ✅",
    "POST /api/campaigns/{campaign_id}/banner": "`campaigns banner upload` ✅",
    "DELETE /api/campaigns/{campaign_id}/banner": "`campaigns banner delete` ✅",
    "POST /api/campaigns/{campaign_id}/banner/from-source": "`campaigns banner from-source` ✅",
    "PUT /api/campaigns/{campaign_id}/banner/focus": "`campaigns banner focus` ✅",
    "GET /api/campaigns/{campaign_id}/schedule": "`campaigns schedule get` ✅",
    "PUT /api/campaigns/{campaign_id}/schedule": "`campaigns schedule set` ✅",
    "DELETE /api/campaigns/{campaign_id}/schedule": "`campaigns schedule delete` ✅",
    "GET /api/campaigns/{campaign_id}/availability": "`campaigns availability get` ✅",
    "PUT /api/campaigns/{campaign_id}/availability/{session_date}": "`campaigns availability set` ✅",
    "PUT /api/campaigns/{campaign_id}/availability/{session_date}/cancel": "`campaigns availability toggle-cancel` ✅",
    "GET /api/campaigns/{campaign_id}/calendar.ics": "`campaigns calendar download` ✅",
    "GET /api/campaigns/calendar/subscription": "`campaigns calendar subscription get` ✅",
    "POST /api/campaigns/calendar/subscription": "`campaigns calendar subscription create` ✅",
    "DELETE /api/campaigns/calendar/subscription": "`campaigns calendar subscription revoke` ✅",
    "GET /api/campaigns/invites": "`campaigns invites` ✅",
    "GET /api/campaigns/{campaign_id}/eligible-members": "`campaigns members eligible` ✅",
    "POST /api/campaigns/{campaign_id}/invite": "`campaigns members invite` ✅",
    "PATCH /api/campaigns/{campaign_id}/members/{user_id}": "`campaigns members update` ✅",
    "DELETE /api/campaigns/{campaign_id}/members/{user_id}": "`campaigns members remove` ✅",
    "GET /api/campaigns/{campaign_id}/members/{member_id}/art": "`campaigns members art get` ✅",
    "POST /api/campaigns/{campaign_id}/members/{member_id}/art": "`campaigns members art upload` ✅",
    "DELETE /api/campaigns/{campaign_id}/members/{member_id}/art": "`campaigns members art delete` ✅",
    "GET /api/campaigns/{campaign_id}/members/{member_id}/token": "`campaigns members token get` ✅",
    "POST /api/campaigns/{campaign_id}/members/{member_id}/token": "`campaigns members token upload` ✅",
    "DELETE /api/campaigns/{campaign_id}/members/{member_id}/token": "`campaigns members token delete` ✅",
    "GET /api/campaigns/{campaign_id}/owner/token": "`campaigns owner token get` ✅",
    "POST /api/campaigns/{campaign_id}/owner/token": "`campaigns owner token upload` ✅",
    "DELETE /api/campaigns/{campaign_id}/owner/token": "`campaigns owner token delete` ✅",
    "GET /api/campaigns/{campaign_id}/members/{member_id}/sheet": "`campaigns members sheet get` ✅",
    "POST /api/campaigns/{campaign_id}/members/{member_id}/sheet": "`campaigns members sheet upload` ✅",
    "DELETE /api/campaigns/{campaign_id}/members/{member_id}/sheet": "`campaigns members sheet delete` ✅",
    "POST /api/campaigns/{campaign_id}/members/{member_id}/sheet/duplicate": "`campaigns members sheet from-source` ✅",
    "GET /api/campaigns/{campaign_id}/sheet-sources": "`campaigns members sheet sources` ✅",
    "GET /api/campaigns/{campaign_id}/guests": "`campaigns guests list` ✅",
    "POST /api/campaigns/{campaign_id}/guests": "`campaigns guests create` ✅",
    "POST /api/campaigns/{campaign_id}/guests/{member_id}/regenerate": "`campaigns guests regenerate` ✅",
    "DELETE /api/campaigns/{campaign_id}/guests/{member_id}": "`campaigns guests remove` ✅",
    "GET /api/campaigns/{campaign_id}/guests/{member_id}/share-template": "`campaigns guests share` ✅",
    "GET /api/campaigns/{campaign_id}/files/{file_id}": "`campaigns files get` ✅",
    "GET /api/campaigns/resources/search": "not wrapped: `search` finds the same items; their ids are what `resources add` takes",
    "GET /api/campaigns/resources/suggested/{system_id}": "not wrapped: `systems books list --category core` gives the same set",
    "GET /api/campaigns/{campaign_id}/sessions": "not wrapped: legacy; rolled into session wiki pages on startup",
    "POST /api/campaigns/{campaign_id}/sessions": "not wrapped: legacy; rolled into session wiki pages on startup",
    "GET /api/campaigns/{campaign_id}/sessions/search": "not wrapped: legacy; rolled into session wiki pages on startup",
    "GET /api/campaigns/{campaign_id}/sessions/{session_id}": "not wrapped: legacy; rolled into session wiki pages on startup",
    "PATCH /api/campaigns/{campaign_id}/sessions/{session_id}": "not wrapped: legacy; rolled into session wiki pages on startup",
    "DELETE /api/campaigns/{campaign_id}/sessions/{session_id}": "not wrapped: legacy; rolled into session wiki pages on startup",
    "PUT /api/campaigns/{campaign_id}/sessions/{session_id}/notes/gm": "not wrapped: legacy; rolled into session wiki pages on startup",
    "PUT /api/campaigns/{campaign_id}/sessions/{session_id}/notes/player": "not wrapped: legacy; rolled into session wiki pages on startup",
    "GET /api/campaigns/calendar/{token}/all.ics": "not wrapped: feeds for calendar apps; subscription returns the URLs",
    "GET /api/campaigns/calendar/{token}/{campaign_id}.ics": "not wrapped: feeds for calendar apps; subscription returns the URLs",
    "GET /api/campaigns/{campaign_id}/wiki": "`campaigns wiki list` ✅",
    "POST /api/campaigns/{campaign_id}/wiki": "`campaigns wiki create` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/search": "`campaigns wiki search` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/titles": "`campaigns wiki titles` ✅",
    "PUT /api/campaigns/{campaign_id}/wiki/reorder": "`campaigns wiki reorder` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/{page_id}": "`campaigns wiki get` ✅",
    "PATCH /api/campaigns/{campaign_id}/wiki/{page_id}": "`campaigns wiki update` ✅",
    "DELETE /api/campaigns/{campaign_id}/wiki/{page_id}": "`campaigns wiki delete` ✅",
    "POST /api/campaigns/{campaign_id}/wiki/{page_id}/hide": "`campaigns wiki hide` ✅",
    "DELETE /api/campaigns/{campaign_id}/wiki/{page_id}/hide": "`campaigns wiki unhide` ✅",
    "POST /api/campaigns/{campaign_id}/wiki/{page_id}/pins": "`campaigns wiki pins create` ✅",
    "PATCH /api/campaigns/{campaign_id}/wiki/{page_id}/pins/{pin_id}": "`campaigns wiki pins update` ✅",
    "DELETE /api/campaigns/{campaign_id}/wiki/{page_id}/pins/{pin_id}": "`campaigns wiki pins delete` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/{page_id}/history": "`campaigns wiki history list` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/{page_id}/history/{revision_id}": "`campaigns wiki history get` ✅",
    "POST /api/campaigns/{campaign_id}/wiki/{page_id}/history/{revision_id}/restore": "`campaigns wiki history restore` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/trash": "`campaigns wiki trash list` ✅",
    "POST /api/campaigns/{campaign_id}/wiki/trash/{page_id}/restore": "`campaigns wiki trash restore` ✅",
    "DELETE /api/campaigns/{campaign_id}/wiki/trash/{page_id}": "`campaigns wiki trash delete` ✅",
    "GET /api/campaigns/{campaign_id}/gm-screen": "`campaigns gm-screen get` ✅",
    "GET /api/campaigns/{campaign_id}/gm-screen/party": "`campaigns gm-screen party` ✅",
    "GET /api/campaigns/{campaign_id}/gm-screen/export": "`campaigns gm-screen export` ✅",
    "GET /api/campaigns/{campaign_id}/gm-screen/sources": "`campaigns gm-screen sources` ✅",
    "GET /api/campaigns/{campaign_id}/gm-screen/presets": "`campaigns gm-screen presets` ✅",
    "POST /api/campaigns/{campaign_id}/gm-screen/reset": "`campaigns gm-screen reset` ✅",
    "PUT /api/campaigns/{campaign_id}/gm-screen/layout": "`campaigns gm-screen layout` ✅",
    "POST /api/campaigns/{campaign_id}/gm-screen/import": "`campaigns gm-screen import` ✅",
    "POST /api/campaigns/{campaign_id}/gm-screen/copy": "`campaigns gm-screen copy` ✅",
    "POST /api/campaigns/{campaign_id}/gm-screen/presets/apply": "`campaigns gm-screen apply-preset` ✅",
    "POST /api/campaigns/{campaign_id}/gm-screen/panels": "`campaigns gm-screen panels create` ✅",
    "PATCH /api/campaigns/{campaign_id}/gm-screen/panels/{panel_id}": "`campaigns gm-screen panels update` ✅",
    "DELETE /api/campaigns/{campaign_id}/gm-screen/panels/{panel_id}": "`campaigns gm-screen panels delete` ✅",
    "GET /api/pins": "`pins list` ✅",
    "POST /api/pins": "`pins add` ✅",
    "DELETE /api/pins/{pin_id}": "`pins remove` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/export": "`campaigns wiki export` ✅",
    "POST /api/campaigns/{campaign_id}/wiki/import": "`campaigns wiki import` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/templates": "`campaigns wiki templates list` ✅",
    "POST /api/campaigns/{campaign_id}/wiki/templates": "`campaigns wiki templates create` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/templates/browse": "`campaigns wiki templates catalogue` ✅",
    "POST /api/campaigns/{campaign_id}/wiki/templates/download/{template_id}": "`campaigns wiki templates install` ✅",
    "POST /api/campaigns/{campaign_id}/wiki/templates/upload": "`campaigns wiki templates import` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/templates/{template_id}": "`campaigns wiki templates get` ✅",
    "PATCH /api/campaigns/{campaign_id}/wiki/templates/{template_id}": "`campaigns wiki templates update` ✅",
    "DELETE /api/campaigns/{campaign_id}/wiki/templates/{template_id}": "`campaigns wiki templates delete` ✅",
    "GET /api/campaigns/{campaign_id}/wiki/templates/{template_id}/export": "`campaigns wiki templates export` ✅",
    "POST /api/campaigns/{campaign_id}/wiki/templates/{template_id}/use": "`campaigns wiki templates use` ✅",
    "GET /api/armies": "`armies list` ✅",
    "POST /api/armies": "`armies create` ✅",
    "GET /api/armies/games": "`armies games` ✅",
    "GET /api/armies/games/{system_id}/factions": "`armies factions` ✅",
    "POST /api/armies/import": "`armies import` ✅",
    "PUT /api/armies/publication-links": "`armies publication-links set` ✅",
    "DELETE /api/armies/publication-links": "`armies publication-links remove` ✅",
    "GET /api/armies/publication-links/books": "`armies publication-links books` ✅",
    "GET /api/armies/{army_id}": "`armies get` ✅",
    "PATCH /api/armies/{army_id}": "`armies update` ✅",
    "DELETE /api/armies/{army_id}": "`armies delete` ✅",
    "GET /api/armies/{army_id}/export": "`armies export` ✅",
    "GET /api/armies/{army_id}/publications": "`armies publications` ✅",
    "PUT /api/armies/{army_id}/units/{unit_id}/progress": "`armies progress` ✅",
    "GET /api/leagues": "`leagues list` ✅",
    "POST /api/leagues": "`leagues create` ✅",
    "GET /api/leagues/{league_id}": "`leagues get` ✅",
    "PATCH /api/leagues/{league_id}": "`leagues update` ✅",
    "DELETE /api/leagues/{league_id}": "`leagues delete` ✅",
    "GET /api/leagues/{league_id}/books": "`leagues books list` ✅",
    "POST /api/leagues/{league_id}/books": "`leagues books add` ✅",
    "PUT /api/leagues/{league_id}/books/order": "`leagues books reorder` ✅",
    "GET /api/leagues/{league_id}/books/search": "`leagues books search` ✅",
    "PATCH /api/leagues/{league_id}/books/{resource_id}": "`leagues books update` ✅",
    "DELETE /api/leagues/{league_id}/books/{resource_id}": "`leagues books remove` ✅",
    "GET /api/leagues/{league_id}/eligible-members": "`leagues eligible` ✅",
    "POST /api/leagues/{league_id}/games": "`leagues games create` ✅",
    "PUT /api/leagues/{league_id}/games/{game_id}": "`leagues games update` ✅",
    "DELETE /api/leagues/{league_id}/games/{game_id}": "`leagues games delete` ✅",
    "GET /api/leagues/{league_id}/guests": "`leagues guests list` ✅",
    "POST /api/leagues/{league_id}/guests": "`leagues guests create` ✅",
    "DELETE /api/leagues/{league_id}/guests/{user_id}": "`leagues guests remove` ✅",
    "POST /api/leagues/{league_id}/guests/{user_id}/regenerate": "`leagues guests regenerate` ✅",
    "GET /api/leagues/{league_id}/guests/{user_id}/share": "`leagues guests share` ✅",
    "POST /api/leagues/{league_id}/members": "`leagues members add` ✅",
    "DELETE /api/leagues/{league_id}/members/{user_id}": "`leagues members remove` ✅",
    "PUT /api/leagues/{league_id}/members/{user_id}/army": "`leagues members army` ✅",
    "GET /api/systems/{system_id}/factions": "`systems factions` ✅",
}

ROLE_LABEL = {
    "require_admin": "admin",
    "require_gm_or_admin": "gm or admin",
    "require_not_guest": "not guest",
    "get_current_user": "",
    "get_current_user_optional": "",
}


HTTP_DECORATORS = {"get", "post", "patch", "put", "delete"}


def dependency_roles(source_root: Path) -> dict[tuple[str, str], str]:
    """Map "METHOD /prefix/path" to a role label, read from route registrations.

    Routers register in two styles and both are in use: ``add_api_route`` calls in
    a package's ``__init__.py``, and ``@router.post("/path")`` decorators on the
    handlers themselves (``POST /api/rescan`` is one of the latter).
    """
    roles: dict[tuple[str, str], str] = {}
    for package in sorted(p for p in (source_root / "backend" / "routers").iterdir() if p.is_dir()):
        handler_roles = handler_dependency_roles(package)
        for module in sorted(package.glob("*.py")):
            tree = ast.parse(module.read_text(encoding="utf-8"))
            prefixes = router_prefixes(tree)
            for node in ast.walk(tree):
                if isinstance(node, ast.Call) and getattr(node.func, "attr", "") == "add_api_route":
                    receiver = getattr(node.func.value, "id", "")
                    path = node.args[0].value if node.args and isinstance(node.args[0], ast.Constant) else None
                    handler = getattr(node.args[1], "id", "") if len(node.args) > 1 else ""
                    methods, role = [], None
                    for kw in node.keywords:
                        if kw.arg == "methods":
                            methods = [e.value for e in kw.value.elts if isinstance(e, ast.Constant)]
                        elif kw.arg == "dependencies":
                            role = first_dependency_name(kw.value)
                    if path is None:
                        continue
                    label = role_label(role or handler_roles.get(handler, ""))
                    suffix = prefixes.get(receiver, "") + path
                    for method in methods:
                        roles[(method, suffix)] = label
                elif isinstance(node, (ast.FunctionDef, ast.AsyncFunctionDef)):
                    for dec in node.decorator_list:
                        if not isinstance(dec, ast.Call):
                            continue
                        verb = getattr(dec.func, "attr", "")
                        if verb not in HTTP_DECORATORS or not dec.args:
                            continue
                        if not isinstance(dec.args[0], ast.Constant):
                            continue
                        role = None
                        for kw in dec.keywords:
                            if kw.arg == "dependencies":
                                role = first_dependency_name(kw.value)
                        label = role_label(role or handler_roles.get(node.name, ""))
                        receiver = getattr(dec.func.value, "id", "")
                        roles[(verb.upper(), prefixes.get(receiver, "") + dec.args[0].value)] = label
    return roles


def router_prefixes(tree: ast.Module) -> dict[str, str]:
    """Map each ``NAME = APIRouter(prefix=...)`` variable to its prefix.

    A module can declare several routers with different prefixes, so the prefix
    has to be tracked per variable rather than per file — ``library/core.py``
    declares an unprefixed ``router`` alongside a ``/api``-prefixed
    ``public_router``.
    """
    found: dict[str, str] = {}
    for node in ast.walk(tree):
        if not isinstance(node, ast.Assign) or not isinstance(node.value, ast.Call):
            continue
        if getattr(node.value.func, "id", "") != "APIRouter":
            continue
        prefix = ""
        for kw in node.value.keywords:
            if kw.arg == "prefix" and isinstance(kw.value, ast.Constant):
                prefix = kw.value.value
        for target in node.targets:
            if isinstance(target, ast.Name):
                found[target.id] = prefix
    return found


def api_key_permissions(source_root: Path) -> tuple[dict[str, str], frozenset[str]]:
    """Tag -> permission name, and the excluded tags, read from ``api_keys.py``.

    Reads ``PERMISSIONS`` (deriving the tag map ``TAG_PERMISSIONS`` is built
    from) and ``EXCLUDED_TAGS`` with ``ast`` rather than an import, so the Key column is derived from the same source the Perm column
    already reads roles from.
    """
    tree = ast.parse((source_root / "backend" / "api_keys.py").read_text(encoding="utf-8"))
    tag_permissions: dict[str, str] = {}
    excluded_tags: frozenset[str] = frozenset()
    for node in ast.walk(tree):
        if not isinstance(node, (ast.Assign, ast.AnnAssign)):
            continue
        targets = node.targets if isinstance(node, ast.Assign) else [node.target]
        names = {t.id for t in targets if isinstance(t, ast.Name)}
        if "PERMISSIONS" in names and isinstance(node.value, ast.Dict):
            for key, value in zip(node.value.keys, node.value.values):
                if not isinstance(key, ast.Constant) or not isinstance(value, ast.Call):
                    continue
                if not value.args or not isinstance(value.args[0], ast.Tuple):
                    continue
                for tag_node in value.args[0].elts:
                    if isinstance(tag_node, ast.Constant):
                        tag_permissions[tag_node.value] = key.value
        elif "EXCLUDED_TAGS" in names and isinstance(node.value, ast.Call):
            for arg in node.value.args:
                if isinstance(arg, (ast.Set, ast.Tuple, ast.List)):
                    excluded_tags = frozenset(
                        e.value for e in arg.elts if isinstance(e, ast.Constant)
                    )
    return tag_permissions, excluded_tags


def key_cell(op: dict, method: str, tag_permissions: dict[str, str], excluded_tags: frozenset[str]) -> str:
    """The API key permission a route needs, mirroring ``route_permission`` /
    ``required_level``: no tags, a ``none`` marker, an excluded or unmapped tag,
    or tags spanning more than one permission all refuse a key outright.
    """
    tags = op.get("tags") or []
    marker = op.get("x-api-key-access")
    if not tags or marker == "none":
        return "—"
    perms = set()
    for tag in tags:
        if tag in excluded_tags or tag not in tag_permissions:
            return "—"
        perms.add(tag_permissions[tag])
    if len(perms) != 1:
        return "—"
    level = "read" if method in ("GET", "HEAD") or marker == "read" else "write"
    return f"{perms.pop()}: {level}"


def resolve_roles(raw: dict[tuple[str, str], str], spec_paths: dict[str, dict]) -> dict[str, str]:
    """Attach extracted roles to full spec paths by matching on path suffix.

    A router's full path is composed from an ``APIRouter(prefix=...)`` plus the
    prefix ``include_router`` adds, and a package can declare several routers with
    different prefixes (``library/core.py`` has both ``router`` and a ``/api``
    -prefixed ``public_router``). Rather than reimplement that composition, match
    each extracted route to the spec by suffix and take the longest match, which
    the spec — the server's own description of itself — makes unambiguous.
    """
    resolved: dict[str, str] = {}
    for path, ops in spec_paths.items():
        for method in ops:
            method = method.upper()
            if method not in {"GET", "POST", "PATCH", "PUT", "DELETE"}:
                continue
            best, best_len = None, -1
            for (raw_method, raw_path), role in raw.items():
                if raw_method != method:
                    continue
                # A route registered with a Starlette path converter (e.g.
                # ``{internal:path}``, used so a tag key containing a slash stays
                # addressable) has no converter in the spec's own path — FastAPI
                # strips it when building the OpenAPI document. Strip it here too,
                # or the suffix match never fires and the role is lost.
                raw_path = re.sub(r"\{(\w+):\w+\}", r"{\1}", raw_path)
                if path == raw_path or path.endswith(raw_path if raw_path.startswith("/") else "/" + raw_path):
                    if len(raw_path) > best_len:
                        best, best_len = role, len(raw_path)
            if best is not None:
                resolved[f"{method} {path}"] = best
    return resolved


def role_label(dependency: str) -> str:
    """Human label for a role dependency; '?' when it names something unrecognised."""
    if not dependency:
        return ""
    return ROLE_LABEL.get(dependency, "?")


def first_dependency_name(node: ast.AST) -> str | None:
    """Pull the first Depends(name) out of a dependencies=[...] list."""
    for call in ast.walk(node):
        if isinstance(call, ast.Call) and getattr(call.func, "id", "") == "Depends":
            if call.args:
                return getattr(call.args[0], "id", None)
    return None


def handler_dependency_roles(package: Path) -> dict[str, str]:
    """Map handler function name to the role in its own signature, as a fallback.

    Routes that omit a route-level dependency often declare it on the handler
    instead, e.g. ``_: CurrentUser = Depends(require_gm_or_admin)``.
    """
    found: dict[str, str] = {}
    for module in sorted(package.glob("*.py")):
        tree = ast.parse(module.read_text(encoding="utf-8"))
        for node in tree.body:
            if not isinstance(node, (ast.FunctionDef, ast.AsyncFunctionDef)):
                continue
            # A handler signature carries several Depends — the role one plus
            # Depends(get_db) and friends. Keep the first that names a role, or
            # get_db wins by being last.
            for default in node.args.defaults:
                dep = first_dependency_name(default)
                if dep in ROLE_LABEL and node.name not in found:
                    found[node.name] = dep
    return found


def main() -> int:
    try:
        with urllib.request.urlopen(SPEC_URL, timeout=30) as response:
            spec = json.loads(response.read().decode("utf-8"))
    except (urllib.error.URLError, TimeoutError) as exc:
        sys.exit(
            f"cannot reach {SPEC_URL} ({exc}) — start the stack first:\n"
            "  docker compose -f docker/docker-compose.yml up -d --wait\n"
            "Override the host with GRIMOIRE_SERVER."
        )
    version = spec["info"]["version"]
    tested = tested_range()
    source = router_source()
    try:
        roles = resolve_roles(dependency_roles(source), spec["paths"])
        tag_permissions, excluded_tags = api_key_permissions(source)
    finally:
        shutil.rmtree(source, ignore_errors=True)

    by_tag: dict[str, list[tuple[str, str, str, str, str, str]]] = {}
    total = covered = internal = 0
    for path, ops in sorted(spec["paths"].items()):
        for method, op in ops.items():
            if method.upper() not in {"GET", "POST", "PATCH", "PUT", "DELETE"}:
                continue
            method = method.upper()
            key = f"{method} {path}"
            tag = (op.get("tags") or ["(untagged)"])[0]
            summary = op.get("summary") or ""
            cli = IMPLEMENTED.get(key, "—")
            total += 1
            if "✅" in cli:
                covered += 1
            elif "🔒" in cli:
                internal += 1
            by_tag.setdefault(tag, []).append((
                method, path, summary, roles.get(key, ""),
                key_cell(op, method, tag_permissions, excluded_tags), cli,
            ))

    out = [
        "# Grimoire API coverage",
        "",
        f"Map of every Grimoire HTTP API operation and the `grimoire-cli` command "
        f"(if any) that implements it.",
        "",
        f"- **Reference:** spec fetched live from the pinned stack's `/api/openapi.json` "
        f"(v{version}, {len(spec['paths'])} paths, {total} operations) and the upstream "
        f"router source read from the same container. Tested range: {tested} "
        f"(`GrimoireApiClient.cs`).",
        "- **Perm** column uses Grimoire's roles (`admin` / `gm or admin` / `not guest`); "
        "blank = any authenticated user. `?` = a dependency this script could not resolve.",
        "- **Key** column is the API key permission a route needs (`—`: no key can call "
        "it), derived from `backend/api_keys.py` in the same container.",
        "- ✅ = covered by a CLI command · — = not implemented · 🔒 = internal-only "
        "(no user-facing verb); 🔒 rows never count as covered.",
        "- **Regenerate with `tools/generate-api-coverage.py`; update `IMPLEMENTED` there "
        "in the same PR as any change to which endpoints the CLI calls.**",
        "",
        "## Coverage summary",
        "",
        "| Tag | Covered / Total |",
        "|-----|-----------------|",
    ]
    for tag, rows in sorted(by_tag.items()):
        n = sum(1 for r in rows if "✅" in r[5])
        out.append(f"| {tag} | {n} / {len(rows)} |")
    out += [f"| **Total** | **{covered} / {total}** |", ""]
    if internal:
        out += [f"{internal} operation(s) are internal-only (🔒) and excluded from covered counts.", ""]

    for tag, rows in sorted(by_tag.items()):
        out += [f"## {tag}", "", "| Method | Path | Description | Perm | Key | CLI |",
                "|--------|------|-------------|------|-----|-----|"]
        for method, path, summary, perm, key_perm, cli in rows:
            # A pipe inside a summary would split the row into extra cells.
            out.append(
                f"| {method} | `{path}` | {summary.replace('|', r'\|')} | {perm} | {key_perm} | {cli} |"
            )
        out.append("")

    target = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT_OUT
    target.write_text("\n".join(out).rstrip() + "\n", encoding="utf-8")
    print(f"wrote {target}: {total} operations, {covered} covered, {internal} internal-only")
    return 0


if __name__ == "__main__":
    sys.exit(main())
