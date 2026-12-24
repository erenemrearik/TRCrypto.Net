using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Paribu.Clients;
using Xunit;

namespace TRCrypto.Paribu.IntegrationTests;

/// <summary>V2 akislarini borsanin gercek adresine karsi dogrular. Anahtar gerekmez.</summary>
public sealed class StreamTests : IDisposable
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);
    private readonly ParibuSocketClient _client = new();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Emir_defteri_REST_ile_uyusur()
    {
        var received = 0;
        var tenth = new TaskCompletionSource<TRCrypto.Paribu.Objects.Models.Socket.ParibuStreamOrderBook>();
        var result = await _client.SpotApi.SubscribeToOrderBookUpdatesAsync("btc_tl", x =>
        {
            if (++received == 10)
                tenth.TrySetResult(x.Data);
        });
        Assert.True(result.Success, result.Error?.ToString());

        var book = await tenth.Task.WaitAsync(_timeout);
        using var rest = new ParibuRestClient();
        var expected = await rest.SpotApi.ExchangeData.GetOrderBookAsync("btc_tl", 100);
        Assert.True(expected.Success, expected.Error?.ToString());

        Assert.Equal(100, book.Bids.Length);
        Assert.Equal(100, book.Asks.Length);
        Assert.True(book.Bids[0].Price < book.Asks[0].Price);

        // Iki goruntu ayni ana ait degildir; kademelerin buyuk cogunlugu ortak olmalidir.
        var common = book.Bids.Select(x => x.Price).Intersect(expected.Data.Bids.Select(x => x.Price)).Count();
        Assert.InRange(common, 70, 100);
    }

    [Fact]
    public async Task Ayni_pariteye_ikinci_abone_de_defteri_alir()
    {
        // Kutuphane ikinci istegi gondermez, borsa acik kanala yeni goruntu vermez.
        // Yenileme olmadan ikinci abone hatasiz sessiz kalir.
        var first = await _client.SpotApi.SubscribeToOrderBookUpdatesAsync("btc_tl", _ => { });
        Assert.True(first.Success, first.Error?.ToString());

        var received = new TaskCompletionSource();
        var second = await _client.SpotApi.SubscribeToOrderBookUpdatesAsync("btc_tl", _ => received.TrySetResult());
        Assert.True(second.Success, second.Error?.ToString());

        await received.Task.WaitAsync(_timeout);
    }

    [Fact]
    public async Task Taninmayan_parite_abonelik_hatasi_verir()
    {
        var result = await _client.SpotApi.SubscribeToBookTickerUpdatesAsync("yok_tl", _ => { });

        Assert.False(result.Success);

        // Borsa ayni parite icin cogunlukla 2003, zaman zaman gecici 5004 dondurur (D-57).
        Assert.True(
            result.Error!.ErrorType == ErrorType.UnknownSymbol
            || result.Error is { ErrorType: ErrorType.SystemError, IsTransient: true },
            result.Error.ToString());
    }

    [Fact]
    public async Task Paylasilan_akislar_USDT_TRY_ile_calisir()
    {
        var shared = _client.SpotApi.SharedApi;
        var symbol = new SharedSymbol(TradingMode.Spot, "USDT", "TRY");
        var book = new TaskCompletionSource<SharedOrderBook>();
        var ticker = new TaskCompletionSource<SharedBookTicker>();

        var bookSub = await shared.SubscribeToOrderBookUpdatesAsync(
            new SubscribeOrderBookRequest(symbol, 10), x => book.TrySetResult(x.Data), CancellationToken.None);
        var tickerSub = await shared.SubscribeToBookTickerUpdatesAsync(
            new SubscribeBookTickerRequest(symbol), x => ticker.TrySetResult(x.Data), CancellationToken.None);

        Assert.True(bookSub.Success, bookSub.Error?.ToString());
        Assert.True(tickerSub.Success, tickerSub.Error?.ToString());
        Assert.Equal(10, (await book.Task.WaitAsync(_timeout)).Bids.Length);
        Assert.True((await ticker.Task.WaitAsync(_timeout)).BestBidPrice > 0);
    }

    [Fact]
    public async Task Islem_ve_son_fiyat_akislari_veri_getirir()
    {
        // Tek pariteye baglanmak sakin bir anda testi bosuna kirardi.
        var trade = new TaskCompletionSource<TRCrypto.Paribu.Objects.Models.Socket.ParibuStreamTrade>();
        var price = new TaskCompletionSource<decimal>();

        foreach (var symbol in new[] { "usdt_tl", "btc_tl", "eth_tl", "xrp_tl", "sol_tl" })
        {
            var trades = await _client.SpotApi.SubscribeToTradeUpdatesAsync(symbol, x => trade.TrySetResult(x.Data));
            var prices = await _client.SpotApi.SubscribeToLastPriceUpdatesAsync(symbol, x => price.TrySetResult(x.Data.Price));
            Assert.True(trades.Success, trades.Error?.ToString());
            Assert.True(prices.Success, prices.Error?.ToString());
        }

        var received = await trade.Task.WaitAsync(TimeSpan.FromSeconds(90));
        Assert.True(received.Price > 0);
        Assert.Equal(32, received.Id.Length);
        Assert.True(await price.Task.WaitAsync(TimeSpan.FromSeconds(30)) > 0);
    }
}
