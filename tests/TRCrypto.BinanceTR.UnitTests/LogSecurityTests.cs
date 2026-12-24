using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TRCrypto.BinanceTR.Clients;
using TRCrypto.BinanceTR.Objects.Options;
using Xunit;

namespace TRCrypto.BinanceTR.UnitTests;

/// <summary>Kimlik bilgisinin hicbir gunluk duzeyinde gorunmedigini dogrular.</summary>
/// <remarks>
/// CryptoExchange.Net varsayilan olarak giden istegin basliklarini ve sorgusunu Debug
/// duzeyinde yazar; anahtar ve imza orada tasinir. Test en ayrintili duzeyi yakalar.
/// </remarks>
public class LogSecurityTests
{
    private const string ApiKey = "FAKE-API-KEY-GUNLUKTE-GORUNMEMELI";
    private const string ApiSecret = "RkFLRS1TRUNSRVQtRkFLRS1TRUNSRVQ=";

    [Fact]
    public async Task Imzali_istegin_kimlik_bilgisi_gunluge_yazilmaz()
    {
        using var log = new CapturingLoggerFactory();
        using var http = new SignatureCapturingHandler();
        using var client = Create(http, log);

        await client.SpotApi.Account.GetAccountAsync();

        // Istek gercekten imzalanmis ve gunluge dusmus olmali; yoksa test bosuna gecer.
        Assert.False(string.IsNullOrEmpty(http.Signature));
        Assert.Contains("[Req ", log.Text, StringComparison.Ordinal);

        Assert.DoesNotContain(http.Signature, log.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(ApiKey, log.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(ApiSecret, log.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Hassas_gunluk_varsayilan_olarak_kapali_ve_acilabilir()
    {
        Assert.False(new BinanceTRRestOptions().LogSensitiveData);
        Assert.False(new BinanceTRSocketOptions().LogSensitiveData);
        Assert.False(new BinanceTROptions().Rest.LogSensitiveData);
        Assert.False(new BinanceTROptions().Socket.LogSensitiveData);

        var target = new BinanceTRRestOptions();
        new BinanceTRRestOptions { LogSensitiveData = true }.Set(target);
        Assert.True(target.LogSensitiveData);
    }

    [Fact]
    public async Task Dinleme_tokeni_akis_gunlugune_yazilmaz()
    {
        const string token = "FAKE-DINLEME-TOKENI-GUNLUKTE-GORUNMEMELI";
        using var log = new CapturingLoggerFactory();
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        using var server = new HttpListener();
        server.Prefixes.Add($"http://127.0.0.1:{port}/");
        server.Start();
        var received = ReceiveFirstMessageAsync(server);

        var address = $"ws://127.0.0.1:{port}";
        using var client = new BinanceTRSocketClient(Options.Create(new BinanceTRSocketOptions
        {
            Environment = BinanceTREnvironment.CreateCustom("test", "http://127.0.0.1", address, address),
            ApiCredentials = new BinanceTRCredentials(ApiKey, ApiSecret)
        }), log);

        var result = await client.UserApi.SubscribeToAccountUpdatesAsync(token, _ => { });

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains(token, await received, StringComparison.Ordinal);
        Assert.DoesNotContain(token, log.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(ApiKey, log.Text, StringComparison.Ordinal);
    }

    /// <summary>Tek baglanti kabul eden, abonelik istegini onaylayan yerel sunucu.</summary>
    private static async Task<string> ReceiveFirstMessageAsync(HttpListener server)
    {
        var context = await server.GetContextAsync();
        var socket = (await context.AcceptWebSocketAsync(null)).WebSocket;
        var buffer = new byte[4096];
        var read = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        await socket.SendAsync(
            new ArraySegment<byte>(Encoding.UTF8.GetBytes("""{"subscriptionId":1,"expirationTime":1798071086617}""")),
            WebSocketMessageType.Text, true, CancellationToken.None);
        return Encoding.UTF8.GetString(buffer, 0, read.Count);
    }

    private static BinanceTRRestClient Create(HttpMessageHandler http, ILoggerFactory log)
        => new(new HttpClient(http), log, Options.Create(new BinanceTRRestOptions
        {
            RateLimiterEnabled = false,
            AutoTimestamp = false,
            ApiCredentials = new BinanceTRCredentials(ApiKey, ApiSecret)
        }));

    private sealed class SignatureCapturingHandler : HttpMessageHandler
    {
        public string? Signature { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Signature = request.RequestUri!.Query.TrimStart('?').Split('&')
                .Single(x => x.StartsWith("signature=", StringComparison.Ordinal))["signature=".Length..];
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class CapturingLoggerFactory : ILoggerFactory, ILogger
    {
        private readonly ConcurrentQueue<string> _lines = new();

        public string Text => string.Join("\n", _lines);

        public ILogger CreateLogger(string categoryName) => this;

        public void AddProvider(ILoggerProvider provider) { }

        public void Dispose() { }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => _lines.Enqueue(formatter(state, exception) + exception);
    }
}
