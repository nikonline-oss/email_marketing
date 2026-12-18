namespace EmailMarketing.Core;

public interface IEmailMarketingSettingsStore
{
    Task<EmailMarketingOptions?> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(EmailMarketingOptions options, CancellationToken cancellationToken = default);
}
