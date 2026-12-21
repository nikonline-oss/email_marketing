using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace EmailMarketing.Core;

public static class EmailMarketingServiceCollectionExtensions
{
    public static IServiceCollection AddEmailMarketingCore(
        this IServiceCollection services,
        Action<EmailMarketingOptions>? configure = null)
    {
        if (configure is not null)
        {
            services.Configure(configure);
        }

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IEmailMarketingSettingsStore, NullEmailMarketingSettingsStore>();
        services.TryAddSingleton<EmailMarketingSettingsManager>();
        services.TryAddSingleton<EmailTokenGenerator>();
        services.TryAddSingleton<EmailTemplateRenderer>();
        services.TryAddSingleton<IEmailSender, SmtpEmailSender>();

        services.TryAddScoped<MailingValidator>();
        services.TryAddScoped<MailingDispatcher>();
        services.TryAddScoped<CampaignService>();
        services.TryAddScoped<ContactService>();
        services.TryAddScoped<SegmentService>();
        services.TryAddScoped<TemplateService>();
        services.TryAddScoped<MailingService>();
        services.TryAddScoped<EmailTrackingService>();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, EmailMarketingBackgroundService>());
        return services;
    }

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

    public static IServiceCollection AddEmailMarketingJsonSettings(
        this IServiceCollection services,
        string filePath)
    {
        services.RemoveAll<IEmailMarketingSettingsStore>();
        services.AddSingleton<IEmailMarketingSettingsStore>(new JsonEmailMarketingSettingsStore(filePath));
        return services;
    }
}
