

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.Azure.Cosmos;
using SecureStudentManagement.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllersWithViews();

// Register Cosmos DB Service
CosmosDbService cosmosService = null;
try
{
    cosmosService = await InitializeCosmosClientInstanceAsync(builder.Configuration);
    builder.Services.AddSingleton(cosmosService);
}
catch (Exception ex)
{
    Console.WriteLine($"? Failed to initialize Cosmos DB: {ex.Message}");
    throw; // Let it crash visibly for now
}

// Register BlobStorageService (if constructor uses IConfiguration, pass it)
builder.Services.AddSingleton<BlobStorageService>();

// Authentication: Cookie + Google
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
})
.AddGoogle(options =>
{
    options.ClientId = builder.Configuration["Authentication:Google:ClientId"];
    options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
    options.CallbackPath = "/signin-google";
    options.Scope.Add("profile");
    options.Scope.Add("email");
    options.SaveTokens = true;
});

// Optional: Add Role-based Authorization policy
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireClaim("role", "admin"));
});

// Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

// Middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Cosmos DB Initializer
static async Task<CosmosDbService> InitializeCosmosClientInstanceAsync(IConfiguration configuration)
{
    string connectionString = configuration["CosmosDb:ConnectionString"];
    string databaseName = configuration["CosmosDb:DatabaseName"];
    string containerName = configuration["CosmosDb:ContainerName"];

    if (string.IsNullOrEmpty(connectionString) ||
        string.IsNullOrEmpty(databaseName) ||
        string.IsNullOrEmpty(containerName))
    {
        throw new Exception("Missing Cosmos DB configuration values.");
    }

    CosmosClient client = new CosmosClient(connectionString);
    DatabaseResponse database = await client.CreateDatabaseIfNotExistsAsync(databaseName);
    ContainerResponse container = await database.Database.CreateContainerIfNotExistsAsync(containerName, "/id");

    return new CosmosDbService(configuration);
}
