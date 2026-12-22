using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EmailMarketing.EntityFrameworkCore;

public sealed class EmailMarketingDbContext : DbContext
{
    public EmailMarketingDbContext(DbContextOptions<EmailMarketingDbContext> options)
        : base(options)
    {
    }

    public DbSet<Campaign> Campaigns => Set<Campaign>();

    public DbSet<Contact> Contacts => Set<Contact>();

    public DbSet<Segment> Segments => Set<Segment>();

    public DbSet<EmailTemplate> Templates => Set<EmailTemplate>();

    public DbSet<Mailing> Mailings => Set<Mailing>();

    public DbSet<MailingRecipient> MailingRecipients => Set<MailingRecipient>();

    internal DbSet<SegmentMembership> SegmentMemberships => Set<SegmentMembership>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EmailMarketingDbContext).Assembly);

        // PostgreSQL хранит DateTimeOffset как timestamptz нативно. Только
        // необязательному SQLite-провайдеру в тестах нужна конвертация в сортируемый long.
        if (string.Equals(
                Database.ProviderName,
                "Microsoft.EntityFrameworkCore.Sqlite",
                StringComparison.Ordinal))
        {
            foreach (var property in modelBuilder.Model
                         .GetEntityTypes()
                         .SelectMany(entityType => entityType.GetProperties())
                         .Where(property =>
                             property.ClrType == typeof(DateTimeOffset) ||
                             property.ClrType == typeof(DateTimeOffset?)))
            {
                property.SetValueConverter(new DateTimeOffsetToBinaryConverter());
            }
        }
    }
}
