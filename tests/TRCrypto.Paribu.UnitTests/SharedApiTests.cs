using CryptoExchange.Net.Objects;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Paribu.Clients;
using Xunit;

namespace TRCrypto.Paribu.UnitTests;

/// <summary>Borsadan bagimsiz yuzeyi dogrular. Ag erisimi yapmaz.</summary>
public class SharedApiTests
{
    private static readonly SharedSymbol _btcTry = new(TradingMode.Spot, "BTC", "TRY");

    private static ParibuRestClient CreateClient() => new(options => options.RateLimiterEnabled = false);

    [Fact]
    public void SharedClient_ve_SharedApi_uyelerine_dogrudan_erisilebilir()
    {
        // Derlendigi surece V1 ve V2 arayuzleri birlestirilmemistir (docs/MIMARI.md).
        var client = CreateClient();

        Func<GetOrderBookRequest, CancellationToken, Task<HttpResult<SharedOrderBook>>> v1
            = client.SpotApi.SharedClient.GetOrderBookAsync;
        Func<GetOrderBookRequest, CancellationToken, Task<HttpResult<SharedOrderBook>>> v2
            = client.SpotApi.SharedApi.GetOrderBookAsync;

        Assert.NotNull(v1);
        Assert.NotNull(v2);
        Assert.Same(
            client.SpotApi.SharedClient.GetOrderBookOptions,
            client.SpotApi.SharedApi.GetOrderBookOptions);
    }

    [Fact]
    public void Yetenek_listesi_uygulanan_arayuzlerle_birebir_ortusur()
        => CapabilityAssert.MatchesImplementedInterfaces(
            CreateClient().SpotApi.SharedClient, SharedTransport.Rest);

    [Fact]
    public void Dogrulanmamis_arayuzler_bildirilmez()
    {
        var rest = CreateClient().SpotApi.SharedClient;

        Assert.False(rest is IBalanceRestClient);
        Assert.False(rest is ISpotOrderRestClient);

        // Borsa mum ucu sunmaz.
        Assert.False(rest is IKlineRestClient);
    }

    [Theory]
    [InlineData("BTC", "TRY", "btc_tl")]
    [InlineData("BTC", "TL", "btc_tl")]
    [InlineData("eth", "usdt", "eth_usdt")]
    [InlineData("USDT", "TRY", "usdt_tl")]
    public void SharedSymbol_native_sembole_cevrilir(string baseAsset, string quoteAsset, string expected)
    {
        var symbol = new SharedSymbol(TradingMode.Spot, baseAsset, quoteAsset);

        Assert.Equal(expected, symbol.GetSymbol(CreateClient().SpotApi.FormatSymbol));
    }

    [Fact]
    public async Task Ortak_sembol_borsaya_tl_olarak_gider()
    {
        var (client, http) = StubHttp.FromFixture("orderbook.json");

        var result = await client.SpotApi.SharedClient.GetOrderBookAsync(
            new GetOrderBookRequest(_btcTry, 3), CancellationToken.None);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains("market=btc_tl", http.Parameters);
        Assert.Equal(3, result.Data.Bids.Length);
    }

    [Fact]
    public async Task Pariteler_TRY_olarak_bildirilir()
    {
        // Borsa lirayi "tl" yazar. Cevrilmezse BTC/TRY arayan borsadan bagimsiz kod bu
        // pariteyi bulamaz ve Paribu'yu hatasiz disarida birakir.
        var (client, _) = StubHttp.FromFixture("config-markets.json");
        var shared = (ISpotSymbolRestClient)client.SpotApi.SharedClient;

        var result = await shared.GetSpotSymbolsAsync(new GetSymbolsRequest());

        Assert.True(result.Success, result.Error?.ToString());
        var symbol = result.Data.Single(x => x.Name == "btc_tl");
        Assert.Equal("BTC", symbol.BaseAsset);
        Assert.Equal("TRY", symbol.QuoteAsset);
        Assert.False(result.Data.Single(x => x.Name == "agix_tl").Trading);

        Assert.True((await shared.SupportsSpotSymbolAsync(_btcTry)).Data);
        Assert.True((await shared.SupportsSpotSymbolAsync(new SharedSymbol(TradingMode.Spot, "BTC", "TL"))).Data);
    }

    [Fact]
    public async Task Degisim_orani_yuzde_olarak_aktarilir()
    {
        var (client, _) = StubHttp.FromFixture("ticker.json");
        var shared = (ISpotTickerRestClient)client.SpotApi.SharedClient;

        var result = await shared.GetSpotTickerAsync(new GetTickerRequest(_btcTry), CancellationToken.None);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(-1.19m, result.Data.ChangePercentage);
        Assert.Equal(2420000m, result.Data.LastPrice);
    }

    [Fact]
    public async Task Islemler_ortak_modele_cevrilir()
    {
        var (client, http) = StubHttp.FromFixture("trades.json");
        var shared = (IRecentTradeRestClient)client.SpotApi.SharedClient;

        var result = await shared.GetRecentTradesAsync(new GetRecentTradesRequest(_btcTry), CancellationToken.None);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains("limit=20", http.Parameters);
        Assert.Equal(SharedOrderSide.Buy, result.Data[0].Side);
    }

    [Fact]
    public async Task Sinir_ustu_istek_aga_cikmadan_reddedilir()
    {
        var (client, http) = StubHttp.FromFixture("orderbook.json");
        IGetOrderBookRest shared = client.SpotApi.SharedApi;

        var result = await shared.GetOrderBookAsync(new GetOrderBookRequest(_btcTry, 500), CancellationToken.None);

        Assert.False(result.Success);
        Assert.Contains("Max limit", result.Error!.Message, StringComparison.Ordinal);
        Assert.Null(http.Uri);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(500)]
    public void Bildirilen_derinlik_istisna_firlatmaz(int requested)
    {
        // BtcTurk'te bos derinlik listesi GetSupportedDepth'i istisnaya dusuruyordu (D-53).
        var options = ((IOrderBookRestClient)CreateClient().SpotApi.SharedClient).GetOrderBookOptions;

        Assert.Equal(Math.Min(requested, 100), options.GetSupportedDepth(requested));
    }
}
