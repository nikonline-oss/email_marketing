namespace EmailMarketing.AspNetCore;

public sealed class EmailMarketingApiOptions
{
    public string RoutePrefix { get; set; } = "/api/email-marketing";

    public string? AuthorizationPolicy { get; set; }

    public bool MapPublicEndpoints { get; set; } = true;
}
