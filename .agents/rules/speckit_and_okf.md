# SpecKit + OKF Workflow Rule

When working on a **GitHub Issue**, bug report, or feature request in this repository:

1. **Read `.okf/` First (Mandatory)**:
   - Start at `.okf/index.md` and read the relevant `.okf/` bundle (`features/*`, `database/*`, `security-and-auth/*`, `architecture/*`, `troubleshooting/*`) before searching source files.
2. **Use the SpecKit Bug Triage Extension for Bugs**:
   - Run **`speckit-bug-assess`** → **`speckit-bug-fix`** → **`speckit-bug-test`** (assessments/reports stored in `.specify/bugs/<slug>/`).
3. **Use Core SpecKit for Features**:
   - Run **`speckit-specify`** → **`speckit-plan`** → **`speckit-tasks`** → **`speckit-implement`** (and **`speckit-taskstoissues`** when exporting tasks to GitHub Issues).
4. **Bump Version & Update `.okf/` Before Finishing**:
   - On every bug fix or feature release, bump `<Version>` in `src/EnjoyEveryday.Daycare.Web/EnjoyEveryday.Daycare.Web.csproj` and add a release note entry in `src/EnjoyEveryday.Daycare.Web/Components/Pages/VersionInfo.razor`.
   - Always update the affected `.okf/` file(s) in the same task as your fix or feature.
5. **Respect `GEMINI.md` Constraints**:
   - Never run `dotnet test`, `dotnet build`, `git commit`, or `git push` unless the user explicitly asks.
