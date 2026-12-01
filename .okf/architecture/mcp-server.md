# EnjoyEveryday Native MCP Server

## 1. Overview
EnjoyEveryday exposes a built-in **Model Context Protocol (MCP)** server directly inside `EnjoyEveryday.Api` using JSON-RPC 2.0 (`POST /mcp` and `GET /mcp/sse`), secured by Personal Access Tokens (`eed_pat_...`) via `AgentTokenAuthenticationHandler`.

- **Endpoint**: [`src/EnjoyEveryday.Api/Mcp/McpController.cs`](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/src/EnjoyEveryday.Api/Mcp/McpController.cs)
- **Executor**: [`src/EnjoyEveryday.Api/Mcp/McpToolExecutor.cs`](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/src/EnjoyEveryday.Api/Mcp/McpToolExecutor.cs)
- **Local Stdio Bridge**: [`scripts/mcp-bridge.cjs`](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/scripts/mcp-bridge.cjs)
- **User Guide & Inspector Setup**: [`docs/MCP_USER_GUIDE.md`](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/docs/MCP_USER_GUIDE.md)

---

## 2. Available MCP Tools by Role

### Staff & Educators (15 tools)
- **Organization & Discovery**: `list_organizations`, `list_branches`, `list_classrooms`, `list_teachers`, `list_children`
- **Child Safety & Daily Care**: `get_child_profile`, `get_child_care_summary`, `get_classroom_roster`, `get_emergency_contacts`
- **Attendance**: `get_attendance_summary`, `get_branch_attendance_roster`, `get_attendance_alerts`
- **Curriculum & Comms**: `recommend_curriculum_experiences`, `get_today_activities_feed`, `list_announcements`

### BranchAdmin & OrganizationAdmin (+7 tools, 22 total)
- **Operations & Ratios**: `get_organization_metrics`, `get_staff_coverage_and_ratios`, `get_branch_daily_operations_summary`
- **Admissions Pipeline**: `get_admissions_overview`, `list_admissions_applications`, `get_classroom_vacancies`
- **Billing**: `get_billing_invoices`

### Parent (2 tools)
- `get_child_care_summary`, `send_educator_message`

---

## 3. Quick Connection via MCP Inspector / Antigravity
* **Command**: `node`
* **Arguments**:
  ```text
  --no-warnings
  c:\MyDrive\ProjectDrive\EnjoyEveryDay\scripts\mcp-bridge.cjs
  https://localhost:7013/mcp
  ```
* **Environment**: `AUTHORIZATION=Bearer eed_pat_rVDdnKbgq4fYG6UuxFxliSIP8G_38Xzvasx9VotgqBA`
