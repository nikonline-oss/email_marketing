namespace EmailMarketing.Core;

public sealed class NullEmailMarketingSettingsStore : IEmailMarketingSettingsStore
{
    public Task<EmailMarketingOptions?> LoadAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<EmailMarketingOptions?>(null);

    public Task SaveAsync(EmailMarketingOptions options, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
