# Bug Assessment: Version & Release Notes Tracking on Bug Fixes

- **Slug**: `version-bump-on-bugfix`
- **Created**: 2026-12-08T20:21:00-05:00
- **Source**: https://github.com/baskarkannappan/EnjoyEveryday/issues/14
- **Verdict**: valid
- **Severity**: low

## Symptom

`/version` (`VersionInfo.razor`) still displays `v1.4.0` after bug fixes are shipped because `<Version>` in `EnjoyEveryday.Daycare.Web.csproj` and `_releases` in `VersionInfo.razor` are not bumped on bug fix releases.

## Proposed Remediation

Bump `<Version>` in `src/EnjoyEveryday.Daycare.Web/EnjoyEveryday.Daycare.Web.csproj` to `1.4.1`, add `v1.4.1` release notes in `VersionInfo.razor`, and enforce version + release notes updates in `.agents/rules/speckit_and_okf.md` and `docs/developer-bugfix-and-release-guide.md`.
