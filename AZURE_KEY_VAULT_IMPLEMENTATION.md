# Azure Key Vault Implementation Guide

## Overview
This document describes the implementation of Azure Key Vault integration for securely storing and retrieving sensitive configuration data (connection strings, API keys, etc.) in the .NET 8 Web API project.

## Prerequisites
- Azure Subscription
- Azure Key Vault resource (or permission to create one)
- Azure CLI installed (for local development)
- Application deployed to Azure App Service (for production with Managed Identity)

## Implementation Summary

### 1. NuGet Packages Added
The following packages were added to the project:

**File:** `AzureAppServicePOC.csproj`
```xml
<PackageReference Include="Azure.Extensions.AspNetCore.Configuration.Secrets" Version="1.3.2" />
<PackageReference Include="Azure.Identity" Version="1.12.1" />
```

**Purpose:**
- `Azure.Extensions.AspNetCore.Configuration.Secrets`: Provides ASP.NET Core configuration provider for Azure Key Vault
- `Azure.Identity`: Provides authentication to Azure services using DefaultAzureCredential

### 2. Program.cs Configuration
Azure Key Vault is integrated into the configuration pipeline:

**File:** `Program.cs`
```csharp
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;

var builder = WebApplication.CreateBuilder(args);

// Configure Azure Key Vault if URL is provided
var keyVaultUrl = builder.Configuration["AzureKeyVault:VaultUrl"];
if (!string.IsNullOrEmpty(keyVaultUrl))
{
    builder.Configuration.AddAzureKeyVault(
        new Uri(keyVaultUrl),
        new DefaultAzureCredential(),
        new KeyVaultSecretManager());
}
```

**Key Features:**
- Conditional loading: Only loads Key Vault if URL is configured
- DefaultAzureCredential: Automatically uses the best available authentication method
- Seamless integration: Secrets are available through `IConfiguration` just like appsettings.json

### 3. Configuration Files Updated

#### appsettings.json
Sensitive data has been removed. Connection strings are now empty and will be loaded from Key Vault:

```json
{
  "AzureKeyVault": {
    "VaultUrl": ""
  },
  "ConnectionStrings": {
    "DefaultConnection": "",
    "AzureBlobStorage": ""
  }
}
```

#### appsettings.Development.json
Contains Key Vault URL for local development:

```json
{
  "AzureKeyVault": {
    "VaultUrl": "https://your-keyvault-name.vault.azure.net/"
  }
}
```

## Azure Key Vault Setup

### Step 1: Create Azure Key Vault

1. **Azure Portal:**
   - Navigate to Azure Portal → Create a resource
   - Search for "Key Vault"
   - Click "Create"
   - Fill in:
     - **Subscription**: Your subscription
     - **Resource Group**: Your resource group
     - **Key Vault name**: Unique name (e.g., `myapp-keyvault-dev`)
     - **Region**: Your preferred region
     - **Pricing tier**: Standard (recommended)
   - Click "Review + create" → "Create"

2. **Azure CLI:**
   ```bash
   az keyvault create \
     --name <your-keyvault-name> \
     --resource-group <your-resource-group> \
     --location <your-location>
   ```

### Step 2: Store Secrets in Key Vault

Secrets must be named using double dashes (`--`) to map to hierarchical configuration keys.

#### Secret Naming Convention
- Key Vault Secret Name → Configuration Key
- `ConnectionStrings--DefaultConnection` → `ConnectionStrings:DefaultConnection`
- `ConnectionStrings--AzureBlobStorage` → `ConnectionStrings:AzureBlobStorage`

#### Add Secrets via Azure Portal

1. Navigate to your Key Vault → Secrets
2. Click "Generate/Import"
3. For each secret:
   - **Name**: `ConnectionStrings--DefaultConnection`
   - **Value**: Your SQL Server connection string
   - Click "Create"
4. Repeat for `ConnectionStrings--AzureBlobStorage`

#### Add Secrets via Azure CLI

