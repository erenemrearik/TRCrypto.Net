using CryptoExchange.Net.Objects;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Bitlo.Clients;
using Xunit;

namespace TRCrypto.Bitlo.UnitTests;

/// <summary>Borsadan bagimsiz yuzeyi dogrular. Ag erisimi yapmaz.</summary>
public class SharedApiTests
{
    private static readonly SharedSymbol _btcTry = new(TradingMode.Spot, "BTC", "TRY");

    private static DateTime Utc(long seconds) => DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;

    private static BitloRestClient CreateClient() => new(options => options.RateLimiterEnabled = false);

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
    }

    [Theory]
    [InlineData("BTC", "TRY", "BTC-TRY")]
    [InlineData("btc", "tl", "BTC-TRY")]
    [InlineData("eth", "usdt", "ETH-USDT")]
    public void SharedSymbol_native_sembole_cevrilir(string baseAsset, string quoteAsset, string expected)
        => Assert.Equal(
            expected,
            new SharedSymbol(TradingMode.Spot, baseAsset, quoteAsset).GetSymbol(CreateClient().SpotApi.FormatSymbol));

    [Fact]
    public async Task Pariteler_ortak_modele_cevrilir()
    {
        var (client, _) = StubHttp.FromFixture("config.json");
        var shared = (ISpotSymbolRestClient)client.SpotApi.SharedClient;

        var result = await shared.GetSpotSymbolsAsync(new GetSymbolsRequest());

        Assert.True(result.Success, result.Error?.ToString());
        var symbol = result.Data.Single(x => x.Name == "BTC-TRY");
        Assert.Equal("BTC", symbol.BaseAsset);
        Assert.Equal("TRY", symbol.QuoteAsset);
        Assert.Equal(SharedAssetType.Fiat, symbol.QuoteAssetType);
        Assert.Equal(SharedAssetType.Crypto, symbol.BaseAssetType);
        Assert.Equal(0.99m, symbol.MinNotionalValue);
        Assert.False(result.Data.Single(x => x.Name == "LRC-TRY").Trading);
        Assert.True((await shared.SupportsSpotSymbolAsync(_btcTry)).Data);
    }

    [Fact]
    public async Task Ticker_ortak_modele_cevrilir()
    {
        var (client, http) = StubHttp.FromFixture("ticker.json");
        var shared = (ISpotTickerRestClient)client.SpotApi.SharedClient;

        var result = await shared.GetSpotTickerAsync(new GetTickerRequest(_btcTry), CancellationToken.None);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains("market=BTC-TRY", http.Parameters);
        Assert.Equal(2497447m, result.Data.LastPrice);
        Assert.Equal(2.66m, result.Data.ChangePercentage);
    }

    [Fact]
    public async Task Istenen_kademe_sayisi_asilmaz()
    {
        // Borsa limit parametresini yok sayar ve her zaman defterin tamamini gonderir.
        var (client, _) = StubHttp.FromFixture("orderbook.json");

        var result = await client.SpotApi.SharedClient.GetOrderBookAsync(
            new GetOrderBookRequest(_btcTry, 5), CancellationToken.None);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(5, result.Data.Bids.Length);
        Assert.Equal(5, result.Data.Asks.Length);
        Assert.Equal(2488748m, result.Data.Bids[0].Price);
    }

    [Fact]
    public async Task Istenen_islem_sayisi_asilmaz()
    {
        var (client, _) = StubHttp.FromFixture("trades.json");
        var shared = (IRecentTradeRestClient)client.SpotApi.SharedClient;

        var all = await shared.GetRecentTradesAsync(new GetRecentTradesRequest(_btcTry), CancellationToken.None);
        var limited = await shared.GetRecentTradesAsync(new GetRecentTradesRequest(_btcTry, 3), CancellationToken.None);

        Assert.Equal(12, all.Data!.Length);
        Assert.Equal(3, limited.Data!.Length);
        Assert.Equal(all.Data[0].Timestamp, limited.Data[0].Timestamp);
        Assert.Equal(SharedOrderSide.Sell, all.Data[0].Side);
    }

    [Fact]
    public async Task Sinir_ustu_istek_aga_cikmadan_reddedilir()
    {
        var (client, http) = StubHttp.FromFixture("orderbook.json");

        var result = await client.SpotApi.SharedApi.GetOrderBookAsync(
            new GetOrderBookRequest(_btcTry, 500), CancellationToken.None);

        Assert.False(result.Success);
        Assert.Null(http.Uri);
    }

    [Fact]
    public async Task Baslangictan_once_acilan_mum_ayiklanir()
    {
        // Borsa baslangici saat basina yuvarlar (D-61).
        var (client, _) = StubHttp.FromFixture("klines.json");
        var shared = (IKlineRestClient)client.SpotApi.SharedClient;
        var start = Utc(1798095601);

        var result = await shared.GetKlinesAsync(
            new GetKlinesRequest(_btcTry, SharedKlineInterval.OneHour, start, Utc(1798113600)), null, CancellationToken.None);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(5, result.Data.Length);
        Assert.All(result.Data, x => Assert.True(x.OpenTime >= start));
    }

    [Fact]
    public async Task Baslangic_ile_verilen_limit_ilk_mumlari_dondurur()
    {
        var (client, _) = StubHttp.FromFixture("klines.json");
        var shared = (IKlineRestClient)client.SpotApi.SharedClient;

        var result = await shared.GetKlinesAsync(
            new GetKlinesRequest(_btcTry, SharedKlineInterval.OneHour, Utc(1798095600), Utc(1798113600), 2),
            null, CancellationToken.None);

        Assert.Equal([Utc(1798095600), Utc(1798099200)], result.Data!.Select(x => x.OpenTime));
    }

    [Fact]
    public async Task Baslangicsiz_limit_son_mumlari_dondurur()
    {
        var (client, http) = StubHttp.FromFixture("klines.json");
        var shared = (IKlineRestClient)client.SpotApi.SharedClient;

        var result = await shared.GetKlinesAsync(
            new GetKlinesRequest(_btcTry, SharedKlineInterval.OneHour, null, Utc(1798113600), 2),
            null, CancellationToken.None);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains("from=1798106400", http.Parameters);
        Assert.Equal([Utc(1798110000), Utc(1798113600)], result.Data.Select(x => x.OpenTime));
    }

    [Fact]
    public async Task Ters_mum_araligi_istisna_degil_hata_olur()
    {
        var (client, http) = StubHttp.FromFixture("klines.json");
        var shared = (IKlineRestClient)client.SpotApi.SharedClient;

        var result = await shared.GetKlinesAsync(
            new GetKlinesRequest(_btcTry, SharedKlineInterval.OneHour, Utc(1798113600), Utc(1798095600)),
            null, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Null(http.Uri);
    }

    [Fact]
    public async Task Desteklenmeyen_mum_araligi_reddedilir()
    {
        var (client, http) = StubHttp.FromFixture("klines.json");
        var shared = (IKlineRestClient)client.SpotApi.SharedClient;

        var result = await shared.GetKlinesAsync(
            new GetKlinesRequest(_btcTry, SharedKlineInterval.FiveMinutes), null, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Null(http.Uri);
    }
}
