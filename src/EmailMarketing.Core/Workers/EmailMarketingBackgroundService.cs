using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmailMarketing.Core;

public sealed class EmailMarketingBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<EmailMarketingOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EmailMarketingBackgroundService> _logger;

    public EmailMarketingBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<EmailMarketingOptions> options,
        TimeProvider timeProvider,
        ILogger<EmailMarketingBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var current = _options.Value;
            if (current.EnableBackgroundWorker)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var dispatcher = scope.ServiceProvider.GetRequiredService<MailingDispatcher>();
                    var sent = await dispatcher.ProcessDueAsync(stoppingToken);

                    if (sent > 0)
                    {
                        _logger.LogInformation("Email marketing worker sent {Count} email(s).", sent);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Email marketing worker iteration failed.");
                }
            }

            var delay = current.EnableBackgroundWorker
                ? current.PollingInterval
                : TimeSpan.FromSeconds(5);
            if (delay <= TimeSpan.Zero)
            {
                delay = TimeSpan.FromSeconds(10);
            }

            try
            {
                await Task.Delay(delay, _timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
