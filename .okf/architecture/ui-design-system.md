---
okf_version: "0.2.0"
type: concept
title: "EnjoyEveryday UI Theme & Design System"
description: "Aesthetic philosophy, color tokens, typography scale, page structure, and reusable component patterns."
parent: "index.md"
status: active
generated: "2026-11-05"
tags:
  - ui
  - design-system
  - css-tokens
  - typography
  - components
---

# EnjoyEveryday UI Theme & Design System

## 1. Aesthetic Philosophy & Brand Identity
EnjoyEveryday is a daycare and early-childhood education management platform.
* **Tone**: Warm, calming, nature-inspired, organic, clean, Scandinavian-crafted.
* **Strictly Prohibited**: Cold Tailwind blues (`#2563eb`), dark mode, neon accents, tech-bro SaaS templates, or generic unstyled `<div>` tables.

## 2. Core CSS Color Tokens

| Variable | Hex Value | Purpose |
|:---|:---|:---|
| `--bg` | `#f7f8f5` / `#f5f5ef` | Page background |
| `--surface` | `#ffffff` | Primary card / container surface |
| `--surface-soft` | `#f2f5f1` / `#f8f9f5` | Inner sections, tags, subtle input background |
| `--surface-warm` | `#fdfaf4` / `#f4eee1` | Special highlights, warmth cards |
| `--border` | `#e2e6de` / `#e4e7df` | Subtle warm border lines |
| `--border-subtle` | `#edf0ea` | Inner dividers and grid separators |
| `--text` | `#24332c` / `#26332d` | Primary body and heading text (deep forest charcoal) |
| `--muted` | `#637269` / `#6c7870` | Subtitles, labels, timestamps, secondary details |
| `--accent` | `#557c6c` / `#52745e` | Signature brand sage green (highlights & badges) |
| `--accent-light` | `#eaf1ed` / `#e6eee9` | Active badges, avatar background, highlighted pills |
| `--accent-dark` | `#263c35` / `#31523c` | Primary button fill, deep headings, strong status badges |
| `--warm` | `#f4eee1` / `#f5efe3` | Warm sand / cream accent |
| `--shadow` | `0 1px 3px rgba(36, 51, 44, .04)` | Flat subtle natural edge shadow |
| `--radius` | `2px` | Standard flat border radius for cards & major containers |
| `--radius-sm` | `2px` | Standard border radius for buttons, inputs, and chips |

### Semantic Module Accent Identities
- **Organization Dashboard**: Forest (`#263c35`) & Sage (`#557c6c`)
- **Experience Planning**: Sage (`#557c6c`) & Soft Lavender (`#9575cd`)
- **Attendance**: Soft Blue (`#3b7b9e`) & Sage
- **Admissions & Enrollment**: Terracotta Sand (`#c97a56`) & Soft Peach
- **Children & Journey**: Nature Green (`#438965`) & Mint
- **Daily Care**: Warm Honey Sand (`#b8860b`)
- **Safety & Trust**: Crimson Alert (`#c53030`)

## 3. Typography & Sizing
* **Font Family**: `"Roboto", -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif` — defined once as `--ee-font` in `src/EnjoyEveryday.UI.Shared/wwwroot/css/ee-foundation.css`.
* **Container Zoom**: Enforces `zoom: 0.82` globally.
* **Focused Pages**: Compact views (e.g. `TeacherWorkspace`) must use `max-width: 960px !important; margin: 0 auto !important;` to avoid Chromium flex stretching bugs.

## 4. Standard Component Patterns
* **Primary Button**: `<button class="primary">` (Sage green `var(--accent)`, hover `var(--accent-dark)`, white text, 11px radius, font weight 700).
* **Secondary Button**: `<button class="secondary">` (White surface, 1px border `var(--border)`, text `var(--text)`).
* **Card Container**: `background: var(--surface); border: 1px solid var(--border); border-radius: var(--radius); box-shadow: var(--shadow); padding: 20px;`.
* **Mobile Layouts**: KPI metric strips keep 3 cards in a compact 3-column row (`repeat(3, 1fr)`). Primary action grids keep 2 columns (`repeat(2, 1fr)`).

