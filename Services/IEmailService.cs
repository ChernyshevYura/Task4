namespace Task4.Services;

public interface IEmailService
{
    Task SendAsync(
        string recipient,
        string subject,
        string htmlContent,
        CancellationToken cancellationToken = default);
}
