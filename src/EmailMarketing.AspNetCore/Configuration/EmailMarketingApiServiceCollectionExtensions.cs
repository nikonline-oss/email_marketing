using Microsoft.Extensions.DependencyInjection;

namespace EmailMarketing.AspNetCore;

public static class EmailMarketingApiServiceCollectionExtensions
{
    public static IServiceCollection AddEmailMarketingApi(
        this IServiceCollection services,
        Action<EmailMarketingApiOptions>? configure = null)
    {
        if (configure is not null)
        {
            services.Configure(configure);
        }

        services.AddOptions<EmailMarketingApiOptions>();
        services.AddProblemDetails();
        services.AddExceptionHandler<EmailMarketingExceptionHandler>();
        return services;
    }
}
