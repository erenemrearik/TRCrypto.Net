using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Bitlo.Clients;
using TRCrypto.Bitlo.Objects.Models.Socket;
using Xunit;

namespace TRCrypto.Bitlo.IntegrationTests;

/// <summary>Akislari borsanin gercek adresine karsi dogrular. Anahtar gerekmez.</summary>
public sealed class StreamTests : IDisposable
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(60);
    private readonly BitloSocketClient _client = new();
    private readonly BitloRestClient _rest = new();

    public void Dispose()
    {
        _client.Dispose();
        _rest.Dispose();
    }

    [Fact]
    public async Task Emir_defteri_REST_ile_birebir_uyusur()
    {
        // Iki kaynak ayni sira numarasini tasir; ayni numarada tum kademeler esit olmalidir.
        var books = new System.Collections.Concurrent.ConcurrentDictionary<long, BitloStreamOrderBook>();
        var result = await _client.SpotApi.SubscribeToOrderBookUpdatesAsync("BTC-TRY", x =>
            books[x.Data.Sequence] = x.Data);
        Assert.True(result.Success, result.Error?.ToString());

        // Durgun piyasada defter 40 saniyeden uzun sure degismeyebilir; sabit sayida guncelleme
        // beklenmez. Uc farkli sira, ilk goruntunun ustune en az iki farkin uygulandigini gosterir.
        var compared = new HashSet<long>();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (compared.Count < 3 && watch.Elapsed < TimeSpan.FromMinutes(3))
        {
            var expected = await _rest.SpotApi.ExchangeData.GetOrderBookAsync("BTC-TRY");
            Assert.True(expected.Success, expected.Error?.ToString());
            await Task.Delay(1500);

            if (!books.TryGetValue(expected.Data.Sequence, out var actual) || compared.Contains(actual.Sequence))
                continue;

            // Akistaki defter, fiyat ilerledikce 50'den az kademe tasiyabilir.
            Assert.InRange(actual.Bids.Length, 25, 50);
            Assert.Equal(expected.Data.Bids.Take(actual.Bids.Length), actual.Bids);
            Assert.Equal(expected.Data.Asks.Take(actual.Asks.Length), actual.Asks);
            compared.Add(actual.Sequence);
        }

        Assert.Equal(3, compared.Count);
    }

    [Fact]
    public async Task Taninmayan_parite_abonelik_hatasi_verir()
    {
        var book = await _client.SpotApi.SubscribeToOrderBookUpdatesAsync("YOK-TRY", _ => { });
        var ticker = await _client.SpotApi.SubscribeToTickerUpdatesAsync("YOK-TRY", _ => { });

        Assert.Equal(ErrorType.UnknownSymbol, book.Error?.ErrorType);
        Assert.Equal(ErrorType.UnknownSymbol, ticker.Error?.ErrorType);
    }

    [Fact]
    public async Task Paylasilan_akislar_USDT_TRY_ile_calisir()
    {
        var shared = _client.SpotApi.SharedApi;
        var symbol = new SharedSymbol(TradingMode.Spot, "USDT", "TRY");
        var book = new TaskCompletionSource<SharedOrderBook>();
        var ticker = new TaskCompletionSource<SharedTicker>();
        var all = new TaskCompletionSource<SharedTicker[]>();

        var results = await Task.WhenAll(
            shared.SubscribeToOrderBookUpdatesAsync(
                new SubscribeOrderBookRequest(symbol, 10), x => book.TrySetResult(x.Data), CancellationToken.None),
            shared.SubscribeToTickerUpdatesAsync(
                new SubscribeTickerRequest(symbol), x => ticker.TrySetResult(x.Data), CancellationToken.None),
            shared.SubscribeToAllTickersUpdatesAsync(
                new SubscribeAllTickersRequest(), x => all.TrySetResult(x.Data), CancellationToken.None));

        Assert.All(results, x => Assert.True(x.Success, x.Error?.ToString()));
        Assert.Equal(10, (await book.Task.WaitAsync(_timeout)).Bids.Length);
        Assert.True((await ticker.Task.WaitAsync(_timeout)).LastPrice > 0);
        Assert.True((await all.Task.WaitAsync(_timeout)).Length > 300);
    }
}
