namespace InvoiceImporter.Features;

public interface IEndpointDefinition
{
    void Map(IEndpointRouteBuilder endpoints);
}
