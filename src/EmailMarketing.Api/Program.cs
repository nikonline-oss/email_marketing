using System.Security.Cryptography;
using System.Text;
using EmailMarketing.AspNetCore;
using EmailMarketing.Core;
using EmailMarketing.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (int.TryParse(port, out var portNumber) && portNumber is > 0 and <= 65535)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{portNumber}");
}

// Render provides the public URL of every web service. It is the correct
// value for tracking links when EmailMarketing:PublicBaseUrl is not explicitly
// supplied through the environment.
if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EmailMarketing__PublicBaseUrl")))
{
    var renderUrl = Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL");
    if (!string.IsNullOrWhiteSpace(renderUrl))
    {
        builder.Configuration["EmailMarketing:PublicBaseUrl"] = renderUrl.TrimEnd('/');
    }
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
builder.Services.AddEmailMarketingApi();

builder.Services.AddOpenApi();

var app = builder.Build();

await app.Services.InitializeEmailMarketingDatabaseAsync();
await app.Services.GetRequiredService<EmailMarketingSettingsManager>().LoadAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();

var apiKey = app.Configuration["EmailMarketing:ApiKey"];
if (!string.IsNullOrWhiteSpace(apiKey))
{
    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/api/email-marketing"))
        {
            var providedKey = context.Request.Headers["X-Api-Key"].ToString();
            if (!FixedTimeEquals(apiKey, providedKey))
            {
                context.Response.Headers.WWWAuthenticate = "ApiKey";
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "Invalid API key",
                    detail = "Set the X-Api-Key request header to the key configured in EmailMarketing:ApiKey."
                });
                return;
            }
        }

        await next();
    });
}

app.MapGet("/", () => Results.Ok(new
{
    name = "EmailMarketing API",
    openApi = "/openapi/v1.json",
    api = "/api/email-marketing"
}));

app.MapEmailMarketingApi();

app.Run();

static bool FixedTimeEquals(string expected, string provided)
{
    var expectedBytes = Encoding.UTF8.GetBytes(expected);
    var providedBytes = Encoding.UTF8.GetBytes(provided);
    return expectedBytes.Length == providedBytes.Length &&
           CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
}


