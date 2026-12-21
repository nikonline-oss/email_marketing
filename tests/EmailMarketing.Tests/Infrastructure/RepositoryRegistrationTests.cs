using EmailMarketing.Core;
using Microsoft.Extensions.DependencyInjection;

namespace EmailMarketing.Tests;

public sealed class RepositoryRegistrationTests
{
    [Fact]
    public void AddEmailMarketingInMemory_RegistersAllAggregateRepositories()
    {
        var services = new ServiceCollection();
        services.AddEmailMarketingInMemory();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<InMemoryCampaignRepository>(
            scope.ServiceProvider.GetRequiredService<ICampaignRepository>());
        Assert.IsType<InMemoryContactRepository>(
            scope.ServiceProvider.GetRequiredService<IContactRepository>());
        Assert.IsType<InMemorySegmentRepository>(
            scope.ServiceProvider.GetRequiredService<ISegmentRepository>());
        Assert.IsType<InMemoryTemplateRepository>(
            scope.ServiceProvider.GetRequiredService<IEmailTemplateRepository>());
        Assert.IsType<InMemoryMailingRepository>(
            scope.ServiceProvider.GetRequiredService<IMailingRepository>());
        Assert.IsType<InMemoryMailingRecipientRepository>(
            scope.ServiceProvider.GetRequiredService<IMailingRecipientRepository>());
    }
}
