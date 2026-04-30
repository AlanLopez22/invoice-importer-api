using FluentAssertions;
using InvoiceImporter.Domain.Clients;
using InvoiceImporter.Features.Clients.UpdateContact;
using InvoiceImporter.SharedKernel.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace InvoiceImporter.Tests.Clients;

public class UpdateClientContactHandlerTests
{
    private static InvoiceImporter.Data.ApplicationDbContext BuildDb(params Client[] clients)
    {
        var options = new DbContextOptionsBuilder<InvoiceImporter.Data.ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new InvoiceImporter.Data.ApplicationDbContext(options);
        db.Clients.AddRange(clients);
        db.SaveChanges();
        return db;
    }

    private static Client MakeClient() =>
        new("AASL851020DF2", "LUIS ENRIQUE ARAIZA", "621", "85170");

    [Fact]
    public async Task Handle_WhenClientNotFound_ShouldReturnNotFound()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();

        var result = await new UpdateClientContactHandler(db, NullLogger<UpdateClientContactHandler>.Instance).Handle(
            new UpdateClientContactCommand(Guid.NewGuid(), null, null, null), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_WithEmailAndPhone_ShouldUpdateContactInfo()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = MakeClient();
        using var db = BuildDb(client);

        var result = await new UpdateClientContactHandler(db, NullLogger<UpdateClientContactHandler>.Instance).Handle(
            new UpdateClientContactCommand(client.Id, "test@example.com", "6221234567", null), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Email.Should().Be("test@example.com");
        result.Value.Phone.Should().Be("6221234567");
    }

    [Fact]
    public async Task Handle_WithAddress_ShouldIncludeAddressInResponse()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = MakeClient();
        using var db = BuildDb(client);

        var address = new UpdateAddressRequest(
            Street: "Calle Principal",
            ExteriorNumber: "123",
            InteriorNumber: null,
            Neighborhood: "Centro",
            City: "Obregon",
            State: "Sonora");

        var result = await new UpdateClientContactHandler(db, NullLogger<UpdateClientContactHandler>.Instance).Handle(
            new UpdateClientContactCommand(client.Id, null, null, address), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Address.Should().NotBeNull();
        result.Value.Address!.Street.Should().Be("Calle Principal");
        result.Value.Address.City.Should().Be("Obregon");
    }

    [Fact]
    public async Task Handle_WithNullAddress_ShouldNotSetAddress()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = MakeClient();
        using var db = BuildDb(client);

        var result = await new UpdateClientContactHandler(db, NullLogger<UpdateClientContactHandler>.Instance).Handle(
            new UpdateClientContactCommand(client.Id, "x@y.com", null, null), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Address.Should().BeNull();
    }
}
