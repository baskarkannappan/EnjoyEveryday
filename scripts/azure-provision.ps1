<#
.SYNOPSIS
    Provisions all EnjoyEveryday Azure resources in the correct dependency order
    for a brand-new Azure subscription:
      1. Resource Group
      2. PostgreSQL Flexible Server (Burstable B1ms + PgBouncer port 6432)
      3. Storage Account + 'enjoyeveryday-media' Blob Container
      4. Azure Communication Services (ACS) + Email Service + Azure-managed Domain
      5. Azure Key Vault (RBAC) + Secrets
      6. Log Analytics + Azure Container Apps Environment + 5 Container Apps (GHCR :release)

.EXAMPLE
    az login
    .\scripts\azure-provision.ps1 -DbPassword "<STRONG_PASSWORD>" -GeminiApiKey "<KEY>" -GhcrToken "<GITHUB_PAT>"
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$DbPassword,

    [string]$Location = "centralindia",
    [string]$ResourceGroup = "rg-enjoyeveryday-prod",
    [string]$PostgresServer = "psql-enjoyeveryday-prod",
    [string]$StorageAccount = "stenjoyeverydayprod",
    [string]$KeyVaultName = "kv-enjoyeveryday-prod",
    [string]$AcsName = "acs-enjoyeveryday-prod",
    [string]$EmailServiceName = "ecs-enjoyeveryday-prod",
    [string]$LogWorkspace = "log-enjoyeveryday-prod",
    [string]$ContainerEnv = "cae-enjoyeveryday-prod",
    [string]$GhcrOwner = "baskarkannappan",
    [string]$ImageTag = "release",
    [string]$GhcrToken = "",
    [string]$GeminiApiKey = "",
    [string]$AiServiceSecret = "",
    [switch]$SkipContainerApps
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($AiServiceSecret)) {
    $AiServiceSecret = [Guid]::NewGuid().ToString("N")
}

Write-Host "==> 1/6 Creating Resource Group ($ResourceGroup in $Location)..." -ForegroundColor Cyan
az group create --name $ResourceGroup --location $Location | Out-Null

Write-Host "==> 2/6 Provisioning PostgreSQL Flexible Server ($PostgresServer, B1ms + PgBouncer)..." -ForegroundColor Cyan
az postgres flexible-server create `
    --resource-group $ResourceGroup `
    --name $PostgresServer `
    --location $Location `
    --admin-user pgadmin `
    --admin-password $DbPassword `
    --sku-name Standard_B1ms `
    --tier Burstable `
    --storage-size 32 `
    --version 16 `
    --public-access 0.0.0.0 | Out-Null

az postgres flexible-server parameter set `
    --resource-group $ResourceGroup `
    --server-name $PostgresServer `
    --name pgbouncer.enabled `
    --value true | Out-Null

az postgres flexible-server db create `
    --resource-group $ResourceGroup `
    --server-name $PostgresServer `
    --database-name enjoyeveryday | Out-Null

Write-Host "==> 3/6 Creating Storage Account ($StorageAccount) & 'enjoyeveryday-media' container..." -ForegroundColor Cyan
az storage account create `
    --name $StorageAccount `
    --resource-group $ResourceGroup `
    --location $Location `
    --sku Standard_LRS `
    --kind StorageV2 | Out-Null

$StorageConn = az storage account show-connection-string `
    --name $StorageAccount `
    --resource-group $ResourceGroup `
    --query connectionString -o tsv

az storage container create `
    --name enjoyeveryday-media `
    --connection-string $StorageConn | Out-Null

Write-Host "==> 4/6 Creating Azure Communication Services ($AcsName) & Email Domain..." -ForegroundColor Cyan
az extension add --name communication --yes 2>$null | Out-Null
az communication create `
    --name $AcsName `
    --resource-group $ResourceGroup `
    --location global `
    --data-location India | Out-Null

az communication email create `
    --name $EmailServiceName `
    --resource-group $ResourceGroup `
    --location global `
    --data-location India | Out-Null

az communication email domain create `
    --domain-name AzureManagedDomain `
    --email-service-name $EmailServiceName `
    --resource-group $ResourceGroup `
    --location global `
    --domain-management AzureManaged | Out-Null

$DomainId = az communication email domain show `
    --domain-name AzureManagedDomain `
    --email-service-name $EmailServiceName `
    --resource-group $ResourceGroup `
    --query id -o tsv

$SenderDomain = az communication email domain show `
    --domain-name AzureManagedDomain `
    --email-service-name $EmailServiceName `
    --resource-group $ResourceGroup `
    --query mailFromSenderDomain -o tsv

az communication update `
    --name $AcsName `
    --resource-group $ResourceGroup `
    --linked-domains $DomainId | Out-Null

$AcsConn = az communication list-key `
    --name $AcsName `
    --resource-group $ResourceGroup `
    --query primaryConnectionString -o tsv

$AcsSender = "DoNotReply@$SenderDomain"

