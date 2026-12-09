# EnjoyEveryday — Azure Production Recreation Runbook (From Scratch)

This runbook captures the exact end-to-end steps, portal settings, environment variables, database commands, and gotchas verified during production setup so you can recreate the entire **EnjoyEveryday** stack from scratch at any time.

---

## 1. Resource Group (`rg-enjoyeveryday-prod`)
* **Resource group**: `rg-enjoyeveryday-prod`
* **Region**: **`South India`** *(Chennai)*
  * *Why `South India`*: `Central India` hit a regional `ResourceDeploymentFailure` (`Conflict`) on `Burstable B1ms` PostgreSQL. Keep all resources in `South India` for zero cross-region latency.
  * *Note*: A Resource Group's location cannot be edited after creation—if you ever need to move it while empty, delete and recreate it.
  * *INR Billing*: Azure invoice currency is locked to the country of your Azure Billing Account / Subscription (under **Cost Management + Billing**), regardless of portal estimator display currency.

---

## 2. Azure Database for PostgreSQL Flexible Server (`psql-enjoyeveryday-prod`)
1. **Basics**:
   * **Server name**: `psql-enjoyeveryday-prod`
   * **Region**: `South India`
   * **PostgreSQL version**: `18`
   * **Compute + storage**: **`Burstable` → `Standard_B1ms`** (1 vCore, 2 GiB RAM), **`32 GiB`** Premium SSD (`P4`), **☑ Storage autogrow = Enabled**, Backup retention `7 days`, Geo-redundancy **Disabled**.
   * **Authentication**: **`PostgreSQL authentication only`**, Admin username: `pgadmin`.
2. **Networking**:
   * **Connectivity method**: `Public access (allowed IP addresses) and private endpoints`
   * **☑ Allow public access from any Azure service within Azure to this server**
   * Click **+ Add current client IP address** (for running migrations from your PC).
