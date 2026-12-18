using EmailMarketing.AspNetCore;
using EmailMarketing.Core;

namespace EmailMarketing.Web.Models;

public sealed record CampaignStatRow(
    CampaignResponse? Campaign,
    int MailingCount,
    MailingStatistics Statistics);