```bash
# SQL Server Connection String
az keyvault secret set \
  --vault-name <your-keyvault-name> \
  --name "ConnectionStrings--DefaultConnection" \
  --value "Server=tcp:sql-vasanth-free-poc.database.windows.net,1433;Initial Catalog=free-sql-db-3416326;User ID=sqladmin;Password=YourPassword;Encrypt=True;TrustServerCertificate=False;"

# Azure Blob Storage Connection String
az keyvault secret set \
  --vault-name <your-keyvault-name> \
  --name "ConnectionStrings--AzureBlobStorage" \
  --value "DefaultEndpointsProtocol=https;AccountName=vasanthblobuploads;AccountKey=YourAccountKey;EndpointSuffix=core.windows.net"
```

### Step 3: Configure Access

#### For Local Development (Azure CLI)

1. **Login to Azure CLI:**
   ```bash
   az login
   ```

2. **Grant Access to Your User Account:**
   ```bash
   az keyvault set-policy \
     --name <your-keyvault-name> \
     --upn <your-email@domain.com> \
     --secret-permissions get list
   ```

   Or using object ID:
   ```bash
   az keyvault set-policy \
     --name <your-keyvault-name> \
     --object-id <your-object-id> \
     --secret-permissions get list
   ```

#### For Production (Azure App Service with Managed Identity)

1. **Enable Managed Identity on App Service:**
   - Navigate to your App Service → Identity
   - Under "System assigned", set Status to "On"
   - Click "Save"
   - Note the Object (principal) ID

2. **Grant Key Vault Access (RBAC - Recommended):**
   ```bash
   az role assignment create \
     --role "Key Vault Secrets User" \
     --assignee <principal-id> \
     --scope /subscriptions/<subscription-id>/resourceGroups/<resource-group>/providers/Microsoft.KeyVault/vaults/<keyvault-name>
   ```

3. **Grant Key Vault Access (Access Policy - Legacy):**
   - Navigate to Key Vault → Access policies
   - Click "Add Access Policy"
   - Select "Secret permissions": Get, List
   - Click "Select principal" → Search for your App Service name
   - Click "Add" → "Save"

4. **Configure App Service Application Settings:**
   - Navigate to App Service → Configuration
   - Add Application Setting:
     - **Name**: `AzureKeyVault__VaultUrl`
     - **Value**: `https://your-keyvault-name.vault.azure.net/`
   - Click "Save"

### Step 4: Update Configuration Files

#### For Local Development
Update `appsettings.Development.json`:
```json
{
  "AzureKeyVault": {
    "VaultUrl": "https://your-keyvault-name.vault.azure.net/"
  }
}
```

#### For Production
Set the Key Vault URL as an environment variable or App Setting:
- **Environment Variable**: `AzureKeyVault__VaultUrl`
- **App Service Setting**: `AzureKeyVault:VaultUrl`

## Authentication Methods (DefaultAzureCredential)

The `DefaultAzureCredential` tries authentication methods in this order:

1. **Environment Variables** - `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_CLIENT_SECRET`
2. **Managed Identity** - When running on Azure (App Service, VM, etc.)
3. **Visual Studio** - Uses Visual Studio credentials
4. **Azure CLI** - Uses `az login` credentials
5. **Azure PowerShell** - Uses `Connect-AzAccount` credentials
6. **Interactive Browser** - Opens browser for authentication

## Testing

### Local Development Testing

1. **Ensure Azure CLI is logged in:**
   ```bash
   az login
   az account show
   ```

2. **Verify Key Vault access:**
   ```bash
   az keyvault secret show \
     --vault-name <your-keyvault-name> \
     --name "ConnectionStrings--DefaultConnection"
   ```

3. **Update appsettings.Development.json** with your Key Vault URL

4. **Run the application:**
   ```bash
   dotnet run
   ```

5. **Verify secrets are loaded:**
   - Check application logs for any Key Vault errors
   - Test endpoints that use connection strings
   - Secrets should be accessible via `IConfiguration`

### Production Testing

1. **Deploy application to Azure App Service**
2. **Configure Managed Identity** (if not already done)
3. **Set Key Vault URL** in App Service Configuration
4. **Verify access** - Application should start without errors
5. **Test endpoints** - Verify connection strings work correctly

## Troubleshooting

### Common Issues

#### 1. "Access Denied" Error
**Error:** `Azure.RequestFailedException: Access denied`

**Solutions:**
- Verify you're logged in: `az account show`
- Check Key Vault access policies: `az keyvault show --name <name> --query properties.accessPolicies`
- For App Service, verify Managed Identity is enabled and has access

