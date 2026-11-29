# EnjoyEveryday MCP Server User & Integration Guide

The **Model Context Protocol (MCP)** server for EnjoyEveryday provides an open standard, AI-native interface directly integrated into `EnjoyEveryday.Api`. It exposes **22 domain tools** to AI agents, coding assistants (Antigravity, Cursor, Claude Code, Copilot), and debugging tools (MCP Inspector) without requiring extra infrastructure.

---

## 1. Architectural Blueprint

```mermaid
flowchart TD
    subgraph Clients["AI Clients & Debuggers"]
        AG["Antigravity IDE"]
        INSP["MCP Inspector"]
        CUR["Cursor / Claude Code"]
    end

    subgraph BridgeLayer["Stdio-to-HTTP Bridge"]
        BR["scripts/mcp-bridge.cjs<br/>(Node.js CLI)"]
    end

    subgraph BackendAPI["EnjoyEveryday.Api (Port 7013 / 8082)"]
        AUTH["AgentTokenAuthenticationHandler<br/>(Verifies eed_pat_... tokens)"]
        CTRL["McpController.cs<br/>(JSON-RPC 2.0 /mcp & /mcp/sse)"]
        EXEC["McpToolExecutor.cs<br/>(In-Memory Service Dispatcher)"]
        SVCS["Domain Services<br/>(Attendance, Billing, Children, Roster)"]
    end

    subgraph Database["PostgreSQL (localhost:5433)"]
        DB[(enjoyeveryday)]
    end

    AG -->|stdio| BR
    INSP -->|stdio| BR
    CUR -->|stdio| BR
    BR -->|POST /mcp with Bearer PAT| AUTH
    AUTH --> CTRL
    CTRL --> EXEC
    EXEC --> SVCS
    SVCS --> DB
```

### Why Built Directly Inside `EnjoyEveryday.Api`?
1. **Zero Extra Hosting Costs**: Ships inside the existing API Docker image and App Service/Container App.
2. **Atomic Upgrades**: Tool schemas, C# DTO contracts, and database procedures always upgrade together.
3. **Enterprise Security & Tenancy**: Automatically inherits `X-Tenant-Id` isolation, rate limiting (`ApiSlidingWindow`), and hashed Personal Access Tokens (`eed_pat_...`).
4. **Zero Network Latency**: Executes application services in-memory without double HTTP hops.

---

## 2. Authentication & Role-Based Tool Visibility

Authentication is enforced via **Personal Access Tokens (PAT)** stored in `agent_personal_access_tokens`:
* **Header Format**: `Authorization: Bearer eed_pat_<token_hash>`
* **Development Token**: `eed_pat_rVDdnKbgq4fYG6UuxFxliSIP8G_38Xzvasx9VotgqBA`
* **Default Dev Tenant**: `10000000-0000-0000-0000-000000000001`
* **Default Dev Org**: `20000000-0000-0000-0000-000000000001`

### Tool Scopes by Role
* **Parent**: Receives 2 tools (`get_child_care_summary`, `send_educator_message`).
* **Educator / Staff**: Receives 15 tools (Classrooms, Children profiles, Daily Care, Curriculum recommendations, Attendance).
* **BranchAdmin / OrganizationAdmin**: Receives all **22 tools** (including Ratios, Admissions pipelines, Vacancies, and Billing invoices).

---

## 3. Comprehensive Tool Catalog (22 Tools)

### A. Organization & Personnel Discovery
| Tool Name | Parameters | Description |
|:---|:---|:---|
| `list_organizations` | *(none)* | Lists all organizations registered in the platform |
| `list_branches` | `organizationId` (UUID, optional) | Lists all operating branches under an organization |
| `list_classrooms` | `branchId` (UUID, optional) | Lists classrooms, capacities, age groups, and branch assignments |
| `list_teachers` | *(none)* | Lists all teachers, employee numbers, status, and names |
| `get_organization_metrics` | `organizationId` (UUID, optional) | Returns total children, active classrooms, staff counts, and attendance stats |

### B. Children, Medical Alerts & Care
| Tool Name | Parameters | Description |
|:---|:---|:---|
| `list_children` | `classroomId` (UUID, optional) | Lists enrolled children, birthdays, classroom assignments, and enrollment status |
| `get_child_profile` | `childId` (UUID, required) | Returns complete child file: authorized guardians, medical alerts, allergies |
| `get_child_care_summary` | `childId` (UUID, required), `date` (YYYY-MM-DD, optional) | Retrieves verified daily diaper changes, nap durations, meal portions, and bottles |
| `get_classroom_roster` | `classroomId` (UUID, required) | Real-time classroom headcount, present/absent list, and medical care plans |
| `get_emergency_contacts` | `organizationId` (UUID, optional), `branchId` (UUID, optional) | Active emergency contacts and phone numbers for branches |

