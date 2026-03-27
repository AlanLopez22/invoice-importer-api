namespace InvoiceImporter.Notification;

public static class EmailSenderExtensions
{
    public static Task SendAsync(this IEmailSender emailSender, string to,
        string subject, string body, bool isBodyHtml = true,
        IEnumerable<EmailAttachment>? attachments = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(emailSender);
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(body);

        return emailSender.SendAsync(to, subject, body, isBodyHtml, attachments, cancellationToken);
    }
}