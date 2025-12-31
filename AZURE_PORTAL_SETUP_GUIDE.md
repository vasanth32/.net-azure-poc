# Azure Portal Manual Setup Guide - Key Vault

This guide provides step-by-step instructions for setting up Azure Key Vault using the Azure Portal UI (no CLI commands required).

## Prerequisites
- Azure subscription
- Access to Azure Portal (https://portal.azure.com)
- Your application's connection strings ready to copy

---

## Step 1: Create Azure Key Vault

1. **Navigate to Azure Portal**
   - Go to https://portal.azure.com
   - Sign in with your Azure account

2. **Create New Resource**
   - Click **"Create a resource"** (top left, green + button)
   - In the search box, type: **"Key Vault"**
   - Select **"Key Vault"** from the results
   - Click **"Create"** button

3. **Configure Basic Settings**
   - **Subscription**: Select your subscription
   - **Resource Group**: 
     - Select existing resource group, OR
     - Click **"Create new"** and enter a name (e.g., `rg-azure-poc`)
   - **Key Vault name**: 
     - Enter a unique name (e.g., `myapp-keyvault-dev`)
     - Must be globally unique (3-24 characters, alphanumeric and hyphens only)
     - Note: You'll see a green checkmark if the name is available
   - **Region**: Select your preferred region (e.g., East US, West Europe)
   - **Pricing tier**: Select **"Standard"** (recommended)

4. **Review and Create**
   - Click **"Review + create"** button (bottom of page)
   - Review your settings
   - Click **"Create"** button
   - Wait for deployment to complete (usually 1-2 minutes)
   - Click **"Go to resource"** when deployment succeeds

---

## Step 2: Store Secrets in Key Vault

### 2.1 Store SQL Server Connection String

1. **Navigate to Secrets Section**
   - In your Key Vault, click **"Secrets"** in the left menu (under Settings)

2. **Create New Secret**
   - Click **"+ Generate/Import"** button (top of page)

3. **Configure Secret**
   - **Upload options**: Select **"Manual"**
   - **Name**: Enter exactly: `ConnectionStrings--DefaultConnection`
     - ⚠️ **Important**: Use double dashes (`--`) not single dash
   - **Value**: Paste your SQL Server connection string
     - Example: `Server=tcp:sql-vasanth-free-poc.database.windows.net,1433;Initial Catalog=free-sql-db-3416326;User ID=sqladmin;Password=YourPassword;Encrypt=True;TrustServerCertificate=False;`
   - **Content type**: Leave empty (optional)
   - **Set activation date**: Leave default (optional)
   - **Set expiration date**: Leave default (optional)
   - **Enabled**: Should be **"Yes"** (default)

4. **Create Secret**
   - Click **"Create"** button
   - Wait for secret to be created
   - You'll see the secret in the list

### 2.2 Store Azure Blob Storage Connection String

1. **Create Another Secret**
   - Still in the **"Secrets"** section
   - Click **"+ Generate/Import"** button again

2. **Configure Secret**
   - **Upload options**: Select **"Manual"**
   - **Name**: Enter exactly: `ConnectionStrings--AzureBlobStorage`
     - ⚠️ **Important**: Use double dashes (`--`)
   - **Value**: Paste your Azure Blob Storage connection string
     - Example: `DefaultEndpointsProtocol=https;AccountName=vasanthblobuploads;AccountKey=YourAccountKey;EndpointSuffix=core.windows.net`
   - **Content type**: Leave empty
   - **Enabled**: Should be **"Yes"**

3. **Create Secret**
   - Click **"Create"** button
   - You should now have 2 secrets in your Key Vault

---

## Step 3: Configure Access for Local Development

### Option A: Using Access Policies (Classic Method)

1. **Navigate to Access Policies**
   - In your Key Vault, click **"Access policies"** in the left menu (under Settings)

2. **Add Access Policy**
   - Click **"+ Create"** or **"+ Add Access Policy"** button

3. **Configure Permissions**
   - **Configure from template**: Select **"Secret Management"** (optional, for convenience)
   - **Secret permissions**: 
     - Check **"Get"** ✓
     - Check **"List"** ✓
     - (You can uncheck others if you want minimal permissions)

4. **Select Principal**
   - Click **"Select principal"** link
   - In the search box, type your email address or Azure AD username
   - Select your user account from the results
   - Click **"Select"** button

5. **Review and Add**
   - Click **"Add"** button
   - Click **"Save"** button (top of Access policies page)
   - Wait for the policy to be saved

### Option B: Using RBAC (Role-Based Access Control) - Recommended

1. **Navigate to Access Control (IAM)**
   - In your Key Vault, click **"Access Control (IAM)"** in the left menu

2. **Add Role Assignment**
   - Click **"+ Add"** button
   - Select **"Add role assignment"**

3. **Configure Role**
   - **Role** tab:
     - Search for: **"Key Vault Secrets User"**
     - Select **"Key Vault Secrets User"** role
     - Click **"Next"** button

4. **Assign Access**
   - **Members** tab:
     - **Assign access to**: Select **"User, group, or service principal"**
     - Click **"+ Select members"**
     - Search for your email/username
     - Select your account
     - Click **"Select"** button
     - Click **"Next"** button

5. **Review and Assign**
   - **Review + assign** tab:
     - Review your selections
     - Click **"Review + assign"** button
     - Wait for confirmation

---

## Step 4: Get Your Key Vault URL

1. **Copy Key Vault URL**
   - In your Key Vault overview page
   - Find **"Vault URI"** property
   - Click the **copy icon** 📋 next to the URL
   - The URL format is: `https://your-keyvault-name.vault.azure.net/`
   - Save this URL - you'll need it for configuration

---

## Step 5: Update Your Local Configuration

1. **Open Project File**
   - Open `appsettings.Development.json` in your project

2. **Add Key Vault URL**
   - Replace `https://your-keyvault-name.vault.azure.net/` with your actual Key Vault URL
   - Example:
   ```json
   {
     "AzureKeyVault": {
       "VaultUrl": "https://myapp-keyvault-dev.vault.azure.net/"
     },
     "Logging": {
       "LogLevel": {
         "Default": "Information",
         "Microsoft.AspNetCore": "Warning"
       }
     }
   }
   ```

3. **Save the file**

---

## Step 6: Test Local Development Setup

1. **Login to Azure CLI** (Required for local development)
   - Open PowerShell or Command Prompt
   - Run: `az login`
   - Browser will open - sign in with your Azure account
   - Verify login: `az account show`

2. **Verify Access**
   - Run: `az keyvault secret show --vault-name <your-keyvault-name> --name "ConnectionStrings--DefaultConnection"`
   - If you see the secret value, access is configured correctly

3. **Run Your Application**
   - In your project directory, run: `dotnet run`
   - Application should start and load secrets from Key Vault
   - Check logs for any errors

---

## Step 7: Configure for Production (Azure App Service)

### 7.1 Enable Managed Identity on App Service

1. **Navigate to Your App Service**
   - Go to Azure Portal
   - Find and open your App Service resource

2. **Enable System-Assigned Managed Identity**
   - In the left menu, click **"Identity"** (under Settings)
   - Go to **"System assigned"** tab
   - Set **"Status"** to **"On"**
   - Click **"Save"** button
   - Wait for it to be saved
   - **Important**: Copy the **Object (principal) ID** - you'll need it in the next step

### 7.2 Grant Key Vault Access to Managed Identity

#### Using RBAC (Recommended):

1. **Go Back to Key Vault**
   - Navigate to your Key Vault
   - Click **"Access Control (IAM)"** in the left menu

2. **Add Role Assignment**
   - Click **"+ Add"** → **"Add role assignment"**

3. **Configure Role**
   - **Role** tab:
     - Search for: **"Key Vault Secrets User"**
     - Select it and click **"Next"**

4. **Assign to Managed Identity**
   - **Members** tab:
     - **Assign access to**: Select **"Managed identity"**
     - Click **"+ Select members"**
     - **Managed identity**: Select **"System-assigned managed identity"**
     - **Subscription**: Select your subscription
     - **System-assigned managed identity**: Select your App Service name
     - Click **"Select"** → **"Next"**

5. **Review and Assign**
   - Click **"Review + assign"**
   - Wait for confirmation

#### Using Access Policies (Alternative):

1. **Navigate to Access Policies**
   - In your Key Vault, click **"Access policies"**

2. **Add Access Policy**
   - Click **"+ Create"** or **"+ Add Access Policy"**

3. **Configure Permissions**
   - **Secret permissions**: Check **"Get"** and **"List"**

4. **Select Principal**
   - Click **"Select principal"**
   - Search for your App Service name
   - Select it and click **"Select"**

5. **Save**
   - Click **"Add"** → **"Save"**

### 7.3 Configure App Service Application Setting

1. **Navigate to Configuration**
   - In your App Service, click **"Configuration"** in the left menu (under Settings)

2. **Add Application Setting**
   - Click **"+ New application setting"** button

3. **Enter Setting**
   - **Name**: `AzureKeyVault__VaultUrl`
     - ⚠️ **Important**: Use double underscore (`__`) for hierarchical config
   - **Value**: Paste your Key Vault URL (e.g., `https://myapp-keyvault-dev.vault.azure.net/`)

4. **Save**
   - Click **"OK"** button
   - Click **"Save"** button at the top
   - Click **"Continue"** to confirm (this will restart your app)

---

## Step 8: Verify Production Setup

1. **Check Application Logs**
   - In App Service, go to **"Log stream"** or **"App Service logs"**
   - Verify there are no Key Vault access errors

2. **Test Your Endpoints**
   - Test API endpoints that use connection strings
   - Verify they work correctly

3. **Monitor Key Vault Access**
   - In Key Vault, go to **"Access logs"** or **"Activity log"**
   - You should see access requests from your App Service

---

## Quick Reference Checklist

### Key Vault Setup
- [ ] Created Key Vault in Azure Portal
- [ ] Stored secret: `ConnectionStrings--DefaultConnection`
- [ ] Stored secret: `ConnectionStrings--AzureBlobStorage`
- [ ] Copied Key Vault URL

### Local Development
- [ ] Granted access to your user account (Access Policy or RBAC)
- [ ] Updated `appsettings.Development.json` with Key Vault URL
- [ ] Logged in with Azure CLI (`az login`)
- [ ] Tested application locally

### Production (App Service)
- [ ] Enabled Managed Identity on App Service
- [ ] Granted Key Vault access to Managed Identity
- [ ] Added `AzureKeyVault__VaultUrl` in App Service Configuration
- [ ] Verified application works in production

---

## Important Notes

1. **Secret Naming**: Always use double dashes (`--`) in secret names
   - ✅ Correct: `ConnectionStrings--DefaultConnection`
   - ❌ Wrong: `ConnectionStrings-DefaultConnection`

2. **Configuration Naming**: Use double underscore (`__`) in App Service settings
   - ✅ Correct: `AzureKeyVault__VaultUrl`
   - ❌ Wrong: `AzureKeyVault:VaultUrl`

3. **Access Methods**:
   - **Local**: Uses Azure CLI credentials (`az login`)
   - **Production**: Uses Managed Identity (automatic, no credentials needed)

4. **Security**:
   - Never commit Key Vault URLs with secrets to source control
   - Use different Key Vaults for different environments
   - Regularly rotate secrets

---

## Troubleshooting

### Can't Access Secrets Locally
- Verify you're logged in: `az account show`
- Check Access Policy or RBAC assignment in Key Vault
- Verify Key Vault URL in `appsettings.Development.json`

### App Service Can't Access Secrets
- Verify Managed Identity is enabled
- Check RBAC role assignment or Access Policy
- Verify `AzureKeyVault__VaultUrl` setting in App Service Configuration
- Check App Service logs for detailed error messages

### Secret Not Found
- Verify secret name uses double dashes: `ConnectionStrings--DefaultConnection`
- Check secret is enabled (not disabled)
- Verify secret exists in Key Vault

---

## Need Help?

- Check the detailed documentation: `AZURE_KEY_VAULT_IMPLEMENTATION.md`
- Azure Key Vault Documentation: https://learn.microsoft.com/en-us/azure/key-vault/
- Azure Portal Support: Use the "?" icon in Azure Portal for context-sensitive help

