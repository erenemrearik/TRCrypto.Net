using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Paribu.Clients;
using Xunit;

namespace TRCrypto.Paribu.IntegrationTests;

/// <summary>Herkese acik uclari borsanin gercek API'sine karsi dogrular. Anahtar gerekmez.</summary>
public sealed class PublicEndpointTests : IDisposable
{
    private readonly ParibuRestClient _client = new();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Pariteler_gelir_ve_islem_gorenlerin_tickeri_vardir()
    {
        var symbols = await _client.SpotApi.ExchangeData.GetSymbolsAsync();
        var tickers = await _client.SpotApi.ExchangeData.GetTickersAsync();

        Assert.True(symbols.Success, symbols.Error?.ToString());
        Assert.True(tickers.Success, tickers.Error?.ToString());
        Assert.Contains(symbols.Data, x => x.Name == "btc_tl" && x.IsTrading);

        // Her ticker'in listede islem goren bir karsiligi olmalidir. Tersi beklenmez;
        // yeni listelenen bir paritenin ticker'i gecikebilir.
        var trading = symbols.Data.Where(x => x.IsTrading).Select(x => x.Name).ToHashSet();
        Assert.All(tickers.Data, x => Assert.Contains(x.Symbol, trading));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(100)]
    public async Task Emir_defteri_istenen_kademe_sayisini_dondurur(int limit)
    {
        var result = await _client.SpotApi.ExchangeData.GetOrderBookAsync("btc_tl", limit);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(limit, result.Data.Bids.Length);
        Assert.Equal(limit, result.Data.Asks.Length);
        Assert.True(result.Data.Bids[0].Price < result.Data.Asks[0].Price);
        Assert.InRange(result.Data.Timestamp, DateTime.UtcNow.AddMinutes(-10), DateTime.UtcNow.AddMinutes(10));
    }

    [Fact]
    public async Task Taninmayan_parite_hata_olur()
    {
        var result = await _client.SpotApi.ExchangeData.GetOrderBookAsync("yok_tl");

        Assert.False(result.Success);
        Assert.Equal(ErrorType.UnknownSymbol, result.Error!.ErrorType);
    }

    [Fact]
    public async Task Paylasilan_yuzey_BTC_TRY_ile_calisir()
    {
        var shared = _client.SpotApi.SharedApi;
        var symbol = new SharedSymbol(TradingMode.Spot, "BTC", "TRY");

        var ticker = await shared.GetTickerAsync(new GetTickerRequest(symbol), CancellationToken.None);
        var trades = await shared.GetRecentTradesAsync(new GetRecentTradesRequest(symbol), CancellationToken.None);
        var supported = await shared.SupportsSpotSymbolAsync(symbol);

        Assert.True(ticker.Success, ticker.Error?.ToString());
        Assert.True(trades.Success, trades.Error?.ToString());
        Assert.NotEmpty(trades.Data);
        Assert.True(supported.Data);
    }
}
