using System.Net;
using System.Text;
using CryptoExchange.Net.SharedApis;
using Microsoft.Extensions.Options;
using TRCrypto.BinanceTR.Clients;
using TRCrypto.BinanceTR.Enums;
using TRCrypto.BinanceTR.Objects.Options;
using Xunit;

namespace TRCrypto.BinanceTR.UnitTests;

/// <summary>
/// Emir ve islem listesi isteklerinin hangi parametrelerle gonderildigini dogrular.
/// </summary>
/// <remarks>
/// Bu uctaki <c>type</c> emir turu degil listenin kapsamidir: 1 acik, 2 gecmis, -1 tumu.
/// Gonderilmezse borsa hata vermeden gecmis emirleri disarida birakir (D-54). Yanit
/// cozumleme testleri bunu goremez; istegin kendisine bakmak gerekir.
/// </remarks>
public class OrderQueryRequestTests
{
    private static readonly SharedSymbol _symbol = new(TradingMode.Spot, "BTC", "TRY");

    [Fact]
    public async Task Paylasilan_kapali_emirler_gecmis_kapsamini_ister()
    {
        var (client, handler) = Create("orders.json");
        var orders = (ISpotOrderRestClient)client.SpotApi.SharedClient;

        var result = await orders.GetClosedSpotOrdersAsync(new GetClosedOrdersRequest(_symbol));

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains("type=2", handler.Parameters);
    }

    [Fact]
    public async Task Paylasilan_acik_emirler_acik_kapsamini_ister()
    {
        var (client, handler) = Create("orders.json");
        var orders = (ISpotOrderRestClient)client.SpotApi.SharedClient;

        var result = await orders.GetOpenSpotOrdersAsync(new GetOpenOrdersRequest(_symbol));

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains("type=1", handler.Parameters);
    }

    [Fact]
    public async Task Kapsam_verilmezse_tum_emirler_istenir()
    {
        var (client, handler) = Create("orders.json");

        await client.SpotApi.Trading.GetOrdersAsync("BTC_TRY");

        Assert.Contains("type=-1", handler.Parameters);
    }

    [Theory]
    [InlineData(QueryDirection.Ascending, "direct=prev")]
    [InlineData(QueryDirection.Descending, "direct=next")]
    public async Task Arama_yonu_fromId_ile_birlikte_gonderilir(QueryDirection direction, string expected)
    {
        var (client, handler) = Create("orders.json");
        await client.SpotApi.Trading.GetOrdersAsync("BTC_TRY", fromId: 42, direction: direction);
        Assert.Contains("fromId=42", handler.Parameters);
        Assert.Contains(expected, handler.Parameters);

        (client, handler) = Create("user-trades.json");
        await client.SpotApi.Trading.GetUserTradesAsync("BTC_TRY", fromId: 42, direction: direction);
        Assert.Contains("fromId=42", handler.Parameters);
        Assert.Contains(expected, handler.Parameters);
    }

    [Fact]
    public async Task Yon_verilmeden_fromId_aga_cikmadan_reddedilir()
    {
        // Borsa bu istegi 1109 (Incorrect Query Direction) ile reddeder.
        var (client, handler) = Create("orders.json");

        await Assert.ThrowsAsync<ArgumentException>(
            () => client.SpotApi.Trading.GetOrdersAsync("BTC_TRY", fromId: 42));
        await Assert.ThrowsAsync<ArgumentException>(
            () => client.SpotApi.Trading.GetUserTradesAsync("BTC_TRY", fromId: 42));

        Assert.Empty(handler.Parameters);
    }

    private static (BinanceTRRestClient Client, RecordingHandler Handler) Create(string fixture)
    {
        var handler = new RecordingHandler(FixtureLoader.Load(fixture));
        var options = new BinanceTRRestOptions
        {
            RateLimiterEnabled = false,
            // Sahte kimlik bilgisi; hicbir hesaba ait degildir.
            ApiCredentials = new BinanceTRCredentials("test-key", "test-secret")
        };
        return (new BinanceTRRestClient(new HttpClient(handler), null, Options.Create(options)), handler);
    }

    /// <summary>Istegi aga cikarmadan kaydeder ve sabit yaniti dondurur.</summary>
    private sealed class RecordingHandler(string response) : HttpMessageHandler
    {
        public string[] Parameters { get; private set; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Parameters = request.RequestUri!.Query.TrimStart('?').Split('&');
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response, Encoding.UTF8, "application/json")
            });
        }
    }
}
