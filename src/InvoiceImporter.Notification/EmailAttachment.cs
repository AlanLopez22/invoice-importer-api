namespace InvoiceImporter.Notification;

public sealed record EmailAttachment(string FileName, Stream Content, string ContentType = "application/octet-stream");