3. **Security**: `Service-managed key`.
4. **Post-Create**:
   * *Note*: Built-in PgBouncer is not available on the `Burstable` tier—skip `pgbouncer.enabled` and connect on standard **Port `5432`** (the app's `NpgsqlConnectionFactory` handles pooling).
   * **Settings → Databases → `+ Add`** → create database **`enjoyeveryday`**.

---

## 3. Azure Key Vault (`kv-enjoyeveryday-prod`) & Storage (`stenjoyeverydayprod`)
### Key Vault
* **Name**: `kv-enjoyeveryday-prod` · **Region**: `South India` · **Pricing**: `Standard`
* **Access configuration**: **`Azure role-based access control (recommended)`**
* **Networking**: `All networks`
* **IAM**: Assign **`Key Vault Secrets Officer`** to your own Azure user.
* **Secrets** (**Objects → Secrets → `+ Generate/Import`**):
  * `DbConnectionString`:
    ```text
    Host=psql-enjoyeveryday-prod.postgres.database.azure.com;Port=5432;Database=enjoyeveryday;Username=pgadmin;Password=<DB_PASSWORD>;SSL Mode=Require;Maximum Pool Size=15;
    ```
  * `StorageConnectionString`: Connection string from `stenjoyeverydayprod` → **Access keys**.
  * `AcsConnectionString`: Primary connection string from `acs-enjoyeveryday-prod` → **Settings → Keys**.
  * *Gotcha*: Always use `@Microsoft.KeyVault(VaultName=kv-enjoyeveryday-prod;SecretName=...)` **without** a hardcoded version hash so updates pick up the latest version. After rotating a secret in Key Vault, click **Pull reference values** (or **Restart** the App Service) to clear the cached secret.

### Storage Account
* **Name**: `stenjoyeverydayprod` · **Region**: `South India`
* **Performance**: `Standard` · **Redundancy**: **`Locally-redundant storage (LRS)`** · **Access tier**: `Hot`
* **Networking**: `Enable from all networks`
* **Container**: **Data storage → Containers → `+ Container`** → **`enjoyeveryday-media`** (`Private`).

---

## 4. App Service Plan & 5 Container Web Apps (`asp-enjoyeveryday-prod`)
Create **one** shared Linux App Service Plan (**`asp-enjoyeveryday-prod`**, **`Basic B1`**, `South India`, `Zone redundancy: Disabled`) and deploy all 5 containers onto it:

| Web App Name | GHCR Image (`https://ghcr.io`) | Port |
| :--- | :--- | :--- |
| `enjoyeveryday-daycare` | `baskarkannappan/enjoyeveryday-ui:release` | `8080` |
| `enjoyeveryday-parent` | `baskarkannappan/enjoyeveryday-parent-ui:release` | `8080` |
| `enjoyeveryday-admin` | `baskarkannappan/enjoyeveryday-admin-ui:release` | `8080` |
| `enjoyeveryday-api` | `baskarkannappan/enjoyeveryday-api:release` | `8080` |
| `enjoyeveryday-ai` | `baskarkannappan/enjoyeveryday-ai-service:release` | `8000` |

*(For each app: **Publish = Container**, **OS = Linux**, **Container → Image Source = Other container registries**, container name = `main`.)*

### Platform Configuration (All 5 Apps)
1. **Settings → Configuration → General settings**:
   * **Always on**: **☑ On**
   * **Session affinity (ARR affinity)**: **☑ On** *(required for Blazor Server SignalR)*
   * **HTTPS only**: **☑ On**
   * **Minimum Inbound TLS Version**: **`1.2`**
   * Click **Apply**.
2. **Settings → Identity → System assigned**:
   * **Status**: **`On`** → **Save**.
3. **Key Vault IAM**:
   * In `kv-enjoyeveryday-prod` → **Access control (IAM)**, assign **`Key Vault Secrets User`** to the Managed Identity of `daycare`, `parent`, `admin`, and `api`.

---

## 5. Environment Variables
*(Use the exact **Default domain** from each app's **Overview** page, e.g. `https://enjoyeveryday-daycare-xxxx.southindia-01.azurewebsites.net`.)*

### On `enjoyeveryday-ai`
* `AI_PROVIDER` = `GoogleGemini`
* `AI_MODEL` = `gemini-3.1-flash-lite`
* `GEMINI_API_KEY` = `<your Gemini API key>`
* `REQUIRE_SERVICE_AUTH` = `true`
* `AI_SERVICE_SECRET` = `<strong-random-secret>`
* `WEBSITES_ENABLE_APP_SERVICE_STORAGE` = `true`

### On `enjoyeveryday-daycare`, `enjoyeveryday-parent`, `enjoyeveryday-admin`, and `enjoyeveryday-api`
* `ASPNETCORE_ENVIRONMENT` = `Production`
* `ASPNETCORE_FORWARDEDHEADERS_ENABLED` = `true` *(critical — makes ASP.NET Core trust Azure's `X-Forwarded-Proto: https` so `/login` redirects stay `https://`)*
* `ConnectionStrings__DefaultConnection` = `@Microsoft.KeyVault(VaultName=kv-enjoyeveryday-prod;SecretName=DbConnectionString)`
* `AzureBlob__ConnectionString` = `@Microsoft.KeyVault(VaultName=kv-enjoyeveryday-prod;SecretName=StorageConnectionString)`
* `AzureBlob__ContainerName` = `enjoyeveryday-media`
* `DATA_PROTECTION_KEYS_PATH` = `/home/dataprotection-keys`
* `WEBSITES_ENABLE_APP_SERVICE_STORAGE` = `true`
* `AiAgent__BaseUrl` = `https://<exact-ai-default-domain>`
* `AI_SERVICE_BASE_URL` = `https://<exact-ai-default-domain>`
* `AiAgent__ServiceSecret` = `<same AI_SERVICE_SECRET>`
* `Services__ApiUrl` = `https://<exact-api-default-domain>`
* `Services__DaycareUrl` = `https://<exact-daycare-default-domain>`
* `Services__ParentUrl` = `https://<exact-parent-default-domain>`
* *(Optional OAuth)* `GOOGLE_CLIENT_ID`, `GOOGLE_CLIENT_SECRET`
  * **Client ID (`enjoyeveryday-prod`)**: `317539969147-qcq53j3v1i0fvjsae7t4c5jsicua3cke.apps.googleusercontent.com`
  * **Client Secret**: Store in **Azure Key Vault (`kv-enjoyeveryday-prod` → `GoogleClientSecret`)** and reference via `@Microsoft.KeyVault(VaultName=kv-enjoyeveryday-prod;SecretName=GoogleClientSecret)` (local backup in git-ignored `.env.prod.local`; never commit secrets to git).
  * **Google Auth Platform → Clients (`enjoyeveryday-prod`)**:
    * **Authorized JavaScript origins**: `https://<daycare-domain>`, `https://<admin-domain>`, `https://<parent-domain>`
    * **Authorized redirect URIs**: `https://<daycare-domain>/signin-google`, `https://<admin-domain>/signin-google`, `https://<parent-domain>/signin-google`
    * **Audience**: Add `baskar.kannappan@gmail.com` under **Test users** (while in Testing mode) or publish the app.

Click **Apply** on each app, then **Refresh** to confirm the green **Key vault** checkmarks, then **Overview → Restart**.

---

## 6. Database Schema Migration, Verification & Platform Admin Seed
*(Always clear `$env:PGPASSWORD = $null` and set `$env:PGSSLMODE = "require"` when connecting to Azure from local PowerShell so `psql` doesn't send your local `postgres` password.)*

### Load Base Schema + Latest Migrations
```powershell
$env:PGPASSWORD = $null
$env:PGSSLMODE = "require"
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" `
  -h psql-enjoyeveryday-prod.postgres.database.azure.com `
  -p 5432 -U pgadmin -d enjoyeveryday `
  -f database\production\01_schema.sql

# Apply any migrations added after the 01_schema.sql snapshot:
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" `
  -h psql-enjoyeveryday-prod.postgres.database.azure.com `
  -p 5432 -U pgadmin -d enjoyeveryday `
  -f database\migrations\142_media_assets_scope_columns.sql
```

### Verify Local vs Production Schema Parity
```powershell
$sql = @"
SELECT 'TABLE:' || table_name FROM information_schema.tables WHERE table_schema = 'public'
UNION ALL
SELECT 'COL:' || table_name || '.' || column_name || ':' || data_type FROM information_schema.columns WHERE table_schema = 'public'
UNION ALL
SELECT 'FN:' || routine_name FROM information_schema.routines WHERE routine_schema = 'public'
ORDER BY 1;
"@

$env:PGSSLMODE = "disable"; $env:PGPASSWORD = "postgres"
$local = & "C:\Program Files\PostgreSQL\18\bin\psql.exe" -h localhost -p 5433 -U postgres -d enjoyeveryday -t -A -c $sql

$env:PGSSLMODE = "require"; $env:PGPASSWORD = $null
$prod = & "C:\Program Files\PostgreSQL\18\bin\psql.exe" -h psql-enjoyeveryday-prod.postgres.database.azure.com -p 5432 -U pgadmin -d enjoyeveryday -t -A -c $sql

Compare-Object -ReferenceObject $local -DifferenceObject $prod | Format-Table InputObject, SideIndicator -AutoSize
```

### Seed Initial Platform Admin (`baskar.kannappan@gmail.com`)
```powershell
$seedSql = @"
INSERT INTO tenants (id, name, slug, is_active)
VALUES ('10000000-0000-0000-0000-000000000001', 'EnjoyEveryday Platform', 'enjoyeveryday-platform', true)
ON CONFLICT (id) DO NOTHING;

INSERT INTO roles (id, name, scope_type)
VALUES ('a0000000-0000-0000-0000-000000000001', 'PlatformAdmin', 'Platform')
ON CONFLICT (id) DO NOTHING;

INSERT INTO users (id, tenant_id, email, normalized_email, email_confirmed, first_name, last_name, display_name, is_active)
VALUES (
  'c64498bd-452c-4ea6-bb66-dd41f86f458f',
  '10000000-0000-0000-0000-000000000001',
  'baskar.kannappan@gmail.com',
  'BASKAR.KANNAPPAN@GMAIL.COM',
  true, 'Baskar', 'Kannappan', 'Baskar Kannappan', true
)
ON CONFLICT (id) DO NOTHING;

INSERT INTO user_roles (user_id, role_id)
VALUES ('c64498bd-452c-4ea6-bb66-dd41f86f458f', 'a0000000-0000-0000-0000-000000000001')
ON CONFLICT DO NOTHING;
"@

$env:PGSSLMODE = "require"; $env:PGPASSWORD = $null
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -h psql-enjoyeveryday-prod.postgres.database.azure.com -p 5432 -U pgadmin -d enjoyeveryday -c $seedSql
```

---

## 7. CI/CD, GitHub Packages (`ghcr.io`) & Local Docker Desktop
* Merging a PR into `release` builds and pushes `:release` and `:sha-<short>` tags to `ghcr.io/baskarkannappan/...` for changed services.
* GitHub's `?tab=packages` list page shows `"Published X ago"` based on package **creation** date—click into the package to view the latest `:release` tag.
* **Local Docker Desktop**:
  * Pull `release` images from GHCR: `.\scripts\install-local-docker.ps1 -Tag release`
  * Build directly from local source: `.\scripts\install-local-docker.ps1 -LocalBuild`

---

## 8. Email Configuration (Shared `rg-shared-services` + ACS)
EnjoyEveryday sends emails via `AzureCommunicationEmailService` (`Azure.Communication.Email.EmailClient`). Email resources live in a **shared** resource group **`rg-shared-services`** so they survive cleanup of `rg-enjoyeveryday-prod` and can be reused across projects:

1. **Email Communication Services (`ecs-shared-mail-bk`)**:
   * Created in **`rg-shared-services`** (**Data location**: `India`).
   * **Provision domains → + Add domain** → **Azure domain (`1-click add`)** (or **Custom domain** with TXT/SPF/DKIM DNS records).
   * Verified `MailFrom` address: `DoNotReply@e1b97470-f8da-45e6-b02f-89405195a33a.azurecomm.net`.
2. **Communication Services (`acs-shared-mail-bk`)**:
   * Created in **`rg-shared-services`** (**Data location**: `India`).
   * **Email → Domains → Connect domain** → linked `ecs-shared-mail-bk` and `e1b97470-f8da-45e6-b02f-89405195a33a.azurecomm.net`.
   * **Settings → Keys** → copied **Primary connection string**.
3. **Key Vault & App Settings**:
   * Connection string stored in `kv-enjoyeveryday-prod` as secret **`AcsConnectionString`**.
   * Add to `enjoyeveryday-daycare`, `enjoyeveryday-admin`, `enjoyeveryday-parent`, and `enjoyeveryday-api`:
     * `AzureCommunicationServices__ConnectionString` = `@Microsoft.KeyVault(VaultName=kv-enjoyeveryday-prod;SecretName=AcsConnectionString)`
     * `AzureCommunicationServices__SenderAddress` = `DoNotReply@e1b97470-f8da-45e6-b02f-89405195a33a.azurecomm.net`
   * Click **Apply** → **Confirm**. *(Do not rely on the default `appsettings.json` `SenderAddress`; it must match your own verified ACS domain.)*
   * *Note*: Ready-to-paste **Advanced edit** JSON blocks for all 5 App Services are saved locally in git-ignored `.env.prod.azure-settings.md`.

---

## 9. Cost Control — How to Pause or Stop Services

### Option A: Quick Pause (For a few days — keeps everything intact)
1. **Stop PostgreSQL (`psql-enjoyeveryday-prod`)**:
   * **Overview → Stop** (compute billing stops immediately; only 32 GiB storage ~$3–4/mo remains).
   * *Note*: Azure automatically restarts a stopped PostgreSQL Flexible Server after **7 days**.
2. **Stop the 5 App Services** (`enjoyeveryday-daycare`, `enjoyeveryday-admin`, `enjoyeveryday-parent`, `enjoyeveryday-api`, `enjoyeveryday-ai`):
   * **Overview → Stop** on each.
   * *Note*: Stopping Web Apps stops traffic/containers, **but** `asp-enjoyeveryday-prod` (`Basic B1`) still bills (~$13/mo) as long as the App Service Plan exists (and `Free F1` does not support Linux containers).
3. **Storage / Key Vault / ACS**: Pay-per-use; negligible cost when idle.

### Option B: Total `$0` Stop (For weeks)
* Delete **`rg-enjoyeveryday-prod`** (**Resource group → Delete resource group**). *(Export/back up PostgreSQL first if you have test data to keep.)*
* Docker images remain in `ghcr.io`, and you can recreate everything anytime from this runbook.
