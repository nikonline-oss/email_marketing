using EmailMarketing.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EmailMarketing.AspNetCore;

public static class EmailMarketingEndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapEmailMarketingApi(this IEndpointRouteBuilder endpoints)
    {
        var apiOptions = endpoints.ServiceProvider.GetRequiredService<IOptions<EmailMarketingApiOptions>>().Value;
        var coreOptions = endpoints.ServiceProvider.GetRequiredService<IOptions<EmailMarketingOptions>>().Value;
        var prefix = RoutePaths.NormalizeRoutePrefix(apiOptions.RoutePrefix);

        var api = endpoints.MapGroup(prefix).WithTags("Email Marketing");

        if (!string.IsNullOrWhiteSpace(apiOptions.AuthorizationPolicy))
        {
            api.RequireAuthorization(apiOptions.AuthorizationPolicy);
        }

        CampaignEndpoints.Map(api, prefix);
        ContactEndpoints.Map(api, prefix);
        SegmentEndpoints.Map(api, prefix);
        TemplateEndpoints.Map(api, prefix);
        MailingEndpoints.Map(api, prefix);
        SettingsEndpoints.Map(api);

        if (apiOptions.MapPublicEndpoints)
        {
            PublicEndpoints.Map(endpoints, coreOptions);
        }

        return endpoints;
    }
}
