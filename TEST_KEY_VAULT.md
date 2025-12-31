# Testing Azure Key Vault Connection

## Quick Test Steps

### Step 1: Verify Azure CLI Login
Open PowerShell or Command Prompt and run:
```bash
az login
az account show
```

If you see your account details, you're logged in. If not, run `az login` and sign in.

### Step 2: Verify Key Vault Access
Test if you can access the secrets:
```bash
az keyvault secret show --vault-name myapp-keyvault-dev --name "ConnectionStrings--DefaultConnection"
```

If this works, you have access! If you get an "Access Denied" error, you need to grant access (see Step 3).

### Step 3: Grant Access (If Needed)

#### Option A: Using Access Policies (Quick)
1. Go to Azure Portal → Your Key Vault (`myapp-keyvault-dev`)
2. Click **"Access policies"** in the left menu
3. Click **"+ Create"** or **"+ Add Access Policy"**
4. **Secret permissions**: Check **"Get"** and **"List"**
5. Click **"Select principal"** → Search for your email (`mr.vasanth.r@gmail.com`)
6. Select your account → Click **"Select"**
7. Click **"Add"** → Click **"Save"** at the top

#### Option B: Using RBAC (Recommended)
1. Go to Azure Portal → Your Key Vault (`myapp-keyvault-dev`)
2. Click **"Access Control (IAM)"** in the left menu
3. Click **"+ Add"** → **"Add role assignment"**
4. **Role**: Search and select **"Key Vault Secrets User"**
5. **Members**: Click **"+ Select members"**
6. Search for your email → Select → **"Next"** → **"Review + assign"**

### Step 4: Test Your Application
1. Make sure you're logged in: `az login`
2. Run your application: `dotnet run`
3. Check the console output - it should start without errors
4. Test your API endpoints

### Step 5: Verify Secrets Are Loading
You can add temporary logging to verify secrets are loaded from Key Vault:

In `Program.cs`, after the Key Vault configuration, you can add:
```csharp
// Temporary: Verify Key Vault secrets are loaded
var testConnection = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrEmpty(testConnection))
{
    Console.WriteLine("✓ Connection string loaded successfully from Key Vault");
}
else
{
    Console.WriteLine("⚠ Warning: Connection string is empty");
}
```

## Troubleshooting

### Error: "Access Denied"
- **Solution**: Grant access using Step 3 above

### Error: "The specified vault not found"
- **Solution**: Verify the Key Vault URL in `appsettings.Development.json` matches your Key Vault name

### Error: "A secret with (name) was not found"
- **Solution**: Verify secret names use double dashes: `ConnectionStrings--DefaultConnection` (not single dash)

### Error: "No Azure credentials found"
- **Solution**: Run `az login` to authenticate

### Application starts but connection string is empty
- **Solution**: 
  1. Verify secrets exist in Key Vault
  2. Check secret names match exactly (case-sensitive)
  3. Verify you have "Get" permission on the secrets

## Success Indicators

✅ Application starts without connection string errors
✅ API endpoints work correctly
✅ Database connections succeed
✅ Blob Storage operations work

## Next Steps After Testing

Once local testing works:
1. Deploy to Azure App Service
2. Enable Managed Identity on App Service
3. Grant Key Vault access to Managed Identity
4. Set `AzureKeyVault__VaultUrl` in App Service Configuration
5. Test production deployment

