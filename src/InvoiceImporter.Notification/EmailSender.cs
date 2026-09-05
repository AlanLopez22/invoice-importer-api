namespace InvoiceImporter.Notification;

public class EmailSender(HttpClient httpClient, IOptions<ResendSettings> resendSettingsOptions) : IEmailSender
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ResendSettings _resendSettings = resendSettingsOptions.Value;

    public async Task SendAsync(string recipient, string subject, string body, bool isBodyHtml = true,
        IEnumerable<EmailAttachment>? attachments = null, CancellationToken cancellationToken = default)
    {
        var payload = new ResendEmailRequest
        {
            From = $"{_resendSettings.FromDisplay} <{_resendSettings.FromEmail}>",
            To = [recipient],
            Subject = subject,
            Html = isBodyHtml ? body : null,
            Text = isBodyHtml ? null : body,
            Attachments = await BuildAttachmentsAsync(attachments, cancellationToken),
        };

        using var response = await httpClient.PostAsJsonAsync("emails", payload, _jsonOptions, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"Resend request failed with status {(int)response.StatusCode}: {errorBody}");
        }
    }

    private static async Task<List<ResendAttachment>?> BuildAttachmentsAsync(
        IEnumerable<EmailAttachment>? attachments, CancellationToken cancellationToken)
    {
        var attachmentList = attachments?.ToList();
        if (attachmentList is not { Count: > 0 })
        {
            return null;
        }

        var result = new List<ResendAttachment>(attachmentList.Count);
        foreach (var attachment in attachmentList)
        {
            using var memoryStream = new MemoryStream();
            await attachment.Content.CopyToAsync(memoryStream, cancellationToken);

            result.Add(new ResendAttachment
            {
                Filename = attachment.FileName,
                Content = Convert.ToBase64String(memoryStream.ToArray()),
                ContentType = attachment.ContentType,
            });
        }

        return result;
    }

    private sealed class ResendEmailRequest
    {
        public required string From { get; init; }
        public required List<string> To { get; init; }
        public required string Subject { get; init; }
        public string? Html { get; init; }
        public string? Text { get; init; }
        public List<ResendAttachment>? Attachments { get; init; }
    }

    private sealed class ResendAttachment
    {
        public required string Filename { get; init; }
        public required string Content { get; init; }
        public required string ContentType { get; init; }
    }
}
