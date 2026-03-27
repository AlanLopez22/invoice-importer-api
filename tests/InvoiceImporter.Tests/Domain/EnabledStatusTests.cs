using FluentAssertions;
using InvoiceImporter.Domain;
using InvoiceImporter.SharedKernel.Common;
using InvoiceImporter.SharedKernel.Extensions;

namespace InvoiceImporter.Tests.Domain;

public class EnabledStatusTests
{
    [Theory]
    [InlineData(EnabledStatus.Enabled, true)]
    [InlineData(EnabledStatus.Disabled, false)]
    [InlineData(EnabledStatus.Deleted, false)]
    public void ToBoolean_ShouldReturnExpectedValue(EnabledStatus status, bool expected)
    {
        status.ToBoolean().Should().Be(expected);
    }

    [Theory]
    [InlineData(true, EnabledStatus.Enabled)]
    [InlineData(false, EnabledStatus.Disabled)]
    public void ToEnabledStatus_ShouldReturnExpectedStatus(bool enabled, EnabledStatus expected)
    {
        enabled.ToEnabledStatus().Should().Be(expected);
    }

    [Theory]
    [InlineData(EnabledStatus.Enabled, LocalizationKeys.EnabledKey)]
    [InlineData(EnabledStatus.Disabled, LocalizationKeys.DisabledKey)]
    [InlineData(EnabledStatus.Deleted, LocalizationKeys.DeletedKey)]
    public void ToLocalizationKey_ShouldReturnExpectedKey(EnabledStatus status, string expectedKey)
    {
        status.ToLocalizationKey().Should().Be(expectedKey);
    }
}
