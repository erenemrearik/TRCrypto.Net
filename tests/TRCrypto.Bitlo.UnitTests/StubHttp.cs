using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using TRCrypto.Bitlo.Clients;
using TRCrypto.Bitlo.Objects.Options;

namespace TRCrypto.Bitlo.UnitTests;

/// <summary>Istegi aga cikarmadan kaydeder ve sabit bir yanit dondurur.</summary>
internal sealed class StubHttp(string response, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
{
    public Uri? Uri { get; private set; }

    public string? UserAgent { get; private set; }

    public string[] Parameters => Uri?.Query.TrimStart('?').Split('&') ?? [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri = request.RequestUri;
        UserAgent = request.Headers.UserAgent.ToString();
        return Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(response, Encoding.UTF8, "application/json")
        });
    }

    public static (BitloRestClient Client, StubHttp Http) Create(
        string response, HttpStatusCode status = HttpStatusCode.OK)
    {
        var http = new StubHttp(response, status);
        var options = new BitloRestOptions { RateLimiterEnabled = false };
        return (new BitloRestClient(new HttpClient(http), null, Options.Create(options)), http);
    }

    public static (BitloRestClient Client, StubHttp Http) FromFixture(string name)
        => Create(FixtureLoader.Load(name));
}
