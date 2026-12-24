using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using OKX.Net;
using OKX.Net.Clients;
using TRCrypto.BinanceTR.Clients;
using TRCrypto.BtcTurk.Clients;
using TRCrypto.CoinTR.Clients;

// OKX TR'yi TRCrypto paketleriyle ayni kodda kullanir.
// Kimlik bilgisi gerekmez; yalnizca herkese acik piyasa verisi okunur.

Console.OutputEncoding = System.Text.Encoding.UTF8;

// OKX TR'nin REST adresi ayridir, WebSocket adresi global OKX ile ortaktir.
var okxTr = OKXEnvironment.CreateCustom("Turkey", "https://tr.okx.com", "wss://ws.okx.com:443");

using var okxRest = new OKXRestClient(options =>
{
    options.Environment = okxTr;

    // Bu istemcide acik gelir ve anahtarla parolayi gunluge yazar; TRCrypto'da kapali gelir.
    options.LogSensitiveData = false;
});
using var okxSocket = new OKXSocketClient(options =>
{
    options.Environment = okxTr;
    options.LogSensitiveData = false;
});

using var btcTurkRest = new BtcTurkRestClient();
using var binanceTrRest = new BinanceTRRestClient();
using var coinTrRest = new CoinTRRestClient();

using var btcTurkSocket = new BtcTurkSocketClient();
using var binanceTrSocket = new BinanceTRSocketClient();
using var coinTrSocket = new CoinTRSocketClient();

// Bu satirdan sonra hicbir yerde borsaya ozgu sembol ya da kosul yoktur.
var symbol = new SharedSymbol(TradingMode.Spot, "BTC", "TRY");
var failed = false;

IGetOrderBookRest[] books =
[
    okxRest.UnifiedApi.SharedApi,
    btcTurkRest.SpotApi.SharedApi,
    binanceTrRest.SpotApi.SharedApi,
    coinTrRest.SpotApi.SharedApi
];

Console.WriteLine("Emir defteri (REST)");
foreach (var exchange in books)
{
    var book = await exchange.GetOrderBookAsync(new GetOrderBookRequest(symbol, 5), CancellationToken.None);
    if (!book.Success)
    {
        failed = true;
        Console.WriteLine($"  {exchange.Exchange,-10} {book.Error}");
        continue;
    }

    Console.WriteLine(
        $"  {exchange.Exchange,-10} alis {book.Data.Bids[0].Price,12:N0}   satis {book.Data.Asks[0].Price,12:N0} TRY");
}

ISubscribeTickerSocket[] tickers =
[
    okxSocket.UnifiedApi.SharedApi,
    btcTurkSocket.SpotApi.SharedApi,
    binanceTrSocket.SpotApi.SharedApi,
    coinTrSocket.SpotApi.SharedApi
];

var counts = new int[tickers.Length];
var subscriptions = new List<UpdateSubscription>();

Console.WriteLine("\nCanli fiyat (WebSocket, 8 saniye)");
for (var i = 0; i < tickers.Length; i++)
{
    var index = i;
    var exchange = tickers[i].Exchange;
    var result = await tickers[i].SubscribeToTickerUpdatesAsync(
        new SubscribeTickerRequest(symbol),
        update =>
        {
            if (Interlocked.Increment(ref counts[index]) == 1)
                Console.WriteLine($"  {exchange,-10} ilk fiyat {update.Data.LastPrice,12:N0} TRY");
        },
        CancellationToken.None);

    if (result.Success)
        subscriptions.Add(result.Data);
    else
        Console.WriteLine($"  {exchange,-10} {result.Error}");
}

await Task.Delay(TimeSpan.FromSeconds(8));

foreach (var subscription in subscriptions)
    await subscription.CloseAsync();

// Basarili abonelik veri geldigi anlamina gelmez; sayiya da bakilir.
Console.WriteLine("\nGelen mesaj");
for (var i = 0; i < tickers.Length; i++)
{
    failed |= counts[i] == 0;
    Console.WriteLine($"  {tickers[i].Exchange,-10} {counts[i]}");
}

return failed ? 1 : 0;
