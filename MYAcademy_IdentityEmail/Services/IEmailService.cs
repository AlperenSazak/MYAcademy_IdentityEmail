namespace MYAcademy_IdentityEmail.Services
{
    public interface IEmailService
    {
        Task SendAsync(string toEmail, string toName, string subject, string htmlBody,
                       string? replyToEmail = null, string? fromDisplayName = null);
    }
}