Write-Host "==> 5/6 Creating Key Vault ($KeyVaultName) & storing secrets..." -ForegroundColor Cyan
az keyvault create `
    --name $KeyVaultName `
    --resource-group $ResourceGroup `
    --location $Location `
    --sku standard `
    --enable-rbac-authorization true | Out-Null

$DbConn = "Host=$PostgresServer.postgres.database.azure.com;Port=6432;Database=enjoyeveryday;Username=pgadmin;Password=$DbPassword;SSL Mode=Require;Trust Server Certificate=true;"

az keyvault secret set --vault-name $KeyVaultName --name "DbConnectionString" --value $DbConn | Out-Null
az keyvault secret set --vault-name $KeyVaultName --name "StorageConnectionString" --value $StorageConn | Out-Null
az keyvault secret set --vault-name $KeyVaultName --name "AcsConnectionString" --value $AcsConn | Out-Null
az keyvault secret set --vault-name $KeyVaultName --name "AiServiceSecret" --value $AiServiceSecret | Out-Null
if (-not [string]::IsNullOrWhiteSpace($GeminiApiKey)) {
    az keyvault secret set --vault-name $KeyVaultName --name "GeminiApiKey" --value $GeminiApiKey | Out-Null
}

if (-not $SkipContainerApps) {
    Write-Host "==> 6/6 Provisioning Log Analytics & Container Apps Environment ($ContainerEnv)..." -ForegroundColor Cyan
    az monitor log-analytics workspace create `
        --resource-group $ResourceGroup `
        --workspace-name $LogWorkspace `
        --location $Location | Out-Null

    $LogId = az monitor log-analytics workspace show `
        --resource-group $ResourceGroup `
        --workspace-name $LogWorkspace `
        --query customerId -o tsv
    $LogKey = az monitor log-analytics workspace get-shared-keys `
        --resource-group $ResourceGroup `
        --workspace-name $LogWorkspace `
        --query primarySharedKey -o tsv

    az containerapp env create `
        --name $ContainerEnv `
        --resource-group $ResourceGroup `
        --location $Location `
        --logs-workspace-id $LogId `
        --logs-workspace-key $LogKey | Out-Null

    $RegistryArgs = @()
    if (-not [string]::IsNullOrWhiteSpace($GhcrToken)) {
        $RegistryArgs = @("--registry-server", "ghcr.io", "--registry-username", $GhcrOwner, "--registry-password", $GhcrToken)
    }

    # Internal AI Service
    az containerapp create --name app-enjoyeveryday-ai --resource-group $ResourceGroup --environment $ContainerEnv `
        --image "ghcr.io/$GhcrOwner/enjoyeveryday-ai-service:$ImageTag" `
        --target-port 8000 --ingress internal --cpu 0.25 --memory 0.5Gi `
        @RegistryArgs `
        --env-vars "REQUIRE_SERVICE_AUTH=true" "AI_SERVICE_SECRET=$AiServiceSecret" "GEMINI_API_KEY=$GeminiApiKey" | Out-Null

    $AiHost = az containerapp show --name app-enjoyeveryday-ai --resource-group $ResourceGroup --query properties.configuration.ingress.fqdn -o tsv

    # Internal Core API
    az containerapp create --name app-enjoyeveryday-api --resource-group $ResourceGroup --environment $ContainerEnv `
        --image "ghcr.io/$GhcrOwner/enjoyeveryday-api:$ImageTag" `
        --target-port 8080 --ingress internal --cpu 0.25 --memory 0.5Gi `
        @RegistryArgs `
        --env-vars `
            "ASPNETCORE_ENVIRONMENT=Production" `
            "ConnectionStrings__DefaultConnection=$DbConn" `
            "AzureBlob__ConnectionString=$StorageConn" `
            "AzureBlob__ContainerName=enjoyeveryday-media" `
            "AzureCommunicationServices__ConnectionString=$AcsConn" `
            "AzureCommunicationServices__SenderAddress=$AcsSender" `
            "AiAgent__BaseUrl=https://$AiHost" `
            "AiAgent__ServiceSecret=$AiServiceSecret" | Out-Null

    $ApiHost = az containerapp show --name app-enjoyeveryday-api --resource-group $ResourceGroup --query properties.configuration.ingress.fqdn -o tsv

    # External Blazor Portals
    $Portals = @(
        @{ Name = "app-enjoyeveryday-daycare"; Image = "enjoyeveryday-ui" },
        @{ Name = "app-enjoyeveryday-parent";  Image = "enjoyeveryday-parent-ui" },
        @{ Name = "app-enjoyeveryday-admin";   Image = "enjoyeveryday-admin-ui" }
    )

    foreach ($p in $Portals) {
        az containerapp create --name $p.Name --resource-group $ResourceGroup --environment $ContainerEnv `
            --image "ghcr.io/$GhcrOwner/$($p.Image):$ImageTag" `
            --target-port 8080 --ingress external --cpu 0.25 --memory 0.5Gi `
            @RegistryArgs `
            --env-vars `
                "ASPNETCORE_ENVIRONMENT=Production" `
                "ConnectionStrings__DefaultConnection=$DbConn" `
                "AzureBlob__ConnectionString=$StorageConn" `
                "AzureBlob__ContainerName=enjoyeveryday-media" `
                "AzureCommunicationServices__ConnectionString=$AcsConn" `
                "AzureCommunicationServices__SenderAddress=$AcsSender" `
                "Services__ApiUrl=https://$ApiHost" `
                "AiAgent__BaseUrl=https://$AiHost" `
                "AiAgent__ServiceSecret=$AiServiceSecret" | Out-Null
    }
}

Write-Host ""
Write-Host "============================================================" -ForegroundColor Green
Write-Host " Azure provisioning complete!" -ForegroundColor Green
Write-Host "  ACS Sender Address: $AcsSender"
Write-Host "  Next: Run DB schema script src\EnjoyEveryday.DBFullScript\MasterScript.sql"
Write-Host "============================================================" -ForegroundColor Green
