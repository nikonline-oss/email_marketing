using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class EmailMarketingSettingsTests
{
    [Fact]
    public async Task UpdateAsync_MutatesSharedOptions_AndPreservesPasswordWhenBlank()
    {
        var current = CreateOptions();
        current.Smtp.Password = "existing-secret";
        var store = new FakeSettingsStore();
        var manager = new EmailMarketingSettingsManager(
            Microsoft.Extensions.Options.Options.Create(current),
            store);

        var update = manager.GetSnapshot();
        update.DefaultFromEmail = "new@example.test";
        update.AllowedFromEmails = ["new@example.test"];
        update.PublicBaseUrl = "https://new.example.test";
        update.Smtp = new SmtpOptions
        {
            Host = "smtp.example.test",
            Port = 2525,
            Password = string.Empty,
            TrustedCertificateThumbprint = "A3DFFF738712AFDC4D127968998616AFE49C3887"
        };

        await manager.UpdateAsync(update);

        Assert.Equal("new@example.test", current.DefaultFromEmail);
        Assert.Equal(new[] { "new@example.test" }, current.AllowedFromEmails);
        Assert.Equal("https://new.example.test", current.PublicBaseUrl);
        Assert.Equal("smtp.example.test", current.Smtp.Host);
        Assert.Equal("existing-secret", current.Smtp.Password);
        Assert.Equal("A3DFFF738712AFDC4D127968998616AFE49C3887", current.Smtp.TrustedCertificateThumbprint);
        Assert.NotNull(store.Saved);
        Assert.Equal("existing-secret", store.Saved!.Smtp.Password);
        Assert.Equal("A3DFFF738712AFDC4D127968998616AFE49C3887", store.Saved.Smtp.TrustedCertificateThumbprint);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesPasswordWhenProvided()
    {
        var current = CreateOptions();
        current.Smtp.Password = "existing-secret";
        var store = new FakeSettingsStore();
        var manager = new EmailMarketingSettingsManager(
            Microsoft.Extensions.Options.Options.Create(current),
            store);

        var update = manager.GetSnapshot();
        update.Smtp = new SmtpOptions
        {
            Host = current.Smtp.Host,
            Password = "new-secret"
        };

        await manager.UpdateAsync(update);

        Assert.Equal("new-secret", current.Smtp.Password);
        Assert.Equal("new-secret", store.Saved!.Smtp.Password);
    }

    [Fact]
    public async Task LoadAsync_AppliesStoredValuesButKeepsHostOwnedPaths()
    {
        var current = CreateOptions();
        current.UnsubscribePath = "/host-unsubscribe";
        current.OpenTrackingPath = "/host-open";
        current.ClickTrackingPath = "/host-click";
        current.ClickTrackingSigningKey = "host-click-key";
        var stored = CreateOptions();
        stored.PublicBaseUrl = "https://stored.example.test";
        stored.UnsubscribePath = "/stored-unsubscribe";
        stored.OpenTrackingPath = "/stored-open";
        stored.ClickTrackingEnabled = true;
        stored.ClickTrackingPath = "/stored-click";
        stored.ClickTrackingSigningKey = "stored-click-key";
        stored.Smtp = new SmtpOptions
        {
            Host = "stored-smtp.example.test",
            Password = "stored-secret"
        };

        var store = new FakeSettingsStore { ToLoad = stored };
        var manager = new EmailMarketingSettingsManager(
            Microsoft.Extensions.Options.Options.Create(current),
            store);

        await manager.LoadAsync();

        Assert.Equal("https://stored.example.test", current.PublicBaseUrl);
        Assert.Equal("stored-smtp.example.test", current.Smtp.Host);
        Assert.Equal("stored-secret", current.Smtp.Password);
        Assert.Equal("/host-unsubscribe", current.UnsubscribePath);
        Assert.Equal("/host-open", current.OpenTrackingPath);
        Assert.True(current.ClickTrackingEnabled);
        Assert.Equal("/host-click", current.ClickTrackingPath);
        Assert.Equal("host-click-key", current.ClickTrackingSigningKey);
    }

    [Fact]
    public async Task JsonStore_RoundTripsOptions()
    {
        var directory = Path.Combine(Path.GetTempPath(), "email-marketing-tests", Guid.NewGuid().ToString("N"));
        var filePath = Path.Combine(directory, "settings.json");

        try
        {
            var store = new JsonEmailMarketingSettingsStore(filePath);
            var options = CreateOptions();
            options.Smtp.Password = "json-secret";

            await store.SaveAsync(options);
            var loaded = await store.LoadAsync();

            Assert.NotNull(loaded);
            Assert.Equal(options.DefaultFromEmail, loaded!.DefaultFromEmail);
            Assert.Equal(options.PublicBaseUrl, loaded.PublicBaseUrl);
            Assert.Equal(options.Smtp.Password, loaded.Smtp.Password);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private static EmailMarketingOptions CreateOptions() => new()
    {
        DefaultFromEmail = "noreply@example.test",
        DefaultFromName = "Example",
        AllowedFromEmails = ["noreply@example.test"],
        PublicBaseUrl = "https://example.test",
        Smtp = new SmtpOptions
        {
            Host = "smtp.example.test",
            Port = 2525
        }
    };

    private sealed class FakeSettingsStore : IEmailMarketingSettingsStore
    {
        public EmailMarketingOptions? ToLoad { get; set; }

        public EmailMarketingOptions? Saved { get; private set; }

        public Task<EmailMarketingOptions?> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(ToLoad);

        public Task SaveAsync(EmailMarketingOptions options, CancellationToken cancellationToken = default)
        {
            Saved = options;
            return Task.CompletedTask;
        }
    }
}
