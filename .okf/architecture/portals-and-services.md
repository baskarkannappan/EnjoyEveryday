---
okf_version: "0.2.0"
type: concept
title: "Portals, Services, and Port Topology"
description: "Network topology, hosting ports, process boundaries, and cross-project references."
parent: "index.md"
status: active
generated: "2026-11-05"
tags:
  - architecture
  - topology
  - ports
  - hosting
---

# Portals, Services, and Port Topology

## Solution Project Map

```
EnjoyEveryday.slnx
├── Presentation Layer (Blazor Interactive Server / Web)
│   ├── EnjoyEveryday.Daycare.Web   (Port 7003)        -> Staff, Teachers, Branch & Org Admins
│   ├── EnjoyEveryday.Admin.Web     (Port 7004)        -> Platform Admins, System Config, Warehouse
│   └── EnjoyEveryday.Parent.Web    (Port 7005)        -> Families, Guardians, Timeline, Messages
├── Backend Services Layer
│   ├── EnjoyEveryday.Api           (Port 5001)        -> REST APIs for mobile and integrations
│   └── EnjoyEveryday.AiAgent       (Port 8000 / ADK)  -> Python Google ADK Agent
├── Shared & Core Libraries
│   ├── EnjoyEveryday.UI.Shared     -> Reusable Razor components (Attendance, DailyCare, Modals)
│   ├── EnjoyEveryday.Application   -> CQRS / Business services & workflows
│   ├── EnjoyEveryday.Domain        -> Entities, repository interfaces (`IPortalAuthRepository`, `IOrganizationPermissionRepository`), value objects
│   ├── EnjoyEveryday.Infrastructure-> Dapper, PostgreSQL connections, repositories, file storage
│   └── EnjoyEveryday.Shared        -> Tenancy, Auth definitions (RoleTemplates, Permissions)
```

> [!NOTE]
> Web portals (`Daycare.Web`, `Admin.Web`, `Parent.Web`) delegate all authentication/branch/permission database access to `IPortalAuthRepository`, `IBranchRepository`, `IOrganizationPermissionRepository`, and `IPlatformAdminService` (no direct `Dapper` or `IDbConnectionFactory` usage in Razor pages or `AuthEndpoints`). Large Razor views use `.razor.cs` code-behinds.

## Running Port Map

| Application | Visual Studio / Local Host Port | Docker Desktop Test Port | Primary Audience | Key Entry Routes |
|:---|:---|:---|:---|:---|
| **Daycare Web** | `https://localhost:7003` | `http://localhost:8081` | Teachers, Branch Admins, Org Admins | `/`, `/today`, `/management/attendance`, `/attendance/monthly`, `/today-activities`, `/planning` |
| **Platform Admin** | `https://localhost:7004` | `http://localhost:8084` | Platform Admins & Operations | `/tenants`, `/warehouse`, `/catalog`, `/matrix` |
| **Parent Web** | `https://localhost:7005` | `http://localhost:8085` | Parents & Guardians | `/`, `/today`, `/journey`, `/memories`, `/messages`, `/family` |
| **REST API** | `https://localhost:7013` / `http://localhost:5165` | `http://localhost:8082` | External integrations, mobile apps | `/swagger` |
| **AI Agent** | `http://localhost:8000` | `http://localhost:8083` | FastAPI / Google ADK services | `/docs` |
| **PostgreSQL 15** | `localhost:5433` | `db:5432` (internal) | Database Server | Database: `enjoyeveryday`, User: `postgres` |

## Browser Tab Title Conventions
To ensure immediate differentiation when multiple portals and browser tabs are open concurrently:
* **Daycare Web (7003)**: Prefixed with `Daycare Web — <PageName>` (Fallback in `App.razor`: `<title>Daycare Web</title>`).
* **Platform Admin (7004)**: Prefixed with `Platform Admin — <PageName>` (Fallback in `App.razor`: `<title>Platform Admin</title>`).
* **Parent Portal (7005)**: Prefixed with `Parent Portal — <PageName>` (Fallback in `App.razor`: `<title>Parent Portal</title>`).

## Docker Containerization & Deployment
* **Docker Compose**: Orchestrates `db` (`postgres:16-alpine`), `api` (`enjoyeveryday-api`), `ai-service` (`enjoyeveryday-ai-service`, internal port `8000` only), `web` (`enjoyeveryday-ui`), `admin-web`, and `parent-web` on `enjoyeveryday-net` using immutable GHCR SHA tags (`${AI_TAG}`, `${API_TAG}`, `${UI_TAG}`).
* **Local Source-Build Override**: `docker-compose.local.yml` enables local `docker compose -f docker-compose.yml -f docker-compose.local.yml up -d --build` in Docker Desktop.
* **Enterprise Rollout & Rollback**: [`scripts/deploy.ps1`](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/scripts/deploy.ps1) performs single-service updates with healthcheck gating and automatic/manual rollback via `.deploy-history.json`.
* **CI/CD Workflows**: Path-filtered GitHub Actions in `.github/workflows/` (`ai-service-ci.yml`, `api-ci.yml`, `ui-ci.yml`, `database-ci.yml`, `deployment-validation.yml`, `production-deploy.yml`, and `local-dev-deploy.yml` for self-hosted Docker Desktop auto-deployment).
* **Developer Guides**:
  * [AI Service Deployment & Comms Guide](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/docs/ai-service-deployment-and-comms.md): FastAPI Docker, GHCR, service auth, and rollback runbook.
  * [Visual Studio Developer Guide](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/docs/developer-guide-visual-studio.md): Running and debugging in VS 2022.
  * [Docker Desktop Deployment Guide](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/docs/docker-desktop-deployment-guide.md): Local containerized multi-tier testing.

## Dependencies & UI Component Sharing
* All common daycare controls (Attendance tables, daily care sections, modals) live in `EnjoyEveryday.UI.Shared`.
* Both `Daycare.Web` and `Admin.Web` reference `UI.Shared`.
* `ee-foundation.css` in `UI.Shared/wwwroot/css/` enforces standard theme variables, typography (`--ee-font`), and standard zoom (`0.82`).

## Android TWA Packaging (Daycare & Parent Portals)
* Both `EnjoyEveryday.Daycare.Web` (`com.enjoyeveryday.daycare`) and `EnjoyEveryday.Parent.Web` (`com.enjoyeveryday.parent`) expose `192x192` / `512x512` PNG icons in `manifest.webmanifest`, `/.well-known/assetlinks.json` (configured via `TWA:AndroidPackageName` and `TWA:Sha256Fingerprints`), and `wwwroot/js/twaReconnect.js` for automatic Blazor circuit recovery on app resume.

