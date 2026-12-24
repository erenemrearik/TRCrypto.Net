using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using GateIo.Net;
using GateIo.Net.Clients;
using TRCrypto.BinanceTR.Clients;
using TRCrypto.BtcTurk.Clients;
using TRCrypto.CoinTR.Clients;

// Gate TR'yi TRCrypto paketleriyle ayni kodda kullanir.
// Kimlik bilgisi gerekmez; yalnizca herkese acik piyasa verisi okunur.

Console.OutputEncoding = System.Text.Encoding.UTF8;

// REST adresi Gate TR'ye ozgudur; global adres TRY paritelerini tanimaz. Spot WebSocket adresi
// global Gate ile ortaktir. Gate TR'de vadeli islem bulunamadi: son adrese global vadeli sunucu
// yazilsaydi, yanlislikla acilan bir vadeli abonelik baska borsanin verisini getirirdi.
var gateTr = GateIoEnvironment.CreateCustom(
    "Turkey",
    "https://api.gate.tr",
    "wss://api.gateio.ws",
    "wss://api.gate.tr");

using var gateRest = new GateIoRestClient(options =>
{
    options.Environment = gateTr;

    // Bu istemcide acik gelir ve API anahtarini gunluge yazar; TRCrypto'da kapali gelir.
    options.LogSensitiveData = false;
});
using var gateSocket = new GateIoSocketClient(options =>
{
    options.Environment = gateTr;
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
    gateRest.SpotApi.SharedApi,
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

ISubscribeOrderBookSocket[] streams =
[
    gateSocket.SpotApi.SharedApi,
    btcTurkSocket.SpotApi.SharedApi,
    binanceTrSocket.SpotApi.SharedApi,
    coinTrSocket.SpotApi.SharedApi
];

var counts = new int[streams.Length];
var subscriptions = new List<UpdateSubscription>();

Console.WriteLine("\nCanli emir defteri (WebSocket, en fazla 60 saniye)");
for (var i = 0; i < streams.Length; i++)
{
    var index = i;
    var exchange = streams[i].Exchange;
    var result = await streams[i].SubscribeToOrderBookUpdatesAsync(
        // Derinlik verilmez: borsalarin destekledigi derinliklerin ortak bir degeri yoktur.
        new SubscribeOrderBookRequest(symbol),
        update =>
        {
            if (Interlocked.Increment(ref counts[index]) == 1)
                Console.WriteLine($"  {exchange,-10} ilk alis {update.Data.Bids[0].Price,12:N0} TRY");
        },
        CancellationToken.None);

    if (result.Success)
        subscriptions.Add(result.Data);
    else
        Console.WriteLine($"  {exchange,-10} {result.Error}");
}

// Fiyat (ticker) yerine emir defteri dinlenir: Gate TR'de fiyat akisi 60 saniye sessiz
// kalabilir. Sabit sure yerine her borsadan veri gelmesi beklenir.
var watch = System.Diagnostics.Stopwatch.StartNew();
while (subscriptions.Count == streams.Length
    && watch.Elapsed < TimeSpan.FromSeconds(60)
    && (watch.Elapsed < TimeSpan.FromSeconds(8) || counts.Any(count => count == 0)))
{
    await Task.Delay(200);
}

foreach (var subscription in subscriptions)
    await subscription.CloseAsync();

// Basarili abonelik veri geldigi anlamina gelmez; sayiya da bakilir.
Console.WriteLine("\nGelen mesaj");
for (var i = 0; i < streams.Length; i++)
{
    failed |= counts[i] == 0;
    Console.WriteLine($"  {streams[i].Exchange,-10} {counts[i]}");
}

return failed ? 1 : 0;
