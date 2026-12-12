# Azure MCP Setup & Production Performance Notes

> **Status**: Demo phase (no active customers). Scaling actions deferred until pre-launch.
> **Last Updated**: 2026-12-08

---

## 1. Azure MCP Server Setup (Antigravity IDE on Windows)

- **Active Config File**: `C:\Users\<user>\.gemini\config\mcp_config.json`
  *(Accessible in Antigravity IDE via Agent panel `...` → **MCP Servers** → **Manage MCP Servers** → **View raw config**).*
- **Authentication**:
  - Set `"AZURE_TOKEN_CREDENTIALS": "AzureCliCredential"` in `mcp_config.json` along with `AZURE_TENANT_ID` and `AZURE_SUBSCRIPTION_ID` so `@azure/mcp` reuses your local Azure CLI session instead of spawning a background browser prompt.
  - On Windows, if `az login` hangs on the native WAM account picker in an IDE terminal, use device-code login instead:
    ```powershell
    az login --use-device-code --tenant d8c23aa5-1750-4070-81db-83fe406e15fd
    az account set --subscription f558c93a-49d3-4d94-aede-8e950b2083a3
    ```
  - After saving `mcp_config.json`, click **Refresh** in **Manage MCP Servers**.

---

## 2. Live Azure Resource Inventory (`f558c93a-49d3-4d94-aede-8e950b2083a3`)

### `rg-enjoyeveryday-prod` (RG: `centralindia`, Resources: `southindia`)
| Resource | Type | Details / SKU |
| :--- | :--- | :--- |
| `asp-enjoyeveryday-prod` | `Microsoft.Web/serverFarms` | **Basic `B1`** (1 vCPU, 1.75 GB RAM, 1 instance) |
| `enjoyeveryday-daycare` | `Microsoft.Web/sites` | Linux Container Web App |
| `enjoyeveryday-parent` | `Microsoft.Web/sites` | Linux Container Web App |
| `enjoyeveryday-admin` | `Microsoft.Web/sites` | Linux Container Web App |
| `enjoyeveryday-ai` | `Microsoft.Web/sites` | Linux Container Web App |
| `enjoyeveryday-api` | `Microsoft.Web/sites` | Linux Container Web App |
| `psql-enjoyeveryday-prod` | `Microsoft.DBforPostgreSQL/flexibleServers` | PostgreSQL 18, **`Standard_B1ms`** (1 vCore, 2 GB RAM, 32 GB storage, 7-day backup, no geo-redundancy) |
| `kv-enjoyeveryday-prod` | `Microsoft.KeyVault/vaults` | Standard |
| `stenjoyeverydayprod` | `Microsoft.Storage/storageAccounts` | Standard LRS |

### `rg-shared-services` (`centralindia`)
- `ecs-shared-mail-bk` (`Microsoft.Communication/EmailServices`, `global`)
- `ecs-shared-mail-bk/AzureManagedDomain` (`Microsoft.Communication/EmailServices/Domains`, `global`)
- `acs-shared-mail-bk` (`Microsoft.Communication/CommunicationServices`, `global`)

### `azure-signup-rg` (`eastus`)
- `azure-free-service` (`Microsoft.BillingBenefits/freeServices`, `global`)

---

## 3. Slowness Root-Cause Analysis (2026-12-08)

### Primary Bottleneck: `asp-enjoyeveryday-prod` (`Basic B1` running 5 containers)
All 5 Linux container Web Apps share a single `B1` instance (1 vCPU, 1.75 GB RAM). Live Azure Monitor metrics over 24h showed:
- **CPU Saturation**: Max CPU hit **99–100%** multiple times (including **100%** in 3 of the last 4 hours, with hourly averages jumping to **52.7%** and **46.75%**).
- **Memory Pressure**: Baseline memory sits at **68–82% average** and spikes to **86–96% max**, leaving almost no headroom and triggering heavy GC, paging, and container recycles.
- **Basic Tier Limits**: No auto-scale or zone redundancy (Azure Advisor recommends upgrading to **Standard or Premium** with a minimum of **2 instances** and enabling **Health Check** on all 5 apps).

### Secondary Bottleneck: `psql-enjoyeveryday-prod` (`Standard_B1ms`)
- Recent metrics showed CPU peaking at **74.99%** and memory peaking at **93.93%**, while CPU burst credits remained healthy (**31–41**) and IOPS were low.

### Geographic Latency
- All compute and database resources are hosted in **`southindia`**, which adds ~200–300 ms network round-trip latency when accessed from North America.

---

## 4. Deferred Remediation Plan (Before Customer Onboarding)
1. **Scale up `asp-enjoyeveryday-prod`** from `B1` to **`B2` / `S2` / `P1v3`** (or split `enjoyeveryday-api` and `enjoyeveryday-ai` onto a separate App Service Plan).
2. **Enable `Always On`** and **Health Check** on all 5 Web Apps to prevent idle cold starts and route around unhealthy containers.
3. **Evaluate `psql-enjoyeveryday-prod`**: Upgrade from `Standard_B1ms` to **`Standard_B2s`** (2 vCores, 4 GB RAM) if concurrent DB load increases.
4. **Update Key Vault API usage** before `2027-02-27` per Azure Advisor notice (transition from API versions `2024-11-01, 2019-09-01, 2016-10-01` to `2026-02-01`).

---

## 5. Production App Service Inter-Service URLs (Fixed 2026-12-11)
Azure App Service regional default hostnames must be used (short `*.azurewebsites.net` names do not resolve):
- **`AI_SERVICE_BASE_URL` & `AiAgent__BaseUrl`** (on `enjoyeveryday-daycare` & `enjoyeveryday-api`): `https://enjoyeveryday-ai-f2eqhga5eghnahet.southindia-01.azurewebsites.net`
- **`Services__ApiUrl`** (on `enjoyeveryday-daycare`): `https://enjoyeveryday-api-fmazbbgngdh7e9e2.southindia-01.azurewebsites.net`
- **`TWA__AndroidPackageName` & `TWA__Sha256Fingerprints`** (on `enjoyeveryday-parent`): `com.enjoyeveryday.parent` (`6E:CD:F6:DE:C6:50:BA:ED:3D:B1:2D:E9:12:AC:47:5A:F8:2B:09:96:14:10:56:B8:47:16:70:FF:58:E1:C4:75`)