#### 2. "Key Vault Not Found" Error
**Error:** `Azure.RequestFailedException: The specified vault not found`

**Solutions:**
- Verify Key Vault name is correct
- Check Key Vault URL format: `https://<name>.vault.azure.net/`
- Ensure Key Vault exists in the same subscription

#### 3. "Secret Not Found" Error
**Error:** `Azure.RequestFailedException: A secret with (name) '<name>' was not found`

**Solutions:**
- Verify secret names use double dashes: `ConnectionStrings--DefaultConnection`
- Check secret exists: `az keyvault secret list --vault-name <name>`
- Ensure secret is not disabled or deleted

#### 4. Configuration Not Loading
**Issue:** Secrets not available in `IConfiguration`

**Solutions:**
- Verify `AzureKeyVault:VaultUrl` is set correctly
- Check application logs for Key Vault initialization
- Ensure Key Vault provider is added before other configuration sources

### Debugging Tips

1. **Enable Detailed Logging:**
   ```json
   {
     "Logging": {
       "LogLevel": {
         "Default": "Information",
         "Azure": "Debug",
         "Azure.Identity": "Debug"
       }
     }
   }
   ```

2. **Test Key Vault Access:**
   ```bash
   az keyvault secret show \
     --vault-name <name> \
     --name "ConnectionStrings--DefaultConnection"
   ```

3. **Verify Configuration Loading:**
   Add temporary logging in `Program.cs`:
   ```csharp
   var keyVaultUrl = builder.Configuration["AzureKeyVault:VaultUrl"];
   Console.WriteLine($"Key Vault URL: {keyVaultUrl}");
   ```

## Security Best Practices

1. **Use RBAC Instead of Access Policies**
   - RBAC provides better access control and auditing
   - Use "Key Vault Secrets User" role for read access

2. **Separate Key Vaults by Environment**
   - Development, Staging, Production should have separate Key Vaults
   - Prevents accidental access to production secrets

3. **Enable Key Vault Logging**
   - Navigate to Key Vault → Diagnostic settings
   - Enable logging to Log Analytics or Storage Account
   - Monitor access patterns and detect anomalies

4. **Implement Secret Rotation**
   - Regularly rotate secrets (passwords, keys)
   - Use Key Vault's versioning feature
   - Plan for zero-downtime rotation

5. **Use Managed Identity in Production**
   - Never use service principals with client secrets in code
   - Managed Identity eliminates credential management

6. **Limit Access Scope**
   - Grant minimum required permissions
   - Use Key Vault-specific roles when possible

## Architecture Benefits

1. **Centralized Secret Management**
   - All secrets in one secure location
   - Easy to audit and monitor

2. **Automatic Credential Management**
   - No credentials in code or configuration files
   - Managed Identity handles authentication

3. **Versioning and Rotation**
   - Key Vault maintains secret versions
   - Easy to rollback if needed

4. **Compliance and Auditing**
   - All access is logged
   - Meets security compliance requirements

5. **Environment Separation**
   - Different Key Vaults per environment
   - Clear separation of concerns

## Migration Checklist

- [ ] Create Azure Key Vault
- [ ] Store all sensitive secrets in Key Vault
- [ ] Configure access for local development (Azure CLI)
- [ ] Update `appsettings.Development.json` with Key Vault URL
- [ ] Remove sensitive data from `appsettings.json`
- [ ] Test locally with `az login`
- [ ] Deploy to Azure App Service
- [ ] Enable Managed Identity on App Service
- [ ] Grant Key Vault access to Managed Identity
- [ ] Configure Key Vault URL in App Service settings
- [ ] Test production deployment
- [ ] Verify all secrets are loading correctly
- [ ] Enable Key Vault diagnostic logging

## References

- [Azure Key Vault Documentation](https://learn.microsoft.com/en-us/azure/key-vault/)
- [ASP.NET Core Key Vault Configuration Provider](https://learn.microsoft.com/en-us/aspnet/core/security/key-vault-configuration)
- [DefaultAzureCredential Documentation](https://learn.microsoft.com/en-us/dotnet/api/azure.identity.defaultazurecredential)
- [Azure Key Vault RBAC](https://learn.microsoft.com/en-us/azure/key-vault/general/rbac-guide)

