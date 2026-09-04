using System.Security.Claims;
using FluentAssertions;
using InvoiceImporter.Data.Interceptors;
using InvoiceImporter.Domain.Clients;
using InvoiceImporter.SharedKernel.Common.Identity;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Xunit;

namespace InvoiceImporter.Tests.Data;

file sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}

public class AuditableEntityInterceptorTests
{
    private static IUserIdentity MakeUser(string? subjectId = null)
    {
        var identity = subjectId is not null
            ? new ClaimsIdentity([new Claim(System.Security.Claims.ClaimTypes.NameIdentifier, subjectId)])
            : new ClaimsIdentity(); // no sub claim → invalid

        var user = Substitute.For<IUserIdentity>();
        user.GetIdentity().Returns(identity);
        return user;
    }

    private static InvoiceImporter.Data.ApplicationDbContext BuildDb(IUserIdentity user, TimeProvider? timeProvider = null)
    {
        timeProvider ??= TimeProvider.System;
        var interceptor = new AuditableEntityInterceptor(user, timeProvider);

        var options = new DbContextOptionsBuilder<InvoiceImporter.Data.ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;

        return new InvoiceImporter.Data.ApplicationDbContext(options);
    }

    [Fact]
    public async Task SavingChanges_WhenEntityAdded_ShouldSetCreatedByAndCreatedOn()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();
        var fakeTime = new FixedTimeProvider(new DateTimeOffset(2024, 5, 9, 8, 0, 0, TimeSpan.Zero));

        using var db = BuildDb(MakeUser(userId.ToString()), fakeTime);
        var client = new Client("RFC001", "Test Client", "621", "85000");
        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);

        client.CreatedBy.Should().Be(userId);
        client.CreatedOn.Should().Be(fakeTime.GetUtcNow());
    }

    [Fact]
    public async Task SavingChanges_WhenEntityModified_ShouldSetUpdatedByAndUpdatedOn()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();
        var fakeTime = new FixedTimeProvider(new DateTimeOffset(2024, 5, 9, 8, 0, 0, TimeSpan.Zero));

        using var db = BuildDb(MakeUser(userId.ToString()), fakeTime);
        var client = new Client("RFC002", "Test Client", "621", "85000");
        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);

        client.UpdateContactInfo("x@y.com", null, null);
        await db.SaveChangesAsync(ct);

        client.UpdatedBy.Should().Be(userId);
        client.UpdatedOn.Should().Be(fakeTime.GetUtcNow());
    }

    [Fact]
    public async Task SavingChanges_WhenUserIdIsNotValidGuid_ShouldDeriveDeterministicGuidFromSubject()
    {
        var ct = TestContext.Current.CancellationToken;
        const string subjectId = "auth0|507f1f77bcf86cd799439011";

        using var db1 = BuildDb(MakeUser(subjectId));
        var client1 = new Client("RFC003", "Test Client", "621", "85000");
        db1.Clients.Add(client1);
        await db1.SaveChangesAsync(ct);

        using var db2 = BuildDb(MakeUser(subjectId));
        var client2 = new Client("RFC005", "Test Client", "621", "85000");
        db2.Clients.Add(client2);
        await db2.SaveChangesAsync(ct);

        client1.CreatedBy.Should().NotBe(Guid.Empty);
        client1.CreatedBy.Should().Be(client2.CreatedBy);
    }

    [Fact]
    public async Task SavingChanges_WhenIdentityHasNoSubClaim_ShouldThrow()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb(MakeUser(subjectId: null));
        var client = new Client("RFC004", "Test Client", "621", "85000");
        db.Clients.Add(client);

        // GetSubjectId() throws InvalidOperationException when NameIdentifier claim is absent
        var act = async () => await db.SaveChangesAsync(ct);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*sub claim is missing*");
    }
}
