using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using InvoiceImporter.Notification;
using InvoiceImporter.SharedKernel.Common.Settings;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace InvoiceImporter.Tests.Notification;

internal sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public HttpRequestMessage? LastRequest { get; private set; }
    public string? LastRequestBody { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastRequestBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        return respond(request);
    }
}

public class EmailSenderTests
{
    private static IOptions<ResendSettings> BuildOptions() => Options.Create(new ResendSettings
    {
        ApiKey = "re_test_key",
        FromEmail = "facturas.afinacionesobregon@sonorahub.me",
        FromDisplay = "AFINACIONES DE OBREGON",
    });

    private static (EmailSender sender, StubHttpMessageHandler handler, HttpClient httpClient) BuildSender(
        Func<HttpRequestMessage, HttpResponseMessage>? respond = null)
    {
        var handler = new StubHttpMessageHandler(respond ?? (_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"id":"49a3999c-0ce1-4ea6-ab68-afcd6dc2e794"}""", Encoding.UTF8, "application/json"),
        }));

        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.resend.com/") };
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "re_test_key");
        return (new EmailSender(httpClient, BuildOptions()), handler, httpClient);
    }

    [Fact]
    public async Task SendAsync_ShouldPostToEmailsEndpointWithBearerAuth()
    {
        var ct = TestContext.Current.CancellationToken;
        var (sender, handler, httpClient) = BuildSender();
        using var httpClientDisposable = httpClient;

        await sender.SendAsync("client@example.com", "Subject", "<p>Body</p>", cancellationToken: ct);

        handler.LastRequest.Should().NotBeNull();
        handler.LastRequest!.Method.Should().Be(HttpMethod.Post);
        handler.LastRequest.RequestUri.Should().Be(new Uri("https://api.resend.com/emails"));
        handler.LastRequest.Headers.Authorization.Should().NotBeNull();
        handler.LastRequest.Headers.Authorization!.Scheme.Should().Be("Bearer");
        handler.LastRequest.Headers.Authorization.Parameter.Should().Be("re_test_key");
    }

    [Fact]
    public async Task SendAsync_ShouldSendFromAndToAndSubjectAndHtmlBody()
    {
        var ct = TestContext.Current.CancellationToken;
        var (sender, handler, httpClient) = BuildSender();
        using var httpClientDisposable = httpClient;

        await sender.SendAsync("client@example.com", "Comprobante Fiscal", "<p>Hola</p>", isBodyHtml: true, cancellationToken: ct);

        using var doc = JsonDocument.Parse(handler.LastRequestBody!);
        var root = doc.RootElement;

        root.GetProperty("from").GetString().Should().Be("AFINACIONES DE OBREGON <facturas.afinacionesobregon@sonorahub.me>");
        root.GetProperty("to")[0].GetString().Should().Be("client@example.com");
        root.GetProperty("subject").GetString().Should().Be("Comprobante Fiscal");
        root.GetProperty("html").GetString().Should().Be("<p>Hola</p>");
        root.TryGetProperty("text", out var textProp).Should().BeTrue();
        textProp.ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task SendAsync_WithPlainTextBody_ShouldSendTextInsteadOfHtml()
    {
        var ct = TestContext.Current.CancellationToken;
        var (sender, handler, httpClient) = BuildSender();
        using var httpClientDisposable = httpClient;

        await sender.SendAsync("client@example.com", "Subject", "plain body", isBodyHtml: false, cancellationToken: ct);

        using var doc = JsonDocument.Parse(handler.LastRequestBody!);
        var root = doc.RootElement;

        root.GetProperty("text").GetString().Should().Be("plain body");
        root.TryGetProperty("html", out var htmlProp).Should().BeTrue();
        htmlProp.ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task SendAsync_WithAttachments_ShouldBase64EncodeContent()
    {
        var ct = TestContext.Current.CancellationToken;
        var (sender, handler, httpClient) = BuildSender();
        using var httpClientDisposable = httpClient;

        using var stream = new MemoryStream([0x01, 0x02, 0x03]);
        var attachments = new[] { new EmailAttachment("invoice.pdf", stream, "application/pdf") };

        await sender.SendAsync("client@example.com", "Subject", "body", attachments: attachments, cancellationToken: ct);

        using var doc = JsonDocument.Parse(handler.LastRequestBody!);
        var attachment = doc.RootElement.GetProperty("attachments")[0];

        attachment.GetProperty("filename").GetString().Should().Be("invoice.pdf");
        attachment.GetProperty("contentType").GetString().Should().Be("application/pdf");
        attachment.GetProperty("content").GetString().Should().Be(Convert.ToBase64String([0x01, 0x02, 0x03]));
    }

    [Fact]
    public async Task SendAsync_WhenResendReturnsError_ShouldThrowInvalidOperationException()
    {
        var ct = TestContext.Current.CancellationToken;
        var (sender, _, httpClient) = BuildSender(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("""{"message":"Invalid API key"}""", Encoding.UTF8, "application/json"),
        });
        using var httpClientDisposable = httpClient;

        var act = async () => await sender.SendAsync("client@example.com", "Subject", "body", cancellationToken: ct);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*401*Invalid API key*");
    }
}
