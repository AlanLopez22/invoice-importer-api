using System.Security.Claims;
using System.Security.Principal;
using FluentAssertions;
using InvoiceImporter.SharedKernel.Common;
using InvoiceImporter.SharedKernel.Extensions;

namespace InvoiceImporter.Tests.SharedKernel;

public class PrincipalExtensionsTests
{
    private static ClaimsPrincipal CreatePrincipal(params Claim[] claims)
    {
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public void GetSubjectId_WithValidClaim_ShouldReturnValue()
    {
        var principal = CreatePrincipal(
            new Claim(ClaimTypes.NameIdentifier, "user-123"));

        var result = principal.GetSubjectId();

        result.Should().Be("user-123");
    }

    [Fact]
    public void GetSubjectId_WithNullPrincipal_ShouldThrow()
    {
        IPrincipal principal = null!;

        var act = () => principal.GetSubjectId();

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void GetSubjectId_WithMissingClaim_ShouldThrowInvalidOperation()
    {
        var principal = CreatePrincipal();

        var act = () => principal.GetSubjectId();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*sub claim*");
    }

    [Fact]
    public void GetSubjectId_WithIdentityMissingSubClaim_ShouldThrowInvalidOperation()
    {
        // GenericIdentity inherits from ClaimsIdentity in .NET Core,
        // so it passes the type check but has no NameIdentifier claim
        var identity = new GenericIdentity("user");
        var principal = new GenericPrincipal(identity, null);

        var act = () => principal.GetSubjectId();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*sub claim*");
    }

    [Fact]
    public void GetDisplayName_WithNameOnIdentity_ShouldReturnName()
    {
        var principal = CreatePrincipal(
            new Claim(ClaimTypes.Name, "John Doe"));

        var result = principal.GetDisplayName();

        result.Should().Be("John Doe");
    }

    [Fact]
    public void GetDisplayName_WithNoName_ShouldReturnEmpty()
    {
        var principal = CreatePrincipal();

        var result = principal.GetDisplayName();

        result.Should().BeEmpty();
    }

    [Fact]
    public void GetDisplayName_WithNullPrincipal_ShouldThrow()
    {
        ClaimsPrincipal principal = null!;

        var act = () => principal.GetDisplayName();

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void GetTenant_WithTenantClaim_ShouldReturnValue()
    {
        var principal = CreatePrincipal(
            new Claim(ApplicationClaimTypes.TenantId, "tenant-abc"));

        var result = principal.GetTenant();

        result.Should().Be("tenant-abc");
    }

    [Fact]
    public void GetTenant_WithNoTenantClaim_ShouldReturnEmpty()
    {
        var principal = CreatePrincipal();

        var result = principal.GetTenant();

        result.Should().BeEmpty();
    }

    [Fact]
    public void GetPermissions_WithMultiplePermissions_ShouldReturnAll()
    {
        var principal = CreatePrincipal(
            new Claim(ApplicationClaimTypes.Permissions, "read"),
            new Claim(ApplicationClaimTypes.Permissions, "write"),
            new Claim(ApplicationClaimTypes.Permissions, "delete"));

        var result = principal.GetPermissions();

        result.Should().BeEquivalentTo(["read", "write", "delete"]);
    }

    [Fact]
    public void GetPermissions_WithNoPermissions_ShouldReturnEmpty()
    {
        var principal = CreatePrincipal();

        var result = principal.GetPermissions();

        result.Should().BeEmpty();
    }

    [Fact]
    public void IsAuthenticated_WithAuthenticatedIdentity_ShouldReturnTrue()
    {
        var principal = CreatePrincipal(
            new Claim(ClaimTypes.NameIdentifier, "user-123"));

        var result = principal.IsAuthenticated();

        result.Should().BeTrue();
    }

    [Fact]
    public void IsAuthenticated_WithUnauthenticatedIdentity_ShouldReturnFalse()
    {
        var identity = new ClaimsIdentity(); // no auth type = unauthenticated
        var principal = new ClaimsPrincipal(identity);

        var result = principal.IsAuthenticated();

        result.Should().BeFalse();
    }

    [Fact]
    public void IsAuthenticated_WithNullPrincipal_ShouldThrow()
    {
        IPrincipal principal = null!;

        var act = () => principal.IsAuthenticated();

        act.Should().Throw<ArgumentNullException>();
    }
}
