namespace InvoiceImporter.Domain.ValueObjects;

public sealed class Address : ValueObject
{
    public string Street { get; private set; } = string.Empty;
    public string ExteriorNumber { get; private set; } = string.Empty;
    public string? InteriorNumber { get; private set; }
    public string Neighborhood { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string State { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;

    private Address() { } // EF Core

    public Address(
        string street,
        string exteriorNumber,
        string? interiorNumber,
        string neighborhood,
        string city,
        string state,
        string country = "Mexico")
    {
        Street = street;
        ExteriorNumber = exteriorNumber;
        InteriorNumber = interiorNumber;
        Neighborhood = neighborhood;
        City = city;
        State = state;
        Country = country;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Street;
        yield return ExteriorNumber;
        yield return InteriorNumber ?? string.Empty;
        yield return Neighborhood;
        yield return City;
        yield return State;
        yield return Country;
    }
}