## 5. Mobile Fixed Navigation & Safe Area Clearance
* Portals using a fixed bottom navigation bar (e.g. `ParentMobileNav` in the Parent Portal) must ensure scrollable viewports never obscure bottom elements (e.g., chat composers, submit buttons, action cards).
* **Standard Clearance**:
  * Main scroll container (`.parent-portal-main`): `padding-bottom: calc(84px + env(safe-area-inset-bottom, 0px)) !important;`
  * Content wrapper (`.parent-content-wrapper`): `padding-bottom: calc(100px + env(safe-area-inset-bottom, 0px)) !important;`
  * Bottom DOM spacer (`.mobile-bottom-spacer`): `display: block; height: calc(76px + env(safe-area-inset-bottom, 0px));` to physically guarantee scroll space across all mobile WebKit and Chromium engines.
  * Nav bar height: `height: calc(64px + env(safe-area-inset-bottom, 0px))` with `padding-bottom: env(safe-area-inset-bottom, 0px)`.

## 6. Role-Based Navigation Architecture (`NavMenu.razor`)
* **Role Views**: Navigation separates completely into 4 distinct roles organized with lightweight independent functional groups and nested expandable submenus:
  * **Organization Admin** (8 groups): Workspace, Organization (with Branch Management & Staff submenus), People & Admissions (with Admissions submenu), Daycare Operations, Experiences, Child Development, Family Engagement, Business & Settings.
  * **Branch Admin** (8 groups): Workspace, Branch Management, People & Admissions (with Admissions submenu), Daycare Operations (with Safety & Compliance submenu), Experiences, Child Development, Family Engagement, Reports & Settings.
  * **Lead Teacher** (7 groups): My Workspace, Classroom Management, Child Care, Experiences & Activities, Child Development, Family Engagement, My Account (with Safety submenu).
  * **Teacher / Educator** (6 groups): My Workspace, My Classroom, Daily Care, Activities, Child Development, My Account (with Safety submenu).
* **Reusable Navigation Link Component (`AppNavLink.razor`)**:
  * Shared component located at `src/EnjoyEveryday.UI.Shared/Components/AppNavLink.razor` under the `EnjoyEveryday.UI.Shared.Components` namespace.
  * Replaces redundant boilerplate across `NavMenu.razor` by encapsulating:
    * Operational branch lock detection and rendering (`IsLocked`, `LockedTitle`, `nav-item-locked` badge).
    * FluentIcon integration (`Icon`, `IconColor`, `CustomColor`, `IconWidth`).
    * Automatic `NavLinkMatch` resolution (`Match.All` for root `/`, `Match.Prefix` for sub-routes).
    * Submenu styling (`IsSubmenuItem="true"` adds `nav-sub-item`).
    * Realtime unread count badges & indicator dots (`BadgeCount`).
    * Automatic mobile drawer close invocation via cascading parameter `CloseMobileMenu` or explicit `OnClick`.
* **Typography & Casing**: Group headers, main menu items, and submenus are consistently formatted in Title Case / Camel Case (`My Workspace`, `Daycare Operations`, `People & Admissions`, `Child Development`) with `text-transform: none` to maintain a calm, natural, Scandinavian aesthetic rather than aggressive all-caps.
* **Nested Submenus**: Multi-level hierarchical submenus use `HashSet<string> _openSubmenus` for independent expand/collapse states with `border-left: 1.5px solid var(--border)` visual rails.
* **Context Display & Switchers**: On desktop web (`> 768px`), `MainLayout.razor` + `NavMenu.razor` default to a collapsed `62px` icon rail across all roles (`OrgAdmin`, `BranchAdmin`, `LeadTeacher`, `Teacher`) and expand to `228px` on toggle or group-icon click (mobile drawer remains full-width). The expanded sidebar footer groups the `View` selector and `ThemeSwitcher` inside `.nav-controls-card` above the profile/actions row. In `Production` (`HostEnvironment.IsProduction()`), `NavMenu.razor` hides `.nav-brand-logo`, the `v2.1-pipeline` badge, the role subtitle, and `.nav-view-switcher` on both desktop and mobile.
* **Smart Auto-Expansion**: Active child routes automatically expand their parent submenu and highlight active links, while unrelated submenus remain unaffected.

