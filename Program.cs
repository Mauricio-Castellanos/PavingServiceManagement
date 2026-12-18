using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PavingServiceManagement.Data;
using PavingServiceManagement.Services;

var builder = WebApplication.CreateBuilder(args);

// A classroom PC may not have permission to create a Windows event source.
// Console and debug logging remain available in Visual Studio.
if (OperatingSystem.IsWindows())
    builder.Logging.AddFilter<Microsoft.Extensions.Logging.EventLog.EventLogLoggerProvider>(
        category: null, LogLevel.None);

// Register the services that controllers request in their constructors.
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<WeatherService>(client =>
    client.Timeout = TimeSpan.FromSeconds(5));

// Keep the SQLite database and sign-in keys outside the public wwwroot directory.
// A container can point PavingDataPath to its mounted persistent volume.
var folder = builder.Configuration["PavingDataPath"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(folder);
builder.Services.AddDataProtection().PersistKeysToFileSystem(
    Directory.CreateDirectory(Path.Combine(folder, "keys")));
var connection = new SqliteConnectionStringBuilder { DataSource = Path.Combine(folder, "paving.db") };
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connection.ToString()));

// Identity stores password hashes and role assignments in the same database.
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Lockout.MaxFailedAccessAttempts = 5;
}).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    if (!builder.Environment.IsDevelopment())
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

var app = builder.Build();

// On first run EF creates the tables. Restarting reuses the existing database.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();
    await SeedData.InitializeAsync(scope.ServiceProvider, app.Environment.IsDevelopment());
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    // A hosting proxy may terminate TLS and enforce HTTPS at the public edge.
    if (!builder.Configuration.GetValue<bool>("HttpsAtProxy"))
        app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
// First identify the signed-in user, then check whether the route allows that user.
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
