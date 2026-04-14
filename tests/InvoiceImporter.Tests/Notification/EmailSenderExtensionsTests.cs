using FluentAssertions;
using InvoiceImporter.Notification;
using NSubstitute;

namespace InvoiceImporter.Tests.Notification;

public class EmailSenderExtensionsTests
{
    private readonly IEmailSender _sender = Substitute.For<IEmailSender>();

    [Fact]
    public async Task SendAsync_WhenEmailSenderIsNull_ShouldThrowArgumentNullException()
    {
        IEmailSender nullSender = null!;

        var act = () => EmailSenderExtensions.SendAsync(nullSender, "to@x.com", "subject", "body");

        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("emailSender");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendAsync_WhenToIsNullOrWhitespace_ShouldThrowArgumentException(string to)
    {
        var act = () => EmailSenderExtensions.SendAsync(_sender, to, "subject", "body");

        await act.Should().ThrowAsync<ArgumentException>()
            .WithParameterName("to");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendAsync_WhenSubjectIsNullOrWhitespace_ShouldThrowArgumentException(string subject)
    {
        var act = () => EmailSenderExtensions.SendAsync(_sender, "to@x.com", subject, "body");

        await act.Should().ThrowAsync<ArgumentException>()
            .WithParameterName("subject");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendAsync_WhenBodyIsNullOrWhitespace_ShouldThrowArgumentException(string body)
    {
        var act = () => EmailSenderExtensions.SendAsync(_sender, "to@x.com", "subject", body);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithParameterName("body");
    }

    [Fact]
    public async Task SendAsync_WithValidArguments_ShouldDelegateToSender()
    {
        var ct = TestContext.Current.CancellationToken;
        _sender.SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<bool>(), Arg.Any<IEnumerable<EmailAttachment>?>(), ct)
            .Returns(Task.CompletedTask);

        await EmailSenderExtensions.SendAsync(_sender, "to@x.com", "subject", "body",
            cancellationToken: ct);

        await _sender.Received(1).SendAsync("to@x.com", "subject", "body",
            true, null, ct);
    }
}
