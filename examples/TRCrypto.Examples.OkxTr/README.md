# OKX TR ile birlikte kullanım

OKX TR için ayrı bir TRCrypto paketi yoktur, çünkü gerek yoktur: OKX TR, global OKX ile aynı
API'yi kullanır ve JKorf'un [`JK.OKX.Net`](https://github.com/JKorf/OKX.Net) paketi yalnızca
adres değiştirilerek ona bağlanır. İki kütüphane de CryptoExchange.Net üzerine kurulu olduğu
için paylaşılan yüzeyde yazdığınız kod OKX TR'de de BtcTurk'te de aynıdır.

## Kurulum

```bash
dotnet add package JK.OKX.Net
dotnet add package TRCrypto.BtcTurk
```

## Bağlanma

```csharp
using OKX.Net;
using OKX.Net.Clients;

var okxTr = OKXEnvironment.CreateCustom("Turkey", "https://tr.okx.com", "wss://ws.okx.com:443");

var okx = new OKXRestClient(options =>
{
    options.Environment = okxTr;
    options.LogSensitiveData = false;
});
```

Akışlar için `OKXSocketClient` aynı iki ayarla oluşturulur. WebSocket adresinin `tr.okx.com`
olmaması bir yazım hatası değildir; OKX TR'nin
[kendi belgesi](https://tr.okx.com/docs-v5/en/) global adresi verir.

> [!WARNING]
> **`LogSensitiveData` seçeneğini kapatın.** `JK.OKX.Net` içinde açık gelir ve günlük düzeyi
> `Trace` iken API anahtarı ile parolanın (passphrase) günlüğe yazıldığı ölçüldü; secret
> yazılmadı. Seçenek kapatılınca ikisi de yazılmıyor. TRCrypto paketlerinde kapalı gelir.

## Aynı kod, iki kütüphane

```csharp
using CryptoExchange.Net.SharedApis;
using TRCrypto.BtcTurk.Clients;

var symbol = new SharedSymbol(TradingMode.Spot, "BTC", "TRY");

IGetOrderBookRest[] exchanges =
[
    okx.UnifiedApi.SharedApi,
    new BtcTurkRestClient().SpotApi.SharedApi
];

foreach (var exchange in exchanges)
{
    var book = await exchange.GetOrderBookAsync(new GetOrderBookRequest(symbol, 5), CancellationToken.None);
    if (book.Success)
        Console.WriteLine($"{exchange.Exchange}: {book.Data.Bids[0].Price:N0}");
}
```

Tek fark istemcinin üzerindeki addır: OKX'te `UnifiedApi`, TRCrypto'da `SpotApi`.

## Örneği çalıştırma

```bash
dotnet run --project examples/TRCrypto.Examples.OkxTr
```

OKX TR, BtcTurk, Binance TR ve CoinTR'den BTC/TRY emir defterini okur, sonra sekiz saniye
canlı fiyat dinler. API anahtarı gerekmez. Bir borsadan veri gelmezse çıkış kodu 1 olur.
Binance TR yalnızca Türkiye'den yanıt verir.

## Neler doğrulandı

24 Aralık 2026, `JK.OKX.Net` 5.12.0 ve TRCrypto 1.0.1:

| Konu | Sonuç |
|---|---|
| OKX TR ve global OKX parite listesi | Birebir aynı yanıt, 1260 spot parite |
| Emir defteri, mum ve canlı fiyat | Çalıştı |
| İki kütüphanenin birlikte kurulması | Çalıştı; net8.0 ve net10.0'da denendi |
| Hesap ve emir uçları | **Denenmedi**; OKX TR anahtarı gerektirir |

- **CryptoExchange.Net sürümü yükselir.** TRCrypto 1.0.1, 13.7.0 ile derlenmiştir; `JK.OKX.Net` 5.12.0 ise
  13.9.0 ister; NuGet ikisi için yeni olanı kurar. TRCrypto'nun birim testleri bu sürümle de
  geçti. Sürümü projenizde kendiniz sabitliyorsanız 13.9.0'a yükseltin, yoksa restore
  `NU1605` ile durur.
- **Listede görünen her parite hesabınıza açık olmayabilir.** Yanıt global OKX ile aynı olduğu
  için Türkiye'ye özgü bir kısıtı göstermez.
- **OKX TR'ye özgü sorunlar.** `JK.OKX.Net` bu projenin parçası değildir; o paketle ilgili
  hatalar [kendi deposuna](https://github.com/JKorf/OKX.Net/issues) bildirilir.
