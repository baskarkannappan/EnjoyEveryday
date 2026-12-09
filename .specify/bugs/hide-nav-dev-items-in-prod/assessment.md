# Bug Assessment: Hide Dev/Debug Nav Menu Elements in Production

- **Slug**: `hide-nav-dev-items-in-prod`
- **Created**: 2026-12-08T19:12:00-05:00
- **Source**: User report + annotated screenshot (`NavMenu.razor` in Daycare Web, both desktop & mobile drawer)
- **Verdict**: valid
- **Severity**: medium

## Report (verbatim or summarized)

> 1] In the production mode:
> I dont want to display the highlighted item in the nav menu in both mobile and web mode.
> screenshot for reference.
> create a defeect in the github and use speckit bug asses to fix it

Annotated screenshot highlights 4 UI elements inside the Daycare Web navigation menu (`NavMenu.razor`):
1. Brand logo box (`.nav-brand-logo`) next to `EnjoyEveryday`
2. Role subtitle (`Organization Management` / `Branch Operations` / `Lead Classroom Coordination` / `My Classroom`) below `EnjoyEveryday`
3. Version badge (`v2.1-pipeline`) next to `EnjoyEveryday`
4. Role/View switcher (`View` dropdown inside `.nav-view-switcher`) above `THEME`

## Symptom

In Production (`ASPNETCORE_ENVIRONMENT=Production`), the Daycare Web navigation menu (`NavMenu.razor`, rendered in both desktop sidebar and mobile drawer) displays the brand logo tile, `v2.1-pipeline` badge, role subtitle, and `View` switcher dropdown. Expected behavior: these 4 highlighted items should be hidden when running in Production mode on both desktop web and mobile views, leaving `EnjoyEveryday`, collapse toggle, search, navigation groups, `THEME`, and user profile intact.

## Reproduction

1. Run `EnjoyEveryday.Daycare.Web` with `ASPNETCORE_ENVIRONMENT=Production`.
2. Sign in (e.g., as `Org Admin` with multiple views or standard user) on desktop or mobile viewport.
3. Open the navigation menu / sidebar and observe `.nav-brand-logo`, `v2.1-pipeline`, role subtitle, and `View` dropdown.

## Suspected Code Paths

- `src/EnjoyEveryday.Daycare.Web/Components/Layout/NavMenu.razor:20-57` — Renders `.nav-brand-logo`, `v2.1-pipeline` badge, and role subtitle (`Organization Management` etc.).
- `src/EnjoyEveryday.Daycare.Web/Components/Layout/NavMenu.razor:145-171` — Renders `.nav-view-switcher` (`View` label + `<select id="nav-view-select">`) inside `.nav-controls-card`.
- `src/EnjoyEveryday.Daycare.Web/Components/Layout/MainLayout.razor:75` — Renders `<NavMenu />` inside the mobile drawer (as well as desktop sidebar), so changes in `NavMenu.razor` apply to both desktop web and mobile mode.

## Root Cause Hypothesis

`NavMenu.razor` renders `.nav-brand-logo`, the `v2.1-pipeline` badge, the role subtitle, and `.nav-view-switcher` unconditionally without checking `IWebHostEnvironment.IsProduction()`. Confidence: high.

## Proposed Remediation

**Preferred**: Inject `Microsoft.AspNetCore.Hosting.IWebHostEnvironment HostEnvironment` into `src/EnjoyEveryday.Daycare.Web/Components/Layout/NavMenu.razor` (consistent with `LoginPrompt.razor` and `VersionInfo.razor` in the same project) and wrap the 4 highlighted elements in `@if (!HostEnvironment.IsProduction())`:
1. `.nav-brand-logo` (`<div class="nav-brand-logo">...</div>`)
2. The `v2.1-pipeline` badge `<span>`
3. The role subtitle `<div>` (`My Classroom` / `Lead Classroom Coordination` / `Branch Operations` / `Organization Management`)
4. `.nav-view-switcher` (`<div class="nav-view-switcher">...</div>`)

**Files likely to change**:
- `src/EnjoyEveryday.Daycare.Web/Components/Layout/NavMenu.razor`
- `.okf/architecture/ui-design-system.md` (document Production hiding of nav brand extras & View switcher)

**Tests to add or update**:
- Per `GEMINI.md` policy, do not run `dotnet test` or `dotnet build` unless explicitly instructed by the user. Verify markup/CSS structure by inspection and document manual Production verification steps.

## Risks & Considerations

- In desktop collapsed rail mode (`is-collapsed`), `.nav-brand-logo` was previously the only visible child of `.nav-brand-link`; hiding it in Production leaves `.nav-rail-toggle-btn` (`»`) cleanly visible without broken layout.
- Multi-role users in Production will use their assigned/default view without the `View` switcher in the sidebar footer; `.nav-controls-card` still cleanly hosts `<ThemeSwitcher />`.

## Open Questions

- None.
