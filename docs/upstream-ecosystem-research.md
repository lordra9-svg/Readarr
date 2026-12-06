# Upstream ecosystem research — 2026-12-03

Scope: the six repositories in the request plus the RapidSeedbox alternatives roundup.
Goal: identify features and fixes worth porting to this Readarr fork.

## 1. Project list

| Project | Type | Language | Status | Notes |
|---|---|---|---|---|
| blampe/rreading-glasses | Metadata service | Go | Active (1.6k stars) | Drop-in replacement for Readarr's retired metadata API. Goodreads and Hardcover backends, shared instances and self-hosting. |
| pennydreadful/bookshelf | Readarr fork | C# | Active (828 stars, 35 commits ahead of upstream) | Revival focused on Goodreads/Hardcover metadata, matching and quality-of-life. |
| Faustvii/Readarr | Readarr fork | C# | Active (169 stars, 69 commits ahead) | Personal fork: rreading-glasses default, book paging/infinite scroll, matching, ASIN/EPUB parsing, PostgreSQL/qBittorrent fixes. |
| Chaptarr/chaptarr | Independent Readarr-derived app | C# | Active beta (852 stars) | Dual ebook + audiobook libraries, narrator/multi-edition, series, MP3→M4B, own metadata pipeline. Docker only. |
| advplyr/audiobookshelf | Audiobook server | JavaScript | Very active (15k stars) | Not an arr; playback/library server. Multi-user progress, chapters, m4b merge, ebooks, mobile/PWA, RSS. |
| Pedro-Revez-Silva/shelfarr | Request manager | Ruby | Active (418 stars) | "Jellyseerr for books"; searches indexers/direct sources, requests, 2FA/OIDC, notifications, ABS handoff. |
| RapidSeedbox roundup | Article | — | 2026-10-12 | Lists Chaptarr, Bindery, Bookshelf, LazyLibrarian, Shelfmark, Livrarr, Calibre-Web-Automated and Audiobookshelf. |

## 2. Features added by the forks/alternatives

### rreading-glasses
- Metadata API compatible with Readarr's old endpoints; existing DBs keep working.
- Goodreads and Hardcover backends; hosted instances and self-hosted Docker + PostgreSQL.
- Fast author loading, full Goodreads coverage, no months-long backlog.
- Config through Settings → Development → Metadata Provider Source (or `METADATA_URL` in Bookshelf).

### pennydreadful/bookshelf
- Hardcover and Goodreads image variants; self-hosted metadata via UI or `METADATA_URL`.
- Native MyAnonaMouse support without Prowlarr.
- Hardcover import lists (any username/reading status).
- Improved matching, search-result ordering, large-series pagination.
- Removed Servarr analytics; disabled author/edition/search caching.
- qBittorrent 5.2 authentication and API-key authentication.
- PostgreSQL/server-version fixes, connection-string log cleansing, null-safety fixes.

### Faustvii/Readarr
- Default search/metadata points at rreading-glasses.
- Infinite scroll and paged book endpoint; book-file count fixes.
- Author fuzzy matching, ASIN/MOBI-ASIN/EPUB Goodreads-ID parsing, series-aware title matching.
- Better identification: specific books over generic series entries; ebook/audio format penalties.
- OpenTelemetry, GitHub-release update provider, qBittorrent 5.2/API-key fixes, PostgreSQL fixes.

### Chaptarr
- One instance for ebook and audiobook libraries; separate root folders or co-located.
- Narrator-aware metadata, publisher awareness, multi-edition support, audiobook tokens.
- Series management and a planned cross-author Series page.
- MP3 → chaptered M4B conversion via m4b-tool.
- Modular multi-provider metadata pipeline with consensus/refinement.
- Audiobookshelf sidecars; Readarr API compatibility.

### Audiobookshelf
- Multi-user permissions, per-user progress sync, mobile apps/PWA.
- Chapter editor/lookup, m4b merge, metadata/cover embedding.
- Ebook support (EPUB/PDF/CBR/CBZ), send-to-device, RSS feeds, backups.