## 7. Web Performance & Core Web Vitals Standards (Lighthouse 90+)
To guarantee high Lighthouse performance scores across all portals (`Daycare.Web`, `Parent.Web`, `Admin.Web`), the following standards are mandatory:
1. **No CSS `@import` for Fonts**: Never use `@import url('https://fonts...')` inside `.css` files. Doing so halts CSS parsing and creates critical request waterfalls. Fonts must be loaded asynchronously via `<link rel="preload" as="style">` and `<link rel="stylesheet" media="print" onload="this.media='all'">` in `App.razor`.
2. **Server-Side Response Compression**: Every portal `Program.cs` configures `AddResponseCompression` with Brotli and Gzip providers covering HTML, CSS, JS, and SVG.
3. **Static Asset Caching**: 1-year immutable caching (`Cache-Control: public, max-age=31536000, immutable`) is injected into HTTP response headers for `/_content/`, `/css/`, `/js/`, `.woff2`, and static files.
4. **On-Demand Script Loading**: Large third-party libraries (e.g. Razorpay checkout) must be loaded dynamically on demand in JS modules rather than globally in `<head>`. Secondary utility scripts must include `defer`.
5. **Zero-CLS Blazor Server Instant Shell Architecture**: Never wrap entire page contents in `@if (_loading) { <LoadingState> } else { <PageContent> }`. This pattern delays Largest Contentful Paint (LCP) by 3+ seconds and causes 100% Cumulative Layout Shift (CLS) when the spinner is replaced. Pages must render their `<PageHero>`, navigation cards, and layout shells immediately on frame 1; metrics and asynchronous datasets populate dynamically in-place.

## 8. Typography Scale, Modal System & Directory Grid Hierarchy
To eliminate inconsistent font families, oversized headings, illegible micro-text, and fragmented modal styles across portals:
1. **Universal Font Family**: All DOM elements (`*, *::before, *::after`) cascade to `var(--ee-font)` (`"Roboto", -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif`). Fluent UI components receive `:root` token overrides (`--font-family`, `--body-font`, `--type-ramp-*`, `--colorNeutralForeground*`).
2. **Standardized Typography Ramp**:
   * **Heading 1 / Page Title**: 23px (`--fs-2xl`), font-weight 800, letter-spacing -0.4px, `var(--text, #26332d)`.
   * **Heading 2 / Section Title**: 18px (`--fs-xl`), font-weight 750, letter-spacing -0.3px, `var(--text, #26332d)`.
   * **Heading 3 / Subheader / Card Title**: 15.5px–16px (`--fs-lg`), font-weight 750, `var(--text, #26332d)`.
   * **Heading 4 / Micro-header**: 14px–14.5px (`--fs-md`), font-weight 700.
   * **Body Text**: 13.5px (`--fs-base`), line-height 1.45, `var(--text, #26332d)`.
   * **Subtitles & Secondary Text**: 12.5px (`--fs-sm`), `var(--muted, #6c7870)`.
   * **Eyebrows & Micro-labels**: 11.5px (`--fs-xs`), font-weight 800 uppercase, letter-spacing 0.8px, `var(--accent, #557c6c)`.
   * **Action Buttons**: 12px, font-weight 700, padding 5px 12px, border-radius 0px. Primary: `#31523c` (`#23412f` hover); Secondary: white with `var(--border)`.
   * **Stat & Metric Numbers**: 24px–28px, font-weight 800, `var(--text, #26332d)`.
