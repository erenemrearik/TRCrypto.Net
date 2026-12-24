using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TRCrypto.BtcTurk.Clients;
using TRCrypto.BtcTurk.Objects.Options;
using Xunit;

namespace TRCrypto.BtcTurk.UnitTests;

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

        await client.SpotApi.Account.GetBalancesAsync();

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
        Assert.False(new BtcTurkRestOptions().LogSensitiveData);
        Assert.False(new BtcTurkSocketOptions().LogSensitiveData);
        Assert.False(new BtcTurkOptions().Rest.LogSensitiveData);
        Assert.False(new BtcTurkOptions().Socket.LogSensitiveData);

        var target = new BtcTurkRestOptions();
        new BtcTurkRestOptions { LogSensitiveData = true }.Set(target);
        Assert.True(target.LogSensitiveData);
    }

    private static BtcTurkRestClient Create(HttpMessageHandler http, ILoggerFactory log)
        => new(new HttpClient(http), log, Options.Create(new BtcTurkRestOptions
        {
            RateLimiterEnabled = false,
            AutoTimestamp = false,
            ApiCredentials = new BtcTurkCredentials(ApiKey, ApiSecret)
        }));

    private sealed class SignatureCapturingHandler : HttpMessageHandler
    {
        public string? Signature { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Signature = request.Headers.GetValues("X-Signature").Single();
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
