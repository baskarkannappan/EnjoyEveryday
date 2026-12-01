# EnjoyEveryday – Page Modernization Plan
**Target Application**: `src/EnjoyEveryday.Daycare.Web`  
**Initiative**: Premium UI/UX Modernization (Phase 0 Plan)  
**Date**: November 2026

---

## 1. Phased Execution Roadmap

To ensure zero downtime, preserve business logic and database integrity, and allow visual review at each milestone, the modernization follows a structured 4-phase rollout:

```mermaid
flowchart TD
    P0["Phase 0: UI Audit & Proposal (Completed)"] --> P1["Phase 1: Design Tokens & Shared Styles (Awaiting Approval)"]
    P1 --> P2["Phase 2: Sample Pages (Org Admin Dashboard & Experience Planning)"]
    P2 --> REV["User Review & Visual Approval"]
    REV --> P3["Phase 3: Rollout Across Modules (Daycare.Web)"]
    P3 --> P4["Phase 4: Responsive & Accessibility Validation"]
```

---

## 2. Phase Details & Scope

### Phase 1: Theme & Shared Styling Architecture (Daycare.Web)
- **Goal**: Inject new Scandinavian nature-inspired design tokens into `src/EnjoyEveryday.Daycare.Web/wwwroot/app.css` and `customstyles.css` without modifying shared library contracts.
- **Key Enhancements**:
  - Introduce full suite of `--ee-*` design tokens (colors, soft surfaces, radii, shadows, typography scale).
  - Modernize buttons (`.primary`, `.secondary`, `.btn-soft`) with 8px radius, refined elevation, and smooth transitions.
  - Upgrade base card styles (`.snapshot-card`, `.panel-card`, `.action-card`) with 14px radius and dual-tone surface accents.
  - Elevate `NavMenu.razor` with active item indicator strips, refined group headers, and quick-search styling.

### Phase 2: Sample Page Modernization (Visual Reference Pages)
Modernize the two cornerstone pages requested:

#### 1. Organization Admin Dashboard (`OrgAdminDashboard.razor` & `.css`)
- **Page Header**: Refined `PageHero` with clean branch context pill and distinct primary actions.
- **KPI Metrics Strip**:
  - Re-craft the 5 snapshot cards with domain-specific accent palettes (Children In Care, Staff on Duty, Incidents, Daily Care, Statutory Compliance).
  - Clean numeric typography (bold count, muted denominator, micro status indicators).
- **Attention Center & Operations Rhythm**:
  - Upgrade list containers with soft borders, clear priority indicator badges, and smooth action buttons.
  - Elevate classroom occupancy and teacher ratio widgets with clear visual gauge meters.
- **Shortcuts & Management Grid**:
  - Clean action tiles with dedicated icon backdrops.

#### 2. Experience Planning Calendar (`ExperiencePlanning.razor` & `.css`)
- **Calendar Layout & Month Header**:
  - Re-style month control bar with refined period navigator, classroom/branch selector pills, and AI assistant trigger.
  - Re-architect 7-column calendar grid with rounded day headers, current day ring indicator, and subtle weekend shading.
- **Activity & Experience Event Chips**:
  - Introduce color-coded domain accents (Sensory, Art, STEM, Motor, Social).
  - Material kit badge integration, clean time labels, and clear status indicators (Scheduled, In Progress, Completed, Historical-Locked).
- **Right Context Panels**:
  - "Materials & Warehouse" card with modern marketplace shortcut.
  - "EnjoyEveryday Intelligence" AI panel with glowing subtle accent and action buttons.
  - "Rhythm Balance" with color-coded proportional bar graphs.

### Phase 3: Application-Wide Module Modernization
Once Phase 2 is reviewed and approved, apply the exact same design tokens and components to all remaining modules in `EnjoyEveryday.Daycare.Web`:
- **Attendance**: `AttendanceOverview`, `ClassroomAttendance`, `MonthlyAttendance` (Soft blue verification accents).
- **Admissions & Children**: `EnrollmentPipeline`, `ChildEnrollment`, `Children`, `ChildJourney` (Sand & Terracotta warmth).
- **Daily Care**: `DailyCarePage`, `DailyCarePlansPage`, `DailyCareSuppliesPage` (Warm honey & comfort accents).
- **Organization & Branches**: `BranchAdminDashboard`, `BranchDetail`, `Classrooms`, `StaffRoster`, `Teachers`, `Management`.
- **Safety & Trust**: `SafetyTrust`, `EmergencyContacts`, `EmergencyFloorMap`, `ConsentSigning`.
- **Intelligence & Gifting**: `Intelligence.razor`, `ClassroomGiftingOverview`.
- **Settings & Profile**: `UserProfile`, `CustomRoles`, `Settings`.

### Phase 4: Validation & Quality Assurance
- Zero functional regression (verify all Blazor event callbacks, modals, authorization guards, and branch lock states work as intended).
- Responsive layout verification (Desktop 1440px/1920px, Tablet 768px-1024px, Mobile 375px-480px).
- Verify compliance with repo rules: no automated build loops, no automated tests unless requested, update OKF documentation.
