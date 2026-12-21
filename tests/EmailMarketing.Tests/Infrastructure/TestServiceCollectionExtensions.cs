using EmailMarketing.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EmailMarketing.Tests;

public static class TestServiceCollectionExtensions
{
    public static IServiceCollection AddEmailMarketingInMemory(
        this IServiceCollection services,
        Action<EmailMarketingOptions>? configure = null)
    {
        services.AddEmailMarketingCore(configure);
        services.TryAddSingleton<ICampaignRepository, InMemoryCampaignRepository>();
        services.TryAddSingleton<IContactRepository, InMemoryContactRepository>();
        services.TryAddSingleton<ISegmentRepository, InMemorySegmentRepository>();
        services.TryAddSingleton<IEmailTemplateRepository, InMemoryTemplateRepository>();
        services.TryAddSingleton<IMailingRepository, InMemoryMailingRepository>();
        services.TryAddSingleton<IMailingRecipientRepository, InMemoryMailingRecipientRepository>();
        return services;
    }
}
