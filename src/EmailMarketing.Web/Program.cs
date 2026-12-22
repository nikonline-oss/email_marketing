using System.Globalization;
using EmailMarketing.Core;
using EmailMarketing.Web;
using EmailMarketing.Web.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

var ru = CultureInfo.GetCultureInfo("ru-RU");
CultureInfo.DefaultThreadCurrentCulture = ru;
CultureInfo.DefaultThreadCurrentUICulture = ru;

var builder = WebApplication.CreateBuilder(args);

// On Render the public URL of this web service is the correct base for
// tracking links unless it was explicitly overridden through the environment.
if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EmailMarketing__PublicBaseUrl")))
{
    var renderUrl = Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL");
    if (!string.IsNullOrWhiteSpace(renderUrl))
    {
        builder.Configuration["EmailMarketing:PublicBaseUrl"] = renderUrl.TrimEnd('/');
    }
}

var port = Environment.GetEnvironmentVariable("PORT");
if (int.TryParse(port, out var portNumber) && portNumber is > 0 and <= 65535)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{portNumber}");
}

var connectionString = builder.Configuration.GetConnectionString("EmailMarketing")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:EmailMarketing must contain a PostgreSQL connection string.");

var settingsFile = builder.Configuration["EmailMarketingSettingsFile"]
    ?? "email-marketing-settings.json";
if (!Path.IsPathRooted(settingsFile))
{
    settingsFile = Path.Combine(builder.Environment.ContentRootPath, settingsFile);
}

builder.Services.AddEmailMarketingEntityFrameworkCore(
    connectionString,
    options => builder.Configuration.GetSection("EmailMarketing").Bind(options));
builder.Services.AddEmailMarketingJsonSettings(settingsFile);

var usersFile = builder.Configuration["WebAuth:UsersFile"] ?? "App_Data/users.json";
if (!Path.IsPathRooted(usersFile))
{
    usersFile = Path.Combine(builder.Environment.ContentRootPath, usersFile);
}

// In hosted environments there is no existing user file. A configured initial
// admin password seeds only that administrator instead of the demo accounts.
var initialAdminPassword = builder.Configuration["WebAuth:InitialAdminPassword"];
builder.Services.AddSingleton(new WebUserStore(usersFile, initialAdminPassword));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "EmailMarketing.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        AuthPolicies.CanEdit,
        policy => policy.RequireRole(AppRoles.Admin, AppRoles.Marketer));
    options.AddPolicy(
        AuthPolicies.AdminOnly,
        policy => policy.RequireRole(AppRoles.Admin));
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

var app = builder.Build();

await app.Services.InitializeEmailMarketingDatabaseAsync();
await app.Services.GetRequiredService<EmailMarketingSettingsManager>().LoadAsync();
await app.Services.GetRequiredService<WebUserStore>().InitializeAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseRouting();
app.MapStaticAssets();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapEmailMarketingPublicEndpoints();

app.Run();
