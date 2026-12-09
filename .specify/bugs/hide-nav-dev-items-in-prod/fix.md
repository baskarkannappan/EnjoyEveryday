# Bug Fix: Hide Dev/Debug Nav Menu Elements in Production

- **Slug**: `hide-nav-dev-items-in-prod`
- **Fixed**: 2026-12-08T19:15:00-05:00
- **Assessment**: ./assessment.md
- **Status**: applied

## Summary

Gated the 4 highlighted navigation menu elements (`.nav-brand-logo`, `v2.1-pipeline` badge, role subtitle, and `.nav-view-switcher`) behind `@if (!HostEnvironment.IsProduction())` in `EnjoyEveryday.Daycare.Web`'s `NavMenu.razor`, which serves both desktop sidebar and mobile drawer navigation. Updated `.okf/architecture/ui-design-system.md` to document the Production behavior.

## Changes

| File | Change | Notes |
|------|--------|-------|
| `src/EnjoyEveryday.Daycare.Web/Components/Layout/NavMenu.razor` | modified | Injected `IWebHostEnvironment HostEnvironment` and wrapped `.nav-brand-logo`, `v2.1-pipeline` badge, role subtitle, and `.nav-view-switcher` in `!HostEnvironment.IsProduction()` |
| `.okf/architecture/ui-design-system.md` | modified | Documented Production hiding of those 4 nav elements in Section 6 |

## Diff Highlights

- Added `@using Microsoft.Extensions.Hosting` and `@inject Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment`.
- Wrapped `.nav-brand-logo`, `v2.1-pipeline` `<span>`, and role subtitle `<div>` in `@if (!HostEnvironment.IsProduction())`.
- Changed `@if (_availableViewsCount > 1)` to `@if (!HostEnvironment.IsProduction() && _availableViewsCount > 1)` for `.nav-view-switcher`.

## Local Verification

- Automated `dotnet build` / `dotnet test` skipped per `GEMINI.md` policy ("Do NOT run `dotnet build` or `dotnet test` unless explicitly instructed by the user").
- Code inspection confirms `NavMenu.razor` is shared by both desktop sidebar and mobile drawer (`MainLayout.razor`).

## Deviations from Assessment

None.

## Follow-ups

- Linked GitHub Issue: https://github.com/baskarkannappan/EnjoyEveryday/issues/8
- After deploying to Azure (`ASPNETCORE_ENVIRONMENT=Production`), verify desktop and mobile nav drawer in `enjoyeveryday-daycare` and close `#8`.
