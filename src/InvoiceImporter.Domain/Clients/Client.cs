using InvoiceImporter.Domain.ValueObjects;

namespace InvoiceImporter.Domain.Clients;

public sealed class Client : AuditableEntity
{
    private Client() { } // EF Core

    public Client(string taxId, string name, string taxRegime, string postalCode)
    {
        TaxId = taxId;
        Name = name;
        TaxRegime = taxRegime;
        PostalCode = postalCode;
    }

    public string TaxId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string TaxRegime { get; private set; } = string.Empty;
    public string PostalCode { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public Address? Address { get; private set; }

    public void UpdateFromXml(string name, string taxRegime, string postalCode)
    {
        Name = name;
        TaxRegime = taxRegime;
        PostalCode = postalCode;
    }

    public void UpdateContactInfo(string? email, string? phone, Address? address)
    {
        Email = email;
        Phone = phone;
        Address = address;
    }
}
