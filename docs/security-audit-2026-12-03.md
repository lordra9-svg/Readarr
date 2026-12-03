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
`yarn audit` all groups after remediation: **235 findings (140 high, 74 moderate, 21 low)**, all in dev/build dependencies. Main packages: `brace-expansion` (45), `minimatch` (33), `fast-uri` (16), `nanoid` (9), `postcss` (8), `browserslist` (8), `picomatch` (6), `js-yaml` (6).

### Secrets
`gitleaks 8.28 dir` over a clean `git archive` found 3 generic-api-key matches, all fake values in test fixtures:
- `src/NzbDrone.Common.Test/InstrumentationTests/CleanseLogMessageFixture.cs`
- `src/NzbDrone.Core.Test/MusicTests/ArtistRepositoryTests/ArtistRepositoryFixture.cs`

Added `.gitleaks.toml` allowlist for those fixture paths; re-scan reports **no leaks found**. No production secrets were found.

### GitHub settings
- Secret scanning: **enabled**
- Secret scanning push protection: **enabled**
- Dependabot alerts / security updates: **disabled**
- `develop` branch protection: **none**
- Actions permissions: allow all; SHA pinning not required
- Workflows use version tags, not commit SHAs

## Remediation plan, easiest → hardest

1. **Done** — patch production frontend dependencies; production audit is clean.
2. **Done** — replace the retired Servarr contacts in `SECURITY.md` with GitHub private vulnerability reporting.
3. **Done** — add `.gitleaks.toml` allowlist for test-fixture false positives.
4. **Done** — least-privilege permissions for the lock workflow.
5. **Done** — CI now runs the production dependency audit, has bounded timeouts, and cancels superseded runs.
6. **Easy/medium** — pin every GitHub Action to a commit SHA, then enable `sha_pinning_required` for the repository.
7. **Medium** — enable Dependabot alerts/security updates and add branch protection for `develop` with the Build check required.
8. **Medium** — upgrade low-risk dev dependencies via resolutions: `nanoid`, `fast-uri`, `js-yaml`, `postcss`, `browserslist`, `picomatch`.
9. **Hard** — upgrade the glob toolchain (`minimatch` / `brace-expansion`) and major build tools (ESLint 8, webpack 5.95, Stylelint 15); these span multiple major versions and need config migration.
10. **Hard** — resolve ImageSharp: obtain a Six Labors key and move to 3.2.1+, or replace the image library; remove the audit suppressions.
11. **Hard/functional** — decide the metadata/update service story; the default `api.bookinfo.club` and `readarr.servarr.com` endpoints are retired.
