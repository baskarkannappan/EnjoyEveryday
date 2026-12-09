---
okf_version: "0.2.0"
type: bundle_index
title: "Architecture & Domain Model"
description: "Core architectural boundaries, organizational structures, multi-tenancy isolation, UI design system, and domain aggregates."
parent: "../index.md"
status: active
generated: "2026-11-05"
tags:
  - architecture
  - multi-tenancy
  - domain-entities
  - ports
  - ai-rules
  - design-system
---

# Architecture & Domain Model

This bundle details the domain architecture of EnjoyEveryday, multi-tenant boundaries, and how organizations, branches, classrooms, staff, and children relate.

## Concepts in this Bundle

* **[domain-model.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.okf/architecture/domain-model.md)**: Complete organizational entity hierarchy (`Organization` -> `Branch` -> `Classroom` -> `Teacher` & `Child`).
* **[multi-tenancy.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.okf/architecture/multi-tenancy.md)**: Tenant isolation model, database tenancy column rules, and `TenantContext` resolution.
* **[ui-design-system.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.okf/architecture/ui-design-system.md)**: Scandinavian-crafted aesthetic, sage green color tokens, typography, and standard card/button patterns.
* **[portals-and-services.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.okf/architecture/portals-and-services.md)**: Network topology, hosting ports (7003, 7004, 7002, 5001), and project dependency boundaries.
* **[ai-agent-architecture.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.okf/architecture/ai-agent-architecture.md)**: Rules-first philosophy, bounded Google ADK integration, cost control, and deterministic fallbacks.
* **[azure-deployment-strategy.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.okf/architecture/azure-deployment-strategy.md)**: Production deployment architecture on Microsoft Azure ($35/mo startup stack), Blazor Server ARR affinity, PgBouncer pooling, and CI/CD automation.
* **[azure-production-topology.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.okf/architecture/azure-production-topology.md)**: Low-cost solo-developer topology using Azure Container Apps + PostgreSQL Flexible Server B1ms (~$22/mo or ~₹1,800 INR).
* **[mcp-server.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.okf/architecture/mcp-server.md)**: Native EnjoyEveryday MCP server (`POST /mcp`), role-filtered tool catalog (22 Admin/Staff tools, 2 Parent tools), and local stdio bridge.
* **[azure-deployment-central-india.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/docs/azure-deployment-central-india.md)**: Lowest-cost production deployment runbook for Central India region with INR billing (~₹2,600/mo), PostgreSQL Flexible Server, Azure Key Vault, and Managed Identity.
* **[azure-production-recreation-runbook.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/docs/azure-production-recreation-runbook.md)**: Verified step-by-step Azure Portal recreation guide (`South India`, `B1ms` + `B1` container apps, `ASPNETCORE_FORWARDEDHEADERS_ENABLED`, Key Vault IAM, schema parity script, and `PlatformAdmin` seeding).
* **[constitution.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/.specify/memory/constitution.md)**: SpecKit project constitution, OKF-first discovery & maintenance rules, and Bug Triage workflow (`speckit-bug-assess` → `speckit-bug-fix` → `speckit-bug-test`) paired with GitHub Issue templates in `.github/ISSUE_TEMPLATE/`.
* **[developer-bugfix-and-release-guide.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/docs/developer-bugfix-and-release-guide.md)**: Beginner-friendly step-by-step workflow from GitHub Issue → SpecKit fix → `develop` → `release` → local Docker Desktop test (`install-local-docker.ps1 -Tag release`) → Azure Production approval.
