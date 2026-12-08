# Security and performance check — 2026-12-07

Scope: `lordra9-svg/Readarr` (`develop` @ `0f1a1e78a`).

## Security

| Check | Result |
|---|---|
| NuGet vulnerable packages (transitive) | 0 |
| NuGet deprecated packages | `RestSharp.Serializers.SystemTextJson` 106.15.0, test-only, no CVE |
| `yarn audit --groups dependencies` | 0 vulnerabilities |
| `yarn audit` (including dev) | 2 moderate, both `glob` GHSA-c6wh-w8c3-cv3g under `filemanager-webpack-plugin` (build-time only) |
| Gitleaks working tree | 0 |
| Gitleaks full history | 61 `generic-api-key` hits, newest 2022-12-17, all in legacy fixtures/log configs |
| GitHub Actions `uses:` | all pinned to commit SHAs |
| Workflow permissions | least privilege; `pull_request_target` labeler has `contents: read`, `pull-requests: write`, no checkout |
| Branch protection | backend/frontend required, conversations resolved; admins not enforced |
| API authentication (fresh install) | API returns 401 without key; Web UI `AuthenticationMethod` defaults to `None` |
| OpenLibrary provider | URL is admin-configurable; query values are URL-encoded; no new secret handling |

Residual: the generated initial password is written to the Auth log; change it after signing in. The 2 dev-only `glob` findings and the single open Dependabot alert (#96, same advisory). Upgrading `filemanager-webpack-plugin` to 10 introduced more advisories, so it remains at 8.0.0.

## Performance

Environment: Linux x64, .NET 11 runtime with `DOTNET_ROLL_FORWARD=Major`, fresh SQLite data folder.

| Measurement | Result |
|---|---|
| Startup to `/ping` (includes first migration) | 1.57 s |
| RSS after startup | ~171 MB |
| Threads after startup | 22 |
| `/api/v1/system/status` p50 | 1.5 ms |
| `/api/v1/author` p50 | 2.0 ms |
| `/api/v1/book` p50 | 2.0 ms |
| 50 sequential author inserts | 457 ms total (~9 ms each) |
| Author list after inserts p50 | 2.1 ms |
| RSS after 50 authors | ~200 MB |

No performance regression was observed in the recent provider, search-suffix, Discord, decimal-handler or restart changes.
