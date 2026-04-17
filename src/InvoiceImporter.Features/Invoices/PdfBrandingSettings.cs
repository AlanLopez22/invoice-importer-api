namespace InvoiceImporter.Features.Invoices;

public sealed class PdfBrandingSettings
{
    public const string SectionName = "PdfBranding";

    /// <summary>Trade/commercial company name shown large in the header.</summary>
    public string? CompanyName { get; init; }

    /// <summary>Path to the top-right logo image (Logo2.png).</summary>
    public string? TopLogoPath { get; init; }

    /// <summary>Path to the bottom footer logo image (Logo1.png).</summary>
    public string? BottomLogoPath { get; init; }

    /// <summary>Issuer phone number shown in the footer.</summary>
    public string? Phone { get; init; }

    /// <summary>Issuer email address shown in the footer.</summary>
    public string? Email { get; init; }

    /// <summary>Issuer street address shown in the footer.</summary>
    public string? Address { get; init; }
}