3. **Universal Dialog & Modal System**:
   * Standardizes `.modal`, `.modal-card`, `.plan-experience-dialog`, `.invoice-modal-card`, `.modal-card-pipeline`, `fluent-dialog::part(control)`.
   * All modals enforce `zoom: 0.82`, `border-radius: 0px`, `background: #ffffff`, and 1px border `var(--border)`.
   * **Header**: `background: var(--surface-soft, #f8f9f5); padding: 14px 20px; border-bottom: 1px solid var(--border)`. Title is 17px 750 weight. Close button is 15px.
   * **Body**: `padding: 18px 20px; background: #ffffff; color: var(--text)`. Input controls inherit `var(--ee-font)` with 12px–12.5px font-size and 0px radius.
   * **Footer**: `background: var(--surface-soft, #f8f9f5); padding: 12px 20px; border-top: 1px solid var(--border)`.
4. **Universal Directory & People Grids**:
   * `.people-grid`: CSS grid with `repeat(auto-fill, minmax(280px, 1fr))` and 14px gap.
   * `.person`: standard border, 0px border-radius, 16px padding.
   * `.person h3`: 14px 750 weight; `.person p`: 12px `var(--muted)`; `.person-interest`: 12px with uppercase 10.5px bold tag. Replaces legacy illegible 9px text.

## 10. Navigation, Global Search & Reconnection Architecture
* **Data-Driven `NavMenu`**: Replaces hardcoded duplicate role sections with a unified `NavGroupConfig` / `NavItemConfig` model filtered dynamically by active view (`Teacher`, `LeadTeacher`, `BranchAdmin`, `OrgAdmin`).
* **Global Quick Search (`GlobalQuickSearch.razor`)**: Accessible via `Ctrl+K` / `Cmd+K` keyboard shortcut and mobile header search button. Indexes navigable pages from active role configuration and scoped children via `ChildService.GetChildrenAsync()`.
* **SignalR Reconnection Banner**: Non-intrusive top-center floating status banner (`#components-reconnect-modal`) styled to reflect reconnecting, paused, and expired states without obscuring active work.
* **Unsaved Changes Guard (`UnsavedChangesGuard.razor`)**: Reusable Blazor `<NavigationLock>` component preventing accidental internal and external navigation away from dirty forms (`ChildEnrollmentWizard`, `Settings`).
* **Universal Confirmation (`ConfirmModal.razor`)**: Accessible Scandinavian-styled confirmation dialog replacing native browser `window.confirm(...)`.

