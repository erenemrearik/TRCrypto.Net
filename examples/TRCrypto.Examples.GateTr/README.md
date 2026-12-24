# Gate TR ile birlikte kullanım

Gate TR için ayrı bir TRCrypto paketi yoktur, çünkü gerek yoktur: Gate TR, global Gate ile aynı
biçimde bir API sunar ve JKorf'un [`GateIo.Net`](https://github.com/JKorf/GateIo.Net) paketi
adres değiştirilerek ona bağlanır. İki kütüphane de CryptoExchange.Net üzerine kurulu olduğu
için paylaşılan yüzeyde yazdığınız kod Gate TR'de de BtcTurk'te de aynıdır.

## Kurulum

```bash
dotnet add package GateIo.Net
dotnet add package TRCrypto.BtcTurk
```

## Bağlanma

```csharp
using GateIo.Net;
using GateIo.Net.Clients;

var gateTr = GateIoEnvironment.CreateCustom(
    "Turkey",
    "https://api.gate.tr",      // REST
    "wss://api.gateio.ws",      // spot WebSocket
    "wss://api.gate.tr");       // vadeli WebSocket: Gate TR'de bulunamadı, aşağıya bakın

var gate = new GateIoRestClient(options =>
{
    options.Environment = gateTr;
    options.LogSensitiveData = false;
});
```

Akışlar için `GateIoSocketClient` aynı iki ayarla oluşturulur.

- **REST adresi değiştirilmelidir.** Global adres (`api.gateio.ws`) TRY paritelerini tanımaz ve
  `INVALID_CURRENCY_PAIR` döndürür.
- **Spot WebSocket adresinin global olması yazım hatası değildir.** Gate TR'nin
  [kendi belgesi](https://www.gate.tr/docs/developers/apiv4/ws/en/) bu adresi verir.
- **Son adrese global vadeli sunucuyu yazmayın.** Gate TR'de vadeli işlem ucu bulunamadı.
  Global adres yazılırsa vadeli abonelik başarılı olur ve global Gate'in verisini getirir;
  yukarıdaki adresle açıkça bağlantı hatası verir.

> [!WARNING]
> **`LogSensitiveData` seçeneğini kapatın.** `GateIo.Net` içinde açık gelir ve günlük düzeyi
> `Trace` iken API anahtarının günlüğe yazıldığı ölçüldü; secret yazılmadı. Seçenek
> kapatılınca anahtar da yazılmıyor. TRCrypto paketlerinde kapalı gelir.

## Aynı kod, iki kütüphane

```csharp
using CryptoExchange.Net.SharedApis;
using TRCrypto.BtcTurk.Clients;

var symbol = new SharedSymbol(TradingMode.Spot, "BTC", "TRY");

IGetOrderBookRest[] exchanges =
[
    gate.SpotApi.SharedApi,
    new BtcTurkRestClient().SpotApi.SharedApi
];

foreach (var exchange in exchanges)
{
    var book = await exchange.GetOrderBookAsync(new GetOrderBookRequest(symbol, 5), CancellationToken.None);
    if (book.Success)
        Console.WriteLine($"{exchange.Exchange}: {book.Data.Bids[0].Price:N0}");
}
```

Çıktıda borsa adı `GateIo` olarak görünür; ad paketten gelir, ortamdan değil.

## Örneği çalıştırma

```bash
dotnet run --project examples/TRCrypto.Examples.GateTr
```

Gate TR, BtcTurk, Binance TR ve CoinTR'den BTC/TRY emir defterini okur, sonra aynı
defteri canlı dinler ve her borsadan veri gelmesini bekler (en az 8, en fazla 60 saniye). API
anahtarı gerekmez. Bir borsadan veri gelmezse çıkış kodu 1 olur. Binance TR yalnızca
Türkiye'den yanıt verir.

## Neler doğrulandı

24 Aralık 2026, `GateIo.Net` 4.14.0 ve TRCrypto 1.0.1:

| Konu | Sonuç |
|---|---|
| Parite listesi | 449 spot parite, 437'si TRY |
| Fiyat, emir defteri, mum ve işlemler (REST) | Çalıştı |
| Fiyat, emir defteri, en iyi alış/satış, işlem ve mum akışları | Çalıştı |
| Olmayan parite | REST ve WebSocket açık hata döndürdü |
| İki kütüphanenin birlikte kurulması | Çalıştı; net8.0 ve net10.0'da denendi |
| Hesap ve emir uçları | **Denenmedi**; Gate TR anahtarı gerektirir |

- **CryptoExchange.Net sürümü yükselir.** TRCrypto 1.0.1, 13.7.0 ile derlenmiştir; `GateIo.Net` 4.14.0 ise
  13.10.0 ister; NuGet ikisi için yeni olanı kurar. TRCrypto'nun birim testleri bu sürümle de
  geçti. Sürümü projenizde kendiniz sabitliyorsanız 13.10.0'a yükseltin, yoksa restore
  `NU1605` ile durur.
- **Sessiz fiyat akışı, kopmuş akış demek değildir.** Piyasa durgunken BTC/TRY fiyat aboneliği
  sağlam bir bağlantıda 60 saniye boyunca hiç mesaj almadı; ilk fiyatın abonelikten hemen sonra
  gelmesi de garanti değildir. Başlangıç fiyatını REST'ten okuyun. Emir defteri akışı aynı
  parite için daha düzenli geldi; örnek bu yüzden onu dinler.
- **Bazı pariteler çok az işlem görür.** Ölçüm günü BTC/TRY'nin 24 saatlik hacmi 0,17 BTC'ydi ve
  emir defterinde alış ile satış arası bir ölçümde yaklaşık %2,7 açıktı. Son işlem fiyatı
  piyasanın gerisinde kalabilir; emir defterine bakın.
- **Gate TR'ye özgü sorunlar.** `GateIo.Net` bu projenin parçası değildir; o paketle ilgili
  hatalar [kendi deposuna](https://github.com/JKorf/GateIo.Net/issues) bildirilir.
