using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EmailMarketing.EntityFrameworkCore;

public static class EntityFrameworkServiceCollectionExtensions
{
    /// <summary>
    /// Creates the email-marketing tables for the sample and small integrations.
    /// Production applications can replace this with EF Core migrations.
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