### Shelfarr
- Hardcover/Google Books/Open Library discovery; reading lists/author follow.
- Prowlarr/Jackett/Newznab + qBittorrent/Decypharr/Deluge/Transmission/SABnzbd/NZBGet.
- Direct downloads (Anna's Archive, Z-Library, LibriVox), format/bitrate/language scoring.
- Templates, Audiobookshelf/BookOrbit/Grimmory delivery, library sync.
- Multi-user roles, TOTP 2FA, OIDC/SSO, Discord/Telegram/webhooks, scoped API tokens.

## 3. Issues / PR themes

- **bookshelf**: qBittorrent auth regressions, Hardcover 429s, import data loss on wrong match, FK failures when series link a filtered book, null monitored editions, Postgres version parsing, Calibre 9 format names, `.jpeg` cover proxy, quality size enforcement.
- **Faustvii/Readarr**: qBittorrent 5.2/API key, Postgres `Books` 500s and monitored-edition boolean, rreading endpoint/search errors, release-group renaming, release parsing.
- **Chaptarr**: narrator/ABS sidecars, import matching (bundles/blurbs/series), PendingAuthor retry loops, PostgreSQL FTS/migration performance, manual-import edition handling, Windows/Docker restart, API compatibility.
- **rreading-glasses**: denormalization races losing author works, Goodreads token refresh, Hardcover rate limits/batch size, fractional ratings, nullable authors/works.
- **Shelfarr**: Z-Library mirror/auth changes, language-code false positives, archive extraction, per-source priority, duplicate detection across providers, multi-platform library sync.
- **Audiobookshelf**: chapter/metadata correctness, m4b merge, ebook/reader, multi-user permissions, mobile sync.

## 4. Candidate features for this fork

### Easy / low risk
1. qBittorrent 5.2 empty-body login success + API-key authentication (bookshelf/Faustvii). **Chosen.**
2. Null-safe `AudioTag.Diff` for `OriginalReleaseDate` (bookshelf #161). **Chosen.**
3. Extract Goodreads IDs from EPUB metadata (Faustvii). **Chosen.**
4. Expose metadata source via `METADATA_URL` env and Settings UI (bookshelf).
5. Cleanse Postgres connection strings from logs (bookshelf).

### Medium
6. Author fuzzy-match improvements and series-aware title matching (Faustvii).
7. Specific-book-over-series identification and format penalties (Faustvii).
8. Infinite scroll/paged book endpoint (Faustvii).
9. Hardcover import lists (bookshelf).
10. PostgreSQL/server-version and refresh FK fixes (bookshelf/Faustvii).

### Hard
11. Dual ebook + audiobook media libraries (Chaptarr).
12. Narrator-aware metadata and multi-edition support (Chaptarr).
13. Cross-author series management/monitoring (Chaptarr/bookshelf).
14. MP3 → M4B conversion (Chaptarr).
15. Metadata-provider abstraction/consensus pipeline (Chaptarr/rreading-glasses).

## 5. This batch

First batch (merged): qBittorrent auth, AudioTag null safety, EPUB Goodreads ID.

Second batch:
- `METADATA_URL` / `READARR_METADATA_URL` environment fallback for the metadata source.
- Cleanse PostgreSQL connection strings from migration log output.

Third batch:
- Case-insensitive exact and affix-aware `FuzzyMatch`, so prefix/suffix variants clear the 0.8 inexact threshold.
- Author matching also scores cleaned names and uses an inclusive 0.8 threshold; blank names short-circuit.
- Series-aware book-title splitting (`Series Name: Book Title` / `Series Name Book Title`).
- `edition_isbn_missing` / `edition_asin_missing` penalties so a missing remote identifier does not look like a perfect match.
- Audiobooks now penalise ebook editions through `wrong_format`; format scoring is traced.

Fourth batch:
- Null-safe refresh when upstream metadata no longer has a book.
- Null-safe `RemoteBook.Author` in completed-download events.
- Skip null series/link items during series refresh and metadata-profile filtering.
- Null-safe `GetAuthorId` in the BookInfo proxy.
- Move a book's files to the newly monitored edition when a book is edited.
- Strip `mobi-asin:`/`asin:`/`goodreads:` prefixes from EPUB identifiers.

Fifth batch:
- Goodreads series import now pages through all works (with duplicate/loop protection) instead of only the first 100.
- Media-cover download skips null, empty, or malformed cover URLs.
- Book cover refresh no longer throws when a book has no monitored edition.

Sixth batch:
- Default metadata endpoint moved from the retired `api.bookinfo.club/v1` to the maintained `api.bookinfo.pro` rreading-glasses instance.
- Author/book search now goes through the configured metadata provider (including self-hosted rreading-glasses) instead of scraping Goodreads' autocomplete endpoint.

Seventh batch:
- Interactive search, book overview, calendar feeds and manual import no longer throw when a book has no monitored edition (bookshelf #202).
- Book search falls back to the book title when no edition is monitored.
- Custom-format scoring is null-safe when an author has no quality profile (bookshelf #189).

Eighth batch:
- Import event publishing skips books without a monitored edition and isolates subscriber failures, so one bad book no longer stops the rest of a pack (bookshelf #192).
- Series refresh resolves `SeriesBookLink.BookId` from the local database, avoiding the `BookId = 0` foreign-key failure when a linked book was filtered or omitted upstream (bookshelf #195).

Ninth batch:
- Kavita notifications send the bare folder path: no event header prefix and no doubled slashes (bookshelf #166).

Tenth batch:
- Parse PostgreSQL server versions with trailing vendor text (Percona/Debian), so system status no longer 500s (bookshelf #190).
- Nyaa search requests are implemented for author and book searches instead of throwing (bookshelf #103).
- Initial book mapping prefers the provider's `BestBookId` edition, falling back to popularity (bookshelf #193).
- Book refresh keeps owned and manually added editions omitted by an incomplete response (bookshelf #194).
- Metadata search matches now carry the database `BookFiles` collection, avoiding an upgrade-path null (bookshelf #188).
- Scheduled rescans use `Matched` so unlinked files can be reconsidered (bookshelf #187).
- One book failing cover refresh no longer stops the rest of an author's covers (bookshelf #196).

Eleventh batch:
- File-tag ASIN/ISBN values are validated before comparison; malformed Calibre UUIDs are ignored.
- A differing ISBN/ASIN is treated like a missing identifier (small penalty) instead of a strong mismatch, while a missing edition identifier still keeps the specific-book penalty.
- Upgrade deletion is restricted to files in the computed destination folder; a file outside it is detached, not deleted, preventing unrelated-book data loss (bookshelf #173/#185).
- Manual import tolerates downloads with no import item/output path.

Twelfth batch:
- Minimum import match percentage is configurable under Settings → Media Management → advanced (50–99%, default 80% to preserve current behavior) instead of a hard-coded constant (bookshelf #132).

Thirteenth batch:
- Upgrade path tolerates a book without loaded `BookFiles` and reports a missing root folder explicitly.
- Manual import treats a null file list as empty.
- Book poster metadata uses the themed card background instead of a hard-coded colour.

Fourteenth batch:
- Language canonicalisation now handles ISO 639-2 alternative names (`Dutch; Flemish`), retired two-letter codes (`iw`, `in`), regional/informal names (`American English`, `Farsi`), parenthesised variants, trailing dots, and comma/semicolon language lists (bookshelf #203).
- Metadata profile language filtering rejects unmappable non-empty languages instead of treating them as "no language".

Fifteenth batch:
- qBittorrent add operations treat HTTP 409 Conflict as success, since that means the torrent already exists in the client (Faustvii #36 / bookshelf #184).

Sixteenth batch:
- Search-criteria parsing now records the release title, so custom-format Release Title conditions score correctly for names that are not "Author - Title" (bookshelf #201).

Seventeenth batch:
- Calibre 9.16 compatibility: send the format extension without a leading dot (avoids `_EPUB`), and poll `conversion/status` with POST (avoids HTTP 405) (bookshelf #198).

Eighteenth batch:
- ManualImport command payloads now accept both flat and resource-wrapped (`body`) JSON, rewind the request body safely with `EnableBuffering`, and tolerate a null file list (bookshelf #199).

Nineteenth batch:
- MediaCoverProxy accepts `.jpeg` and is case-insensitive for image extensions, and ignores literal `"null"` image URLs (bookshelf #197).

Twentieth batch:
- Queue "Ignore" now works for failed matches without an author/book, and the option is no longer greyed out for those items (bookshelf #124).
Twenty-first batch:
- Root-folder health check loads the root-folder list once instead of querying it per author (Faustvii).
Twenty-second batch:
- Search-criteria parsing falls back to any edition when a book has no monitored edition, instead of throwing `Sequence contains no matching element`.
Nineteenth batch:
- Notification and merge paths tolerate books without a monitored edition: custom scripts, Goodreads shelves/owned books, webhook payloads, and duplicate-book file moves.

Remaining easy/medium ports: paged book endpoint, Hardcover import lists, update-provider review. Larger matching/media changes stay queued.
Twenty-third batch:
- Backend book paging: `GET /book?page=&pageSize=&sortKey=&sortDirection=` returns a `PagingResource` with authors and monitored editions; legacy query shapes still return the old list (Faustvii).

Remaining: frontend infinite scroll, Hardcover import lists, update-provider review. Larger matching/media changes stay queued.
- Hardcover import list: syncs custom lists and reading statuses from a Hardcover username using a personal API key, with an in-modal Authenticate button and list picker (bookshelf #77/#171).

Remaining easy/medium ports: frontend infinite scroll, update-provider review. Larger matching/media changes stay queued.

## Feature parity matrix (2026-12-04)

Status is relative to this fork. "PR" means code is built and locally verified but still awaiting merge.

### rreading-glasses
| Feature | Status |
|---|---|
| Drop-in metadata replacement | Done — default `api.bookinfo.pro`, `METADATA_URL` override (#17, #21) |
| Search through the metadata provider | Done (#21) |
| Goodreads/Hardcover backends | Goodreads path done; Hardcover import list added (#40); the metadata service itself is external |

### pennydreadful/bookshelf
| Feature / fix | Status |
|---|---|
| qBittorrent 5.2 login and API-key auth | Done (#16) |
| qBittorrent existing-torrent 409 | Done (#30) |
| AudioTag null-safe date diff | Done (#16) |
| EPUB Goodreads ID and identifier prefixes | Done (#16, #19) |
| Hardcover import lists (lists + reading statuses + auth UI) | Done (#40) |
| Goodreads series pagination | Done (#20) |
| Improved matching, series-aware titles, identifier penalties | Done (#18) |
| Release-title custom format fix | Done (#31) |
| Configurable minimum import match | Done (#27) |
| Language alias canonicalisation | Done (#29) |
| Preferred edition and edition retention | Done (#25) |
| BookFiles propagation into metadata matches | Done (#25) |
| Scheduled rescan of unmatched files | Done (#25) |
| Postgres version parsing | Done (#25) |
| Cover URL, jpeg proxy and monitored-edition safety | Done (#20, #35) |
| Connection-string logging and null safety batch | Done (#17, #19, #22, #23, #41) |
| Native MyAnonaMouse | Deferred — requires the large indexer-capabilities/category port (~2k lines) |
| Search-ordering/caching changes | Not ported — changes are specific to bookshelf's provider/caching stack |

### Faustvii/Readarr
| Feature / fix | Status |
|---|---|
| rreading-glasses default and search | Done (#21) |
| Paged book API | Done (#39) |
| Frontend infinite scroll | Deferred — needs server-side collection refactor of Bookshelf/Book Index selectors |
| Fuzzy/author/series-aware matching | Done (#18) |
| ASIN/EPUB identifier handling | Done (#16, #26) |
| OpenTelemetry | Deferred — observability infrastructure, not a correctness fix |
| GitHub-release update provider | Deferred — this fork has no release workflow/assets; Octokit provider would always report no updates |
| qBittorrent auth fixes | Done (#16, #30) |
| Postgres/Book endpoint count fixes | Not applicable — this fork does not use the `GetAllBooksWithRelatedData` query |
| Author-file table column cleanup | Not ported — current table already uses the correct column visibility |

### Chaptarr
| Feature | Status |
|---|---|
| Dual ebook + audiobook libraries | Deferred — data-model and UI redesign |
| Narrator-aware metadata | Deferred — schema, matching and UI changes |
| Multi-edition support | Partial — editions and best-edition selection exist (#25); narrator/multi-format UI deferred |
| Cross-author series management | Partial — series links and series-aware matching exist (#18); cross-author series page deferred |
| MP3 → chaptered M4B | Deferred — external m4b-tool integration and job pipeline |
| Modular metadata/consensus pipeline | Deferred — provider abstraction redesign |
| Audiobookshelf sidecars | Deferred — separate integration |
| Readarr API compatibility | Not applicable — this fork is Readarr |

### Audiobookshelf / Shelfarr / RapidSeedbox roundup
These are separate products (playback server, request manager, and an alternatives article). Their playback, multi-user, request, 2FA/OIDC and notification features are not Readarr fork features and are not ported here.

## Remaining work summary

The only unimplemented fork features are redesign-sized or depend on external infrastructure:
- Native MyAnonaMouse indexer
- Frontend infinite scroll over the paged book API
- OpenTelemetry
- GitHub-release update provider (needs a release pipeline)
- Chaptarr dual-media/narrator/M4B/metadata-pipeline work

Everything else from the six sources is implemented in a PR or explicitly marked not applicable.