### C. Attendance & Compliance
| Tool Name | Parameters | Description |
|:---|:---|:---|
| `get_attendance_summary` | `date` (YYYY-MM-DD, optional) | Daily high-level attendance summary across the daycare |
| `get_branch_attendance_roster` | `branchId` (UUID, required), `date` (YYYY-MM-DD, optional) | Detailed check-in and check-out timestamps and status per child |
| `get_attendance_alerts` | `date` (YYYY-MM-DD, optional) | Identifies missing attendance logs, unexpected absences, or gate discrepancies |
| `get_staff_coverage_and_ratios` | `branchId` (UUID, required), `date` (YYYY-MM-DD, optional) | Audits statutory educator-to-child ratio compliance per classroom |
| `get_branch_daily_operations_summary` | `branchId` (UUID, required) | Comprehensive branch briefing: attendance rate, meals served, open alerts |

### D. Learning, Curriculum & Announcements
| Tool Name | Parameters | Description |
|:---|:---|:---|
| `recommend_curriculum_experiences` | `theme` (string, required), `durationMinutes` (int, optional) | Searches curriculum catalog and recommends Montessori/experiential activities |
| `get_today_activities_feed` | `date` (YYYY-MM-DD, optional), `branchId` (UUID, optional), `classroomId` (UUID, optional) | Feed of scheduled activities, primary teachers, and room timelines |
| `list_announcements` | `organizationId` (UUID, optional), `branchId` (UUID, optional) | Active notices, parent alerts, and urgent daycare announcements |

### E. Admissions & Commercial Operations
| Tool Name | Parameters | Description |
|:---|:---|:---|
| `get_admissions_overview` | `branchId` (UUID, optional) | Pipeline counts: inquiries, scheduled tours, applied, waitlist, accepted |
| `list_admissions_applications` | `branchId` (UUID, optional), `stage` (string, optional), `search` (string, optional) | Search and inspect pending student enrollment applications |
| `get_classroom_vacancies` | `branchId` (UUID, optional) | Room-by-room capacity, current enrollments, and available spots |
| `get_billing_invoices` | `status` (Draft/Issued/Unpaid/Paid, optional), `organizationId` (UUID, optional) | Family billing invoices, outstanding amounts, and payment statuses |

---

## 4. How to Connect & Test

### A. In MCP Inspector (Visual Web UI)
1. Run `EnjoyEveryday.Api` in Visual Studio (`https://localhost:7013`).
2. In MCP Inspector, click **Add Server**:
   * **Server ID**: `enjoyeveryday`
   * **Transport**: `stdio (local process)`
   * **Command**: `node`
   * **Arguments** *(one per line)*:
     ```text
     --no-warnings
     c:\MyDrive\ProjectDrive\EnjoyEveryDay\scripts\mcp-bridge.cjs
     https://localhost:7013/mcp
     ```
   * **Environment**:
     ```text
     AUTHORIZATION=Bearer eed_pat_rVDdnKbgq4fYG6UuxFxliSIP8G_38Xzvasx9VotgqBA
     ```
   * **Working directory**: `c:\MyDrive\ProjectDrive\EnjoyEveryDay`
3. Click **Add** $\rightarrow$ Toggle switch to **Connect** $\rightarrow$ Click **Tools** to inspect and test all 22 tools.

---

### B. In Antigravity (`mcp_config.json`)
The bridge is pre-configured in `C:\Users\Baska\.gemini\antigravity\mcp_config.json`:
```json
{
  "mcpServers": {
    "enjoyeveryday": {
      "command": "node",
      "args": [
        "--no-warnings",
        "c:\\MyDrive\\ProjectDrive\\EnjoyEveryDay\\scripts\\mcp-bridge.cjs",
        "https://localhost:7013/mcp"
      ],
      "env": {
        "AUTHORIZATION": "Bearer eed_pat_rVDdnKbgq4fYG6UuxFxliSIP8G_38Xzvasx9VotgqBA"
      }
    }
  }
}
```
Open **Additional Options (`...`) $\rightarrow$ MCP Servers $\rightarrow$ Reload**.

---

### C. In Cursor (`.cursor/mcp.json`)
```json
{
  "mcpServers": {
    "enjoyeveryday": {
      "command": "node",
      "args": [
        "--no-warnings",
        "c:\\MyDrive\\ProjectDrive\\EnjoyEveryDay\\scripts\\mcp-bridge.cjs",
        "https://localhost:7013/mcp"
      ],
      "env": {
        "AUTHORIZATION": "Bearer eed_pat_rVDdnKbgq4fYG6UuxFxliSIP8G_38Xzvasx9VotgqBA"
      }
    }
  }
}
```

---

## 5. Troubleshooting Guide

| Issue | Root Cause | Solution |
|:---|:---|:---|
| **`fetch failed`** | API is not running on port 7013, or self-signed cert was rejected | Ensure `EnjoyEveryday.Api` is running in Visual Studio. `mcp-bridge.cjs` automatically sets `NODE_TLS_REJECT_UNAUTHORIZED=0` for localhost. |
| **`401 Unauthorized`** | Missing or invalid PAT token | Check `AUTHORIZATION=Bearer eed_pat_...` in environment variables. Verify token exists in database table `agent_personal_access_tokens` where `is_revoked = false`. |
| **Only 2 tools visible** | Token belongs to a user with `Parent` role | Use an admin/educator PAT token to view the full 22-tool catalog. |
| **Empty arrays returned (`[]`)** | Tenant mismatch or no seed data | Pass the dev tenant header or optional `branchId`/`organizationId` variables (`20000000-0000-0000-0000-000000000001`). |
