using System.Globalization;
using EmailMarketing.Web.Clients;
using EmailMarketing.Web.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

var ru = CultureInfo.GetCultureInfo("ru-RU");
CultureInfo.DefaultThreadCurrentCulture = ru;
CultureInfo.DefaultThreadCurrentUICulture = ru;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (int.TryParse(port, out var portNumber) && portNumber is > 0 and <= 65535)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{portNumber}");
}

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

builder.Services.AddHttpClient<EmailMarketingApiClient>(client =>
{
    var baseUrl = builder.Configuration["EmailMarketingApi:BaseUrl"] ?? "http://localhost:5118";
    if (!baseUrl.EndsWith('/'))
    {
        baseUrl += "/";
    }

    if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
    {
        throw new InvalidOperationException(
            "EmailMarketingApi:BaseUrl must be an absolute URL, for example http://localhost:5118.");
    }

    client.BaseAddress = baseUri;
    client.Timeout = TimeSpan.FromSeconds(60);

    var apiKey = builder.Configuration["EmailMarketingApi:ApiKey"];
    if (!string.IsNullOrWhiteSpace(apiKey))
    {
        client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
    }
});

var app = builder.Build();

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

app.Run();


