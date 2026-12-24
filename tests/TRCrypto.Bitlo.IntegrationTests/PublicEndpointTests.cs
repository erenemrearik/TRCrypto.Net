using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Bitlo.Clients;
using TRCrypto.Bitlo.Enums;
using Xunit;

namespace TRCrypto.Bitlo.IntegrationTests;

/// <summary>Herkese acik uclari borsanin gercek API'sine karsi dogrular. Anahtar gerekmez.</summary>
public sealed class PublicEndpointTests : IDisposable
{
    private readonly BitloRestClient _client = new();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Islem_goren_her_paritenin_tickeri_vardir()
    {
        var info = await _client.SpotApi.ExchangeData.GetExchangeInfoAsync();
        var tickers = await _client.SpotApi.ExchangeData.GetTickersAsync();

        Assert.True(info.Success, info.Error?.ToString());
        Assert.True(tickers.Success, tickers.Error?.ToString());
        Assert.Contains(info.Data.Symbols, x => x.Name == "BTC-TRY" && x.IsTrading);

        // Tersi beklenmez: borsa listede olmayan paritelerin tickerini da gonderir.
        var names = tickers.Data.Select(x => x.Symbol).ToHashSet();
        Assert.All(info.Data.Symbols.Where(x => x.IsTrading), x => Assert.Contains(x.Name, names));
    }

    [Fact]
    public async Task Emir_defteri_siralidir_ve_elli_kademeyi_asmaz()
    {
        var result = await _client.SpotApi.ExchangeData.GetOrderBookAsync("BTC-TRY");

        Assert.True(result.Success, result.Error?.ToString());
        Assert.InRange(result.Data.Bids.Length, 1, 50);
        Assert.True(result.Data.Bids[0].Price < result.Data.Asks[0].Price);
        Assert.Equal(result.Data.Bids.OrderByDescending(x => x.Price), result.Data.Bids);
        Assert.Equal(result.Data.Asks.OrderBy(x => x.Price), result.Data.Asks);
    }

    [Theory]
    [InlineData(KlineInterval.FifteenMinutes)]
    [InlineData(KlineInterval.OneHour)]
    [InlineData(KlineInterval.FourHours)]
    [InlineData(KlineInterval.OneDay)]
    [InlineData(KlineInterval.OneWeek)]
    public async Task Bildirilen_her_mum_araligi_veri_dondurur(KlineInterval interval)
    {
        // Desteklenmeyen aralik hata degil bos yanit alir; basari kodu tek basina yetmez.
        var result = await _client.SpotApi.ExchangeData.GetKlinesAsync(
            "BTC-TRY", interval, DateTime.UtcNow.AddSeconds(-5.0 * (int)interval));

        Assert.True(result.Success, result.Error?.ToString());
        Assert.InRange(result.Data.Length, 4, 5);
        Assert.All(
            result.Data.Zip(result.Data.Skip(1)),
            x => Assert.Equal((int)interval, (x.Second.OpenTime - x.First.OpenTime).TotalSeconds));
    }

    [Fact]
    public async Task Saat_icindeki_mumlar_eksiksiz_gelir()
    {
        // Borsa iki siniri da saat basina yuvarlar (D-61); kutuphane bunu telafi eder.
        var hour = DateTime.UtcNow.Date.AddHours(-10);

        var result = await _client.SpotApi.ExchangeData.GetKlinesAsync(
            "BTC-TRY", KlineInterval.FifteenMinutes, hour.AddMinutes(20), hour.AddMinutes(110));

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(
            Enumerable.Range(2, 6).Select(x => hour.AddMinutes(15 * x)),
            result.Data.Select(x => x.OpenTime));
    }

    [Fact]
    public async Task Taninmayan_parite_hata_olur()
    {
        var data = _client.SpotApi.ExchangeData;

        var ticker = await data.GetTickerAsync("YOK-TRY");
        var book = await data.GetOrderBookAsync("YOK-TRY");
        var klines = await data.GetKlinesAsync("YOK-TRY", KlineInterval.OneHour, DateTime.UtcNow.AddHours(-3));
        var trades = await data.GetTradesAsync("YOK-TRY");

        Assert.Equal(ErrorType.UnknownSymbol, ticker.Error?.ErrorType);
        Assert.Equal(ErrorType.UnknownSymbol, book.Error?.ErrorType);
        Assert.Equal(ErrorType.UnknownSymbol, klines.Error?.ErrorType);
        Assert.False(trades.Success);
    }

    [Fact]
    public async Task Paylasilan_yuzey_BTC_TRY_ile_calisir()
    {
        var shared = _client.SpotApi.SharedApi;
        var symbol = new SharedSymbol(TradingMode.Spot, "BTC", "TRY");

        var ticker = await shared.GetTickerAsync(new GetTickerRequest(symbol), CancellationToken.None);
        var book = await shared.GetOrderBookAsync(new GetOrderBookRequest(symbol, 10), CancellationToken.None);
        var trades = await shared.GetRecentTradesAsync(new GetRecentTradesRequest(symbol), CancellationToken.None);
        var klines = await shared.GetKlinesAsync(
            new GetKlinesRequest(symbol, SharedKlineInterval.OneHour, limit: 24), null, CancellationToken.None);
        var supported = await shared.SupportsSpotSymbolAsync(symbol);

        Assert.True(ticker.Success, ticker.Error?.ToString());
        Assert.Equal(10, book.Data?.Bids.Length);
        Assert.NotEmpty(trades.Data!);
        Assert.Equal(24, klines.Data?.Length);
        Assert.True(supported.Data);
    }
}
