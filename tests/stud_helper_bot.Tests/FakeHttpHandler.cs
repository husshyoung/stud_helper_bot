using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace stud_helper_bot.Tests;

public sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

    public HttpRequestMessage? LastRequest { get; private set; }
    public string? LastRequestBody { get; private set; }

    public FakeHttpHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _responder = responder;
    }

    public FakeHttpHandler(HttpStatusCode statusCode, string responseContent, string mediaType = "application/json")
        : this((_, _) =>
        {
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, mediaType)
            };
            return Task.FromResult(response);
        })
    {
    }

    public FakeHttpHandler(HttpStatusCode statusCode, object payload)
        : this((_, _) =>
        {
            var response = new HttpResponseMessage(statusCode)
            {
                Content = JsonContent.Create(payload)
            };
            return Task.FromResult(response);
        })
    {
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        LastRequest = request;
        if (request.Content is not null)
        {
            LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
        }

        return await _responder(request, cancellationToken);
    }
}