# Security audit — 2026-12-03

Scope: `develop` at `e440fdfb2` (Readarr fork after the maintenance stack merge).

## Results

### .NET / NuGet
The only vulnerable package was `SixLabors.ImageSharp` 3.1.12 (2 moderate, 4 high). It has been replaced with **SkiaSharp 4.159.0** (MIT) for cover resizing. `dotnet list src/Readarr.sln package --vulnerable --include-transitive` now reports **no vulnerable packages**.

SkiaSharp adds native `libSkiaSharp` assets per RID (~12 MB for linux-x64) and has no GIF encoder; GIF covers are copied at their original size rather than re-encoded.

### Frontend production dependencies
`yarn audit --groups dependencies` before remediation: **7 high / 10 moderate**.
After remediation: **0 vulnerabilities** (222 packages audited). Dev/build dependencies are also at 0.

Remediated:
- `lodash` 4.17.21 → 4.18.1
- `qs` 6.13.0 → 6.16.1
- `moment` 2.30.1 → 2.31.0
- resolutions: `immutable` 4.3.9, `ws` 7.5.14, `@babel/runtime` 7.29.17

### Frontend dev dependencies
`yarn audit` after remediation: **0 vulnerabilities** across all groups (1063 packages); OSV-Scanner also reports no vulnerable packages. This started at 235 findings / 140 high. The remaining toolchain findings were cleared with targeted resolutions for `minimatch` / `brace-expansion` / `ajv` / `yaml`, plus the `@typescript-eslint` 8.x and Babel 7.29 upgrades.

### Secrets
`gitleaks 8.28 dir` over a clean `git archive` found 3 generic-api-key matches, all fake values in test fixtures:
- `src/NzbDrone.Common.Test/InstrumentationTests/CleanseLogMessageFixture.cs`
- `src/NzbDrone.Core.Test/MusicTests/ArtistRepositoryTests/ArtistRepositoryFixture.cs`

Added `.gitleaks.toml` allowlist for those fixture paths; a working-tree re-scan reports **no leaks found**. No production secrets were found in the current tree.

### Secrets — full git history
A full-history scan (`gitleaks detect --config .gitleaks.toml`, all 10,752 commits, 2026-12-03) reports **60 generic-api-key findings**, none after 2024 and none introduced by this fork's changes:

- **54 in pre-2020 history** — long-removed NzbDrone-era integrations and fixtures: Twitter, Last.fm, Loggly, Exceptron, Prowl, Headphones, and old RSS test XML.
- **6 in 2020–2023** — two fake test-fixture values (`CleanseLogMessageFixture.cs`, `ArtistRepositoryFixture.cs`) and the public Goodreads consumer key/secret used by Goodreads clients.

Scans of the current tree (`--no-git`), all commits since 2024-01-01, and all commits since 2026-11-01 report **no leaks**. History was not rewritten; the ancient values are assumed revoked or obsolete. Residual risk: those strings remain in git history if the repository is public.

### Dependency deprecations (2026-12-04)
- `Sentry` upgraded **4.0.2 → 4.8.1**; symbol upload is now enabled only when `SentryAuthToken` is set, so local/CI Release builds do not require Sentry credentials.
- `RestSharp.Serializers.SystemTextJson` remains a **test-only** legacy package (used by `NzbDrone.Integration.Test`). Removing it requires a RestSharp major-version migration; it has no known vulnerabilities and is not shipped.
- `dotnet list package --deprecated` now reports no deprecated packages outside that test-only serializer.

### GitHub settings
- Secret scanning: **enabled**
- Secret scanning push protection: **enabled**
- Dependabot alerts / security updates: **enabled**
- `develop` branch protection: **enabled** — requires the backend/frontend Build checks, no force pushes, no branch deletion, conversation resolution
- Actions permissions: allow all; **SHA pinning now required**
- All workflow actions are pinned to commit SHAs

## Remediation plan, easiest → hardest

1. **Done** — patch production frontend dependencies; production audit is clean.
2. **Done** — replace the retired Servarr contacts in `SECURITY.md` with GitHub private vulnerability reporting.
3. **Done** — add `.gitleaks.toml` allowlist for test-fixture false positives.
4. **Done** — least-privilege permissions for the lock workflow.
5. **Done** — CI now runs the production dependency audit, has bounded timeouts, and cancels superseded runs.
6. **Done** — pin every GitHub Action to a commit SHA; `sha_pinning_required` is now enabled on the repository.
7. **Done** — Dependabot alerts/security updates enabled; `develop` protected with the backend/frontend Build checks required.
8. **Done** — low-risk dev resolutions: `nanoid`, `fast-uri`, `js-yaml`, `browserslist`, `picomatch`, `flatted`, `source-map-js`, plus Babel/webpack/postcss/terser/rimraf upgrades and replacement of `postcss-color-function` with `@csstools/postcss-color-function`.
9. **Done** — glob/minimatch/brace-expansion and ajv/yaml findings cleared with targeted resolutions and tool upgrades; JS audit is now clean.
10. **Done** — replaced ImageSharp with SkiaSharp 4.159.0; NuGet audit reports no vulnerable packages, and the image-resizer tests pass.
11. **Hard/functional** — decide the metadata/update service story; the default `api.bookinfo.club` and `readarr.servarr.com` endpoints are retired.
