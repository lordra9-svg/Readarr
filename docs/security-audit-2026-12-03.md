# Security audit — 2026-12-03

Scope: `develop` at `e440fdfb2` (Readarr fork after the maintenance stack merge).

## Results

### .NET / NuGet
`dotnet list src/Readarr.sln package --vulnerable --include-transitive` reports one vulnerable package:

| Package | Version | Advisories | Notes |
|---|---|---|---|
| SixLabors.ImageSharp | 3.1.12 | 2 moderate, 4 high | Patched in 3.2.0+, which requires a valid Six Labors key at build time. Current suppressions are documented in `src/Directory.Build.props`. |

No other vulnerable direct or transitive NuGet packages were reported.

### Frontend production dependencies
`yarn audit --groups dependencies` before remediation: **7 high / 10 moderate**.
After remediation: **0 high / 0 moderate** (222 packages audited).

Remediated:
- `lodash` 4.17.21 → 4.18.1
- `qs` 6.13.0 → 6.16.1
- `moment` 2.30.1 → 2.31.0
- resolutions: `immutable` 4.3.9, `ws` 7.5.14, `@babel/runtime` 7.29.17

### Frontend dev dependencies
`yarn audit` after remediation: **117 findings (75 high, 33 moderate, 9 low)**, all in dev/build dependencies. That is down from 235/140 before this pass. OSV-Scanner reports remaining vulnerable versions in `brace-expansion` (1.1.11/2.0.1), `minimatch` (3.x/5.x/9.x), `ajv` 6.12.6/8.17.1 and `yaml` 1.10.2. These are build-time only and require major toolchain work.

### Secrets
`gitleaks 8.28 dir` over a clean `git archive` found 3 generic-api-key matches, all fake values in test fixtures:
- `src/NzbDrone.Common.Test/InstrumentationTests/CleanseLogMessageFixture.cs`
- `src/NzbDrone.Core.Test/MusicTests/ArtistRepositoryTests/ArtistRepositoryFixture.cs`

Added `.gitleaks.toml` allowlist for those fixture paths; re-scan reports **no leaks found**. No production secrets were found.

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
9. **Hard** — upgrade the glob toolchain (`minimatch` / `brace-expansion`) and remaining `ajv`/`yaml` consumers; these span multiple major versions and need config migration.
10. **Hard** — resolve ImageSharp: obtain a Six Labors key and move to 3.2.1+, or replace the image library; remove the audit suppressions.
11. **Hard/functional** — decide the metadata/update service story; the default `api.bookinfo.club` and `readarr.servarr.com` endpoints are retired.