## 11. Modern Web Standards & Progressive Enhancement (`ee-foundation.css` & Portal Stylesheets)
* **Standardized Scrollbars**: All custom scrollbars across `UI.Shared`, `Admin.Web`, `Daycare.Web`, and `Parent.Web` (including `app.css`, `customstyles.css`, `NavMenu.razor`, `WizardSidebar.razor.css`, `WarehouseInventoryPage.razor.css`, and `MaterialOrdersPage.razor.css`) use standard `scrollbar-width` and `scrollbar-color` backed by CSS custom properties (`--scrollbar-thumb`, `--scrollbar-track`) with >= 3:1 contrast (WCAG 1.4.11); legacy `::-webkit-scrollbar*` rules are isolated inside `@supports not (scrollbar-color: auto)` (or `@supports not (scrollbar-width: none)`) with `scrollbar-width: auto` resets.
* **Typography Wrapping**: Short headings (`h1`–`h6`, `.hero h1`, `.section-title h3`) use `text-wrap: balance`; multi-line paragraphs (`p`) use `text-wrap: pretty`.
* **Keyboard Focus & Reduced Motion**: Interactive controls and form inputs use `:focus-visible` with a 2px `var(--accent-dark, #263c35)` outline (suppressing focus rings only on `:focus:not(:focus-visible)`); tactile button press feedback (`scale: 0.98`) is gated behind `@media (prefers-reduced-motion: no-preference)`.
* **Accessible Form Validation (`ee-accessibility.js`)**: Loaded with `defer` across all three portals (`_content/EnjoyEveryday.UI.Shared/js/ee-accessibility.js`). Syncs `aria-invalid`, `aria-describedby` (via `data-error`), and a polite live-region announcer with `:user-invalid` (with `WeakMap` fallback for older browsers), paired with `.visually-hidden` and `.error-msg` styles in `ee-foundation.css`.
* **Container Queries & Intrinsic Animations**: `.content` and `.card-container` define `container-type: inline-size` for `@container`-driven layouts (`.people-grid` uses `minmax(min(100%, 280px), 1fr)`), `:root` opts into `interpolate-size: allow-keywords` for `.collapsible-panel` / `.accordion-content`, and horizontal chip/tab strips use `scroll-snap-type: x proximity`.
* **Responsive Data Tables & Top-Layer Dialogs**: `.table-wrapper` (applied on `WarehouseInventoryPage.razor` and `BillingPage.razor` with `tabindex="0" role="region"`) provides container-aware overflow with sticky `thead` and `tbody th` headers; native `<dialog>` and `[popover]` elements use `@starting-style`, `transition-behavior: allow-discrete`, `overlay`, and `overscroll-behavior: contain` (on `dialog:modal`, `dialog::backdrop` with `overflow: hidden`, `ConfirmModal.razor`, and `MediaLightbox.razor`) to animate smoothly and prevent background scroll chaining.
* **Media Loading**: Off-screen timeline, gallery, and card images (`JourneyTimelineCard`, `RhythmTimelineItemCard`, `OperationsTodayRhythmTimeline`, `PersonCard`, `FacilityProfileView`) use `loading="lazy"` and `decoding="async"`.
* **Forced Colors Mode & Theme Compliance**: `@media (forced-colors: active)` in `ee-foundation.css` provides system-color fallbacks (`Highlight`, `CanvasText`, `ButtonText`) for focus rings, cards, dialogs, and primary controls; all portals are free of prohibited generic Tailwind blues (`#2563eb`, `#1d4ed8`, `#3b82f6`).
* **Cross-Portal Semantic Module Accents (`--mod-accent`)**: `ee-foundation.css` defines `--mod-accent`, `--mod-accent-dark`, and `--mod-accent-soft` across all three portals (`Daycare.Web`, `Parent.Web`, `Admin.Web`) via module selectors (`:has(...)` and `[data-module="planning|attendance|admissions|billing|safety|dailycare"]`), driving `.hero` accent borders, `.eyebrow` labels, primary buttons, and active tabs.

## 12. Runtime Theme Switching (`Sage`, `Slate`, `Clay`, `Fjord`)
Users across all three portals (`Daycare.Web`, `Admin.Web`, `Parent.Web`) can switch themes at runtime without reloading:
* **Themes**:
  * **Scandinavian Sage (`scandinavian`, default)**: Warm `#f7f8f5` canvas, `#557c6c` / `#263c35` forest sage accents, flat `2px` card radius (`ee-foundation.css`).
  * **Slate & Teal Operations (`slate-teal`)**: Misty slate `#e7edef` canvas, deep charcoal-teal `#182729` header/active nav/primary buttons, `#14919b` teal accents, `12px` card radius, and tabular numbers (`src/EnjoyEveryday.UI.Shared/wwwroot/css/ee-theme-slate-teal.css`, activated via `html[data-theme="slate-teal"]`).
  * **Terracotta & Warm Linen (`terracotta`)**: Warm linen `#f6f1ea` canvas, ivory `#fffdf9` cards, espresso clay `#4a2c22` header/buttons, terracotta `#b85d43` accents, `10px` card radius (`src/EnjoyEveryday.UI.Shared/wwwroot/css/ee-theme-terracotta.css`, activated via `html[data-theme="terracotta"]`).
  * **Nordic Fjord & Honey Ochre (`fjord`)**: Coastal mist `#eef2f6` canvas, fjord navy `#1d3549` header/buttons, steel-cerulean `#2d6a8e` accents, honey ochre `#c88a23` warm highlights, `8px` card radius (`src/EnjoyEveryday.UI.Shared/wwwroot/css/ee-theme-fjord.css`, activated via `html[data-theme="fjord"]`).
