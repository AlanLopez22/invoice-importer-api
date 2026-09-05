using FluentAssertions;
using InvoiceImporter.SharedKernel.Common.Exceptions;
using InvoiceImporter.SharedKernel.Common.Settings;

namespace InvoiceImporter.Tests.SharedKernel;

public class AuthSettingsValidationTests
{
    [Fact]
    public void Validate_WithValidSettings_ShouldNotThrow()
    {
        var settings = new AuthSettings("https://tenant.auth0.com/", "api-identifier");

        var act = () => settings.Validate();

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WithEmptyAuthorityEndpoint_ShouldThrow()
    {
        var settings = new AuthSettings("", "api-identifier");

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*AuthorityEndpoint*");
    }

    [Fact]
    public void Validate_WithEmptyAudience_ShouldThrow()
    {
        var settings = new AuthSettings("https://tenant.auth0.com/", "");

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*Audience*");
    }

    [Fact]
    public void Validate_WithAllEmpty_ShouldReportAllErrors()
    {
        var settings = new AuthSettings("", "");

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*AuthorityEndpoint*")
            .WithMessage("*Audience*");
    }
}

public class ResendSettingsValidationTests
{
    private static ResendSettings CreateValid() => new()
    {
        ApiKey = "re_123456789",
        FromEmail = "test@example.com",
        FromDisplay = "Test",
    };

    [Fact]
    public void Validate_WithValidSettings_ShouldNotThrow()
    {
        var settings = CreateValid();

        var act = () => settings.Validate();

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WithEmptyApiKey_ShouldThrow()
    {
        var settings = CreateValid();
        settings.ApiKey = "";

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*ApiKey*");
    }

    [Fact]
    public void Validate_WithEmptyFromEmail_ShouldThrow()
    {
        var settings = CreateValid();
        settings.FromEmail = "";

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*FromEmail*");
    }

    [Fact]
    public void Validate_WithInvalidFromEmail_ShouldThrow()
    {
        var settings = CreateValid();
        settings.FromEmail = "not-an-email";

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*FromEmail*");
    }
}

public class CorsSettingsValidationTests
{
    [Fact]
    public void Validate_WithValidOrigins_ShouldNotThrow()
    {
        var settings = new CorsSettings(["https://example.com"]);

        var act = () => settings.Validate();

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WithEmptyArray_ShouldThrow()
    {
        var settings = new CorsSettings([]);

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*AllowedOrigins*");
    }

    [Fact]
    public void Validate_WithNull_ShouldThrow()
    {
        var settings = new CorsSettings(null!);

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*AllowedOrigins*");
    }
}

public class RateLimitingSettingsValidationTests
{
    [Fact]
    public void Validate_WithValidSettings_ShouldNotThrow()
    {
        var settings = new RateLimitingSettings(100, 60);

        var act = () => settings.Validate();

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WithZeroPermitLimit_ShouldThrow()
    {
        var settings = new RateLimitingSettings(0, 60);

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*PermitLimit*");
    }

    [Fact]
    public void Validate_WithZeroWindow_ShouldThrow()
    {
        var settings = new RateLimitingSettings(100, 0);

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*WindowInSeconds*");
    }

    [Fact]
    public void Validate_WithNegativeValues_ShouldReportBothErrors()
    {
        var settings = new RateLimitingSettings(-1, -1);

        var act = () => settings.Validate();

        act.Should().Throw<SettingsException>()
            .WithMessage("*PermitLimit*")
            .WithMessage("*WindowInSeconds*");
    }
}
