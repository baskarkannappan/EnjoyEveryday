# EnjoyEveryday — Beginner Guide: After Fixing a Bug (Commit → Docker Test → Production)

This step-by-step guide is for any new developer (fresher) working on **EnjoyEveryday**. Follow these exact steps from picking up a bug to deploying it safely to Azure Production.

---

## Visual Workflow

```mermaid
flowchart LR
    A["1. GitHub Issue"] --> B["2. SpecKit Fix + Update .okf/"]
    B --> C["3. Commit & Push to develop"]
    C --> D["4. PR: develop -> release"]
    D --> E["5. GitHub CI Builds :release"]
    E --> F["6. Test in Local Docker Desktop"]
    F --> G["7. Approve Deploy to Azure Prod"]
    G --> H["8. Verify Live & Close Issue"]
```

---

## Step-by-Step Instructions

### Step 1: Log or Pick a GitHub Issue
* Open **GitHub → Issues → New issue → Bug Report (SpecKit Bug Triage)**.
* Fill in the **Affected Portal**, **OKF Knowledge Area**, and **Steps to Reproduce**.

---

### Step 2: Fix the Bug (SpecKit + `.okf/` First)
1. **Always check `.okf/` first** (start at [`.okf/index.md`](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.okf/index.md)) before searching code.
2. Use the SpecKit Bug Triage workflow:
   * `/speckit-bug-assess` — assesses root cause and creates `.specify/bugs/<slug>/assessment.md`.
   * `/speckit-bug-fix` — applies the fix and creates `.specify/bugs/<slug>/fix.md`.
   * Bump `<Version>` in `src/EnjoyEveryday.Daycare.Web/EnjoyEveryday.Daycare.Web.csproj` and add a release note entry in `src/EnjoyEveryday.Daycare.Web/Components/Pages/VersionInfo.razor`.
   * Update the matching `.okf/` doc if any behavior, UI rule, or DB table changed.
3. *(Note: Do **not** run `dotnet test` or full-solution `dotnet build` unless requested; for a quick compile check on one project, use `dotnet build src/<Project>/<Project>.csproj --no-restore`.)*

---

### Step 3: Commit & Push to `develop`
Make sure no secret files (`.env.*`) are included, then commit and push:

```powershell
git status
git add -A
git commit -m "fix(area): short description (#<issue-number>)"
git push origin develop
```

---

### Step 4: Merge `develop` → `release` (Builds the Container)
1. Open GitHub and create a Pull Request: **`release` ← `develop`**
   `https://github.com/baskarkannappan/EnjoyEveryday/compare/release...develop`
2. Merge the PR.
3. Merging into `release` automatically triggers the matching CI workflow (`UI CI`, `API CI`, or `AI Service CI`), which builds the Docker image and pushes the `:release` tag to `ghcr.io`.
4. Once CI finishes, **`Production Deploy & Rollback`** starts automatically and **pauses** at the `production` approval gate.

---

### Step 5: Test the `:release` Container Locally in Docker Desktop *(Before Approving)*
While the GitHub workflow is waiting for your approval, pull and test the exact `:release` containers on your laptop:

```powershell
.\scripts\install-local-docker.ps1 -Tag release
```

*(Tip: If you want to test local code changes **before** pushing to GitHub, run `.\scripts\install-local-docker.ps1 -LocalBuild` instead.)*

Verify your fix in your local browser.

---

### Step 6: Approve Production Rollout in GitHub Actions
1. Go to **GitHub → Actions → Production Deploy & Rollback**.
2. Open the waiting run.
3. Click **Review deployments** → check **`production`** → click **Approve and deploy**.
4. GitHub Actions logs into Azure (`AZURE_CREDENTIALS`), updates the `:release` container on the matching App Service(s) in `rg-enjoyeveryday-prod`, and restarts them.

*(If you ever only changed a config/workflow file and need to trigger a deploy manually: **Actions → Production Deploy & Rollback → Run workflow → Branch: `release` → `target_tag: release`**.)*

---

### Step 7: Verify Live & Close the Issue
1. Open the live Azure URL (for example, Daycare Web) and confirm the bug is fixed in **Production** mode.
2. Close the GitHub Issue (or run `/speckit-bug-test slug=<slug>` to record final verification).