* **Persistence & Zero-FOUC Boot**: `src/EnjoyEveryday.UI.Shared/wwwroot/js/ee-theme.js` exposes `window.eeTheme` (`get`, `set`, `toggle`), persists the selection in `localStorage` (`ee-theme`), and syncs across tabs via `storage` events. Each portal's `App.razor` runs an inline `<head>` script to apply `data-theme` before first paint.
* **UI Switcher**: `src/EnjoyEveryday.UI.Shared/Components/ThemeSwitcher.razor` is mounted in the sidebar footer of `NavMenu.razor` across `Daycare.Web`, `Admin.Web`, and `Parent.Web`.
* **Cross-Portal Tokenization**: All shared `.css` / `.razor.css` stylesheets, Razor `<style>` blocks, inline `style="..."` attributes, and `<FluentIcon CustomColor="...">` bindings across `UI.Shared`, `Daycare.Web`, `Admin.Web`, and `Parent.Web` reference `var(--<token>, <sage-fallback>)` so every page, modal, table, card, and navigation element switches cleanly between **Sage**, **Slate**, **Clay**, and **Fjord**.
* **Automated Guardrail**: `scripts/check-theme-tokens.ps1` verifies zero bare Scandinavian hex regressions across all portals and `UI.Shared`.
* **Fluent Toast High Contrast & Mobile Polish**: `.fluent-toast` in `ee-foundation.css` overrides FluentUI's dark default background with `var(--surface)` + semantic left accent borders; `ExperiencePlanning.razor.css` collapses the 7-column calendar into a single-column mobile agenda (`<= 768px`) with `.mobile-weekday` labels; `BranchAdminDashboard.razor` surfaces an inline empty-branch switcher when an opened branch has `0` classrooms, alongside `BranchOnboardingFunnelCard.razor` and `DailyComplianceSignOffCard.razor`.
* **Component Decomposition**: `DailyCareKpiStrip.razor` (+ `.razor.css`) was extracted from `ChildDailyCareSection.razor`, and `FeeSettlementReportComponent.razor.css` was extracted from `FeeSettlementReportComponent.razor`.
* **DataProtection Persistence & PWA Shell**: All three portals (`Daycare.Web`, `Admin.Web`, `Parent.Web`) configure `AddDataProtection().SetApplicationName("EnjoyEveryday").PersistKeysToFileSystem(...)` and targeted `AddRateLimiter` (30 POST req/min per IP on `/auth/`, `/login`, `/api/`) in `Program.cs`. `Daycare.Web` and `Parent.Web` include `manifest.webmanifest`, `sw.js`, and `offline.html` for installable PWA support and branded offline fallback.
* **Print, Dev QA & Quick Actions**: `ee-foundation.css` includes `@media print` rules hiding navigation/chrome; `Daycare.Web` provides a Dev-only `/dev/ui-kit` QA route (`UiKitPage.razor`); `GlobalQuickSearch.razor` (`Ctrl+K`) supports switching themes directly; `.github/workflows/ui-ci.yml` runs `scripts/check-theme-tokens.ps1` in CI.
* **Operational Guardrails & Observability**: `BranchAdminDashboard.razor` adds a 1-click Float/Substitute Teacher dispatch modal (`StaffRosterService.DispatchFloatTeacherAsync`) and 10:00 AM / 6:00 PM cutoff alert banners; `Parent.Web/Components/Pages/Today.razor` renders a deterministic *Today at a Glance* digest; `NpgsqlConnectionFactory` wraps connections with `SlowQueryLoggingDbConnection` (`Database:SlowQueryThresholdMs`, default `250ms`); `DatabaseRetentionAndBackupVerificationService` audits DB size, DataProtection key-ring, and >90-day photo retention daily.






