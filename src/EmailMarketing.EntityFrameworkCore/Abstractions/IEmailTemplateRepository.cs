namespace EmailMarketing.EntityFrameworkCore;

public interface IEmailTemplateRepository
{
    Task<EmailTemplate?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmailTemplate>> ListTemplatesAsync(CancellationToken cancellationToken = default);

    Task AddTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default);

    Task UpdateTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default);
}
