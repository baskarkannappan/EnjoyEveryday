# EnjoyEveryday Constitution

## Core Principles

### I. OKF-First Discovery & Continuous Maintenance (NON-NEGOTIABLE)
Every agent and SpecKit workflow MUST consult `.okf/index.md` and the relevant `.okf/` bundle (`architecture`, `security-and-auth`, `features`, `database`, `troubleshooting`) **before** performing exploratory code searches (`rg`, `grep`, directory walking). Whenever a bug fix or feature modifies a flow, database table/function, security rule, route, or infrastructure setup, the corresponding `.okf/` document(s) MUST be updated in the same task.

### II. SpecKit Bug-Fix & Feature Discipline
- **Bug Reports & GitHub Issues**: Follow the SpecKit Bug Triage extension workflow:
  1. `speckit-bug-assess` — Consult `.okf/` first, assess root cause against the codebase, and write the assessment under `.specify/bugs/<slug>/`.
  2. `speckit-bug-fix` — Apply the minimal, root-cause fix and update `.okf/`.
  3. `speckit-bug-test` — Verify the fix (respecting Section V test/build policies) and record the verification report.
- **New Features**: Follow `speckit-specify` → `speckit-clarify` (if needed) → `speckit-plan` → `speckit-tasks` → `speckit-implement` → update `.okf/`.

### III. EnjoyEveryday Design System & UI Standards
All UI work MUST follow `GEMINI.md` and `.agents/rules/enjoyeveryday_theme.md`: warm Scandinavian sage/earth palette (`--bg: #f5f5ef`, `--accent: #557c6c`, `--accent-dark: #31523c`), `PageHero` page structure, `ee-foundation.css` type scale, and mobile-first grids. Generic cold Tailwind blues, dark mode, and ad-hoc unstyled tables are prohibited.

### IV. Rules-First & AI Cost-Control Architecture
Ordinary deterministic application code and PostgreSQL handle auth, tenancy, attendance, scheduling, billing, and validation. Google ADK AI runs only on-demand with strict data minimization, deterministic fallbacks, and zero AI-controlled business decisions.

### V. Build, Test & Git Governance
- Do NOT run `dotnet test`, `dotnet build`, `git commit`, or `git push` unless explicitly instructed by the user.
- When a build IS requested, use targeted `--no-restore` project builds (`dotnet build src/EnjoyEveryday.Daycare.Web/EnjoyEveryday.Daycare.Web.csproj --no-restore`) with `BypassSandbox: true`, never full solution builds for UI/single-project changes.

## Governance
This constitution works alongside `GEMINI.md` and `.agents/rules/*`. In any conflict, `GEMINI.md` user rules take precedence.

**Version**: 1.0.0 | **Ratified**: 2026-12-08 | **Last Amended**: 2026-12-08
