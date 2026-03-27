namespace InvoiceImporter.Notification;

public interface IEmailSender
{
    Task SendAsync(string recipient, string subject, string body, bool isBodyHtml = true,
        IEnumerable<EmailAttachment>? attachments = null, CancellationToken cancellationToken = default);
}
