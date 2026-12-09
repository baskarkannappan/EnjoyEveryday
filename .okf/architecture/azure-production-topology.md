# Azure Production Topology & Solo Developer Architecture

> [!NOTE]
> The current live demo deployment in `rg-enjoyeveryday-prod` uses **Azure App Service (`asp-enjoyeveryday-prod`, Basic `B1`)** in `southindia` rather than Container Apps. See [azure-diagnostics-and-mcp-notes.md](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/docs/azure-diagnostics-and-mcp-notes.md) for the live resource inventory, Azure MCP setup, and performance diagnostics.

## 1. Executive Summary & Design Goals
- **Developer Model**: Solo full-stack engineer maintaining EnjoyEveryday end-to-end.
- **Priorities**: Maximum uptime, zero server/OS administration, automated backups, and minimal cloud bill (~$20–$25 USD or ~₹1,800–₹2,200 INR per month).
- **Core Technology**: Azure Container Apps (Serverless Containers) + Azure Database for PostgreSQL Flexible Server (Burstable B1ms) + Azure Blob Storage + Azure Key Vault.

---

## 2. Resource Hierarchy Tree

```
Resource Group: rg-enjoyeveryday-prod
│
├── 1. Azure Key Vault (Standard)
│      └── kv-enjoyeveryday-prod (Holds DB passwords, OAuth keys, AI tokens)
│
├── 2. Azure Storage Account (Standard LRS)
│      └── stenjoyeverydayprod (Blob containers: moments, photos, documents)
│
├── 3. Azure Database for PostgreSQL Flexible Server (Burstable B1ms)
│      ├── Server: psql-enjoyeveryday-prod
│      ├── PgBouncer: Enabled (Port 6432)
│      └── Database: enjoyeveryday (Port 6432)
│
├── 4. Log Analytics Workspace
│      └── log-enjoyeveryday-prod (Per-GB, 30 days retention)
│
└── 5. Azure Container Apps Environment
       └── cae-enjoyeveryday-prod
           ├── External Ingress (Public Internet):
           │   ├── app-enjoyeveryday-daycare (Port 8080 - Educator Web Portal)
           │   ├── app-enjoyeveryday-parent (Port 8080 - Parent Web Portal)
           │   └── app-enjoyeveryday-admin (Port 8080 - Platform Admin Portal)
           │
           └── Internal Ingress (Private Virtual Network):
               ├── app-enjoyeveryday-api (Port 8080 - Core REST API)
               └── app-enjoyeveryday-ai (Port 8000 - Python FastAPI Service)
```

---

## 3. Resource Specifications & Cost Matrix

| Resource | Azure Name | SKU / Tier | Scaling / Sizing | Est. Monthly Cost |
|:---|:---|:---|:---|:---|
| **Resource Group** | `rg-enjoyeveryday-prod` | Free | Region: Central India or Canada Central | $0.00 |
| **PostgreSQL DB** | `psql-enjoyeveryday-prod` | Burstable B1ms | 1 vCPU, 2 GB RAM, 32 GB Storage, PgBouncer: ON | ~$15.00 / ₹1,200 (12-mo Free Tier eligible) |
| **Key Vault** | `kv-enjoyeveryday-prod` | Standard | RBAC Authorization | ~$0.05 / ₹4 |
| **Storage Account** | `stenjoyeverydayprod` | Standard LRS Hot | Pay-as-you-go Blob storage | ~$1.50 / ₹120 |
| **Log Analytics** | `log-enjoyeveryday-prod` | Pay-as-you-go | 30-day retention | ~$0.50 / ₹40 |
| **Container Apps** | `cae-enjoyeveryday-prod` | Consumption Plan | 0.25 vCPU, 0.5 GB RAM per app | ~$5.00 - $8.00 / ₹400 - ₹650 |
| **SSL Certificates**| Managed Certificates | Free SNI | Auto-renewed for custom domains | **$0.00 (Free)** |
| **Total** | | | | **~$22 – $25 USD (~₹1,800 – ₹2,100 INR)** |

---

## 4. Why This Architecture Wins for Solo Developers
1. **Zero OS Maintenance**: No Linux kernels to patch, no SSH keys to maintain, no UFW firewall setup.
2. **Automated Recovery**: If a container crashes, Container Apps automatically restarts a fresh container in seconds.
3. **Automated DB Backups**: Azure performs continuous automated backups with 7-day point-in-time recovery at no extra cost.
4. **Seamless Upgrades**: GitHub Actions updates the container image tag with one command (`az containerapp update`). Rollbacks can be performed in 1 click via Azure Portal revision history.
5. **One-Command Provisioning**: Use [scripts/azure-provision.ps1](file:///c:/MyDrive/ProjectDrive/EnjoyEveryDay/scripts/azure-provision.ps1) on a new Azure account to create the Resource Group, PostgreSQL (`B1ms` + PgBouncer), Storage Account (`enjoyeveryday-media`), Azure Communication Services (with Azure-managed email domain), Key Vault, and all 5 Container Apps wired to `appsettings.json` keys (`AzureBlob__*`, `AzureCommunicationServices__*`, `AiAgent__*`).
