using EmailMarketing.AspNetCore;
using EmailMarketing.Core;

namespace EmailMarketing.Web.Models;

public sealed record MailingStatRow(
    MailingResponse Mailing,
    CampaignResponse? Campaign,
    MailingStatistics Statistics);
