using EmailMarketing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace EmailMarketing.Core;

public static class EmailMarketingEntityFrameworkCoreServiceCollectionExtensions
{
    public static IServiceCollection AddEmailMarketingEntityFrameworkCore(
        this IServiceCollection services,
        string connectionString,
        Action<EmailMarketingOptions>? configure = null)
    {
        return services.AddEmailMarketingEntityFrameworkCore(
            options => options.UseNpgsql(NormalizePostgresConnectionString(connectionString)),
            configure);
    }

    public static IServiceCollection AddEmailMarketingEntityFrameworkCore(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureDbContext,
        Action<EmailMarketingOptions>? configure = null)
    {
        services.AddEmailMarketingCore(configure);
        services.AddDbContext<EmailMarketingDbContext>(configureDbContext);
        services.RemoveAll<ICampaignRepository>();
        services.RemoveAll<IContactRepository>();
        services.RemoveAll<ISegmentRepository>();
        services.RemoveAll<IEmailTemplateRepository>();
        services.RemoveAll<IMailingRepository>();
        services.RemoveAll<IMailingRecipientRepository>();
        services.AddScoped<ICampaignRepository, EntityFrameworkCampaignRepository>();
        services.AddScoped<IContactRepository, EntityFrameworkContactRepository>();
        services.AddScoped<ISegmentRepository, EntityFrameworkSegmentRepository>();
        services.AddScoped<IEmailTemplateRepository, EntityFrameworkTemplateRepository>();
        services.AddScoped<IMailingRepository, EntityFrameworkMailingRepository>();
        services.AddScoped<IMailingRecipientRepository, EntityFrameworkMailingRecipientRepository>();
        return services;
    }

    /// <summary>
    /// Npgsql ожидает строку подключения в формате «ключ=значение», а хостинги
    /// часто предоставляют postgresql:// URL. Преобразуем такой формат без потери
    /// URL-экранированных учётных данных и имени базы данных.
    /// </summary>
    private static string NormalizePostgresConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString) ||
            (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
             !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)))
        {
            return connectionString;
        }

        var uri = new Uri(connectionString);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.Trim('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = SslMode.Require
        };

        foreach (var pair in uri.Query.TrimStart('?').Split(
                     '&',
                     StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2 &&
                parts[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<SslMode>(Uri.UnescapeDataString(parts[1]), ignoreCase: true, out var sslMode))
            {
                builder.SslMode = sslMode;
            }
        }

        return builder.ConnectionString;
    }

    /// <summary>
    /// Создаёт таблицы email-маркетинга для примера и небольших интеграций.
    /// В production-приложениях это можно заменить на EF Core-миграции.
    /// </summary>
    public static async Task InitializeEmailMarketingDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EmailMarketingDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);
    }
}
