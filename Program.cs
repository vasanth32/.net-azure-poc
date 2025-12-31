using Microsoft.EntityFrameworkCore;
using AzureAppServicePOC.Data;
using AzureAppServicePOC.Services;
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Microsoft.Extensions.Logging;

  //"DefaultConnection": "Server=VASANTH\\SQLEXPRESS;Database=AzureAppServicePOC;Trusted_Connection=True;TrustServerCertificate=True;"


var builder = WebApplication.CreateBuilder(args);

// Configure Azure Key Vault if URL is provided
var keyVaultUrl = builder.Configuration["AzureKeyVault:VaultUrl"];
if (!string.IsNullOrEmpty(keyVaultUrl))
{
    try
    {
        // Use ChainedTokenCredential to try Azure CLI first, then DefaultAzureCredential
        // This ensures Azure CLI is tried first for local development
        var credential = new ChainedTokenCredential(
            new AzureCliCredential(),
            new DefaultAzureCredential()
        );
        
        builder.Configuration.AddAzureKeyVault(
            new Uri(keyVaultUrl),
            credential,
            new KeyVaultSecretManager());
        
        Console.WriteLine($"✓ Azure Key Vault configured: {keyVaultUrl}");
        Console.WriteLine("  Using Azure CLI authentication (if available, otherwise Managed Identity)");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠ Warning: Could not connect to Azure Key Vault: {ex.Message}");
        Console.WriteLine("  Make sure you're logged in: az login");
        Console.WriteLine("  Falling back to appsettings.json configuration.");
    }
}

// Verify connection strings are loaded (after all configuration sources)
var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
var blobStorageConnection = builder.Configuration.GetConnectionString("AzureBlobStorage");

if (string.IsNullOrEmpty(defaultConnection))
{
    var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger("Startup");
    logger.LogError("⚠ ERROR: DefaultConnection is empty or null!");
    logger.LogError("  Please verify Key Vault secrets or appsettings.json");
    throw new InvalidOperationException("DefaultConnection string is not configured. Please check Key Vault or appsettings.json");
}
else
{
    var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger("Startup");
    logger.LogInformation($"✓ DefaultConnection loaded (length: {defaultConnection.Length} chars)");
}

if (string.IsNullOrEmpty(blobStorageConnection))
{
    var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger("Startup");
    logger.LogWarning("⚠ WARNING: AzureBlobStorage connection string is empty or null!");
}

// Add services to the container
builder.Services.AddControllers();

// Add Entity Framework Core with SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Azure Blob Storage Service
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapControllers();

app.Run();

