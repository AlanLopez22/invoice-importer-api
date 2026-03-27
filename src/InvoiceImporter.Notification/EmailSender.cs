namespace InvoiceImporter.Notification;

public class EmailSender(IOptions<SmtpSettings> smtpSettingsOptions) : IEmailSender
{
    private readonly SmtpSettings _smtpSettings = smtpSettingsOptions.Value;

    public async Task SendAsync(string recipient, string subject, string body, bool isBodyHtml = true,
        IEnumerable<EmailAttachment>? attachments = null, CancellationToken cancellationToken = default)
    {
        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_smtpSettings.FromDisplay, _smtpSettings.FromEmail));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;

        var bodyPart = new TextPart(isBodyHtml ? "html" : "plain") { Text = body };

        var attachmentList = attachments?.ToList();
        if (attachmentList is { Count: > 0 })
        {
            var multipart = new Multipart("mixed")
            {
                bodyPart
            };

            foreach (var attachment in attachmentList)
            {
                var part = new MimePart(attachment.ContentType)
                {
                    Content = new MimeContent(attachment.Content),
                    ContentDisposition = new ContentDisposition(ContentDisposition.Attachment),
                    ContentTransferEncoding = ContentEncoding.Base64,
                    FileName = attachment.FileName
                };
                multipart.Add(part);
            }

            message.Body = multipart;
        }
        else
        {
            message.Body = bodyPart;
        }

        using var client = new SmtpClient();

        if (_smtpSettings.Timeout.HasValue)
        {
            client.Timeout = _smtpSettings.Timeout.Value;
        }

        var socketOptions = _smtpSettings.EnableSsl ? SecureSocketOptions.Auto : SecureSocketOptions.None;
        await client.ConnectAsync(_smtpSettings.Host, _smtpSettings.Port, socketOptions, cancellationToken);

        if (!string.IsNullOrEmpty(_smtpSettings.User))
        {
            await client.AuthenticateAsync(_smtpSettings.User, _smtpSettings.Password, cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}
