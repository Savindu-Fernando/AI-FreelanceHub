using AI_FreelanceHub.Web.Repositories;
using Microsoft.AspNetCore.Authentication.Cookies;
using AI_FreelanceHub.Web.Data;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

// Keep the SQLite database in the project's Database folder.
var databaseDirectory = Path.Combine(
    builder.Environment.ContentRootPath,
    "Database");

Directory.CreateDirectory(databaseDirectory);

var databasePath = Path.Combine(
    databaseDirectory,
    "AIFreelanceDB.db");

var sqliteConnectionString = new SqliteConnectionStringBuilder
{
    DataSource = databasePath,
    ForeignKeys = true
}.ToString();

// Make this connection string available to the rest of the application.
builder.Configuration["ConnectionStrings:DefaultConnection"] =
    sqliteConnectionString;

// Create and populate the database only if it has not been initialized yet.
var schemaPath = Path.Combine(
    databaseDirectory,
    "SQL",
    "CreateTables_SQLite.sql");

var sampleDataPath = Path.Combine(
    databaseDirectory,
    "SQL",
    "SampleData_SQLite.sql");

await DatabaseInitializer.InitializeAsync(
    sqliteConnectionString,
    schemaPath,
    sampleDataPath);

// Create database views for new and existing databases.
var viewsPath = Path.Combine(
    databaseDirectory,
    "SQL",
    "CreateViews.sql");

using (var connection = new SqliteConnection(sqliteConnectionString))
{
    await connection.OpenAsync();

    using var command = connection.CreateCommand();

    command.CommandText = await File.ReadAllTextAsync(viewsPath);

    await command.ExecuteNonQueryAsync();
}

// Install triggers for both existing and newly initialized databases.
var triggersPath = Path.Combine(
    databaseDirectory,
    "SQL",
    "CreateTriggers.sql");

using (var connection = new SqliteConnection(sqliteConnectionString))
{
    await connection.OpenAsync();

    using var transaction = connection.BeginTransaction();

    using var command = connection.CreateCommand();

    command.Transaction = transaction;

    command.CommandText = await File.ReadAllTextAsync(triggersPath);

    await command.ExecuteNonQueryAsync();

    transaction.Commit();
}

// Install the additive completion-request table
// for existing and new databases.
var workflowPath = Path.Combine(
    databaseDirectory,
    "SQL",
    "CreateAssignmentWorkflow.sql");

using (var connection = new SqliteConnection(sqliteConnectionString))
{
    await connection.OpenAsync();

    using var command = connection.CreateCommand();

    command.CommandText = await File.ReadAllTextAsync(workflowPath);

    await command.ExecuteNonQueryAsync();
}

// Add services to the container.
builder.Services.AddRazorPages();

// Register repositories.
builder.Services.AddScoped<ProjectRepository>();
builder.Services.AddScoped<AccountRepository>();
builder.Services.AddScoped<ProposalRepository>();
builder.Services.AddScoped<AssignmentRepository>();
builder.Services.AddScoped<PaymentRepository>();
builder.Services.AddScoped<ReviewRepository>();

// Admin Project & Proposal Monitoring repository.
builder.Services.AddScoped<AdminMonitoringRepository>();

// Manager Dashboard repository.
builder.Services.AddScoped<ManagerRepository>();

// Configure authentication.
builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";

        options.AccessDeniedPath = "/Account/AccessDenied";

        options.ExpireTimeSpan = TimeSpan.FromDays(7);

        options.SlidingExpiration = true;

        options.Cookie.HttpOnly = true;

        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });

// Configure authorization.
builder.Services.AddAuthorization();

var app = builder.Build();

// Automatically open the application when it starts.
app.Lifetime.ApplicationStarted.Register(() =>
{
    var url = app.Urls.FirstOrDefault(u => u.StartsWith("https"))
              ?? app.Urls.FirstOrDefault();

    if (url != null)
    {
        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo(url)
                {
                    UseShellExecute = true
                });
        }
        catch
        {
            // Ignore browser launch errors.
        }
    }
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

// Map Razor Pages and their static assets.
app.MapRazorPages()
   .WithStaticAssets();

// Redirect the homepage to the main dashboard.
app.MapGet("/", context =>
{
    context.Response.Redirect("/Index");

    return Task.CompletedTask;
});

app.Run();
