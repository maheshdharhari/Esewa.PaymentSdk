namespace Esewa.PaymentSdk.Tests.Integration;

public class MockHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;
    public List<HttpRequestMessage> RecordedRequests { get; } = new();

    public MockHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
    {
        _responseFactory = responseFactory ?? throw new ArgumentNullException(nameof(responseFactory));
    }

    public MockHttpMessageHandler(HttpResponseMessage response)
    {
        _responseFactory = _ => response;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RecordedRequests.Add(request);
        var response = _responseFactory(request);
        return Task.FromResult(response);
    }
}
