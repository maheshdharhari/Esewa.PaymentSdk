using System.Net;
using Esewa.PaymentSdk.Core;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Esewa.PaymentSdk.Tests.Unit;

public class EsewaLoggingDelegatingHandlerTests
{
    private class SimpleTestHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;
        public HttpRequestMessage? LastRequest { get; private set; }

        public SimpleTestHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        {
            _responseFactory = responseFactory;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(_responseFactory(request));
        }
    }

    [Fact]
    public async Task SendAsync_LogsAndPassesRequestSuccessfully()
    {
        var innerHandler = new SimpleTestHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var loggingHandler = new EsewaLoggingDelegatingHandler(NullLogger<EsewaLoggingDelegatingHandler>.Instance)
        {
            InnerHandler = innerHandler
        };

        using var client = new HttpClient(loggingHandler);
        var response = await client.GetAsync("https://example.com/api?secret_key=secret-value&total_amount=100");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        innerHandler.LastRequest.Should().NotBeNull();
        innerHandler.LastRequest!.RequestUri!.ToString().Should().Contain("secret_key=secret-value");
    }

    [Fact]
    public async Task SendAsync_WhenInnerHandlerThrows_PropagatesException()
    {
        var innerHandler = new SimpleTestHandler(_ => throw new HttpRequestException("Network failure"));
        var loggingHandler = new EsewaLoggingDelegatingHandler(NullLogger<EsewaLoggingDelegatingHandler>.Instance)
        {
            InnerHandler = innerHandler
        };

        using var client = new HttpClient(loggingHandler);
        var act = () => client.GetAsync("https://example.com/api");

        await act.Should().ThrowAsync<HttpRequestException>()
           .WithMessage("Network failure");
    }
}

