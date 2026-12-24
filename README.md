<div align="center">

<img src="assets/logo.svg" alt="" width="88" height="88">

# TRCrypto.Net

**Türkiye'deki kripto varlık platformları için .NET client ekosistemi**

[![CI](https://img.shields.io/github/actions/workflow/status/erenemrearik/TRCrypto.Net/ci.yml?branch=main&label=derleme&style=flat-square&logo=github&logoColor=white)](https://github.com/erenemrearik/TRCrypto.Net/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/TRCrypto.BtcTurk?style=flat-square&logo=nuget&logoColor=white&label=nuget)](https://www.nuget.org/profiles/arikerenemre)
[![.NET](https://img.shields.io/badge/.net-8%20%7C%209%20%7C%2010%20%7C%20standard%202.0%20%7C%202.1-512BD4?style=flat-square&logo=dotnet&logoColor=white)](#hedef-platformlar)
[![Lisans](https://img.shields.io/badge/lisans-MIT-1F3E8C?style=flat-square)](LICENSE)
[![Dokümantasyon](https://img.shields.io/badge/dok%C3%BCmantasyon-site-10707B?style=flat-square)](https://erenemrearik.github.io/TRCrypto.Net/)

**Türkçe** · [English](README.en.md)

[JKorf/CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) 13.10.0 üzerine kuruludur.

</div>

Türkiye'deki borsaların API'leri birbirine benzemez: imzalama şemaları, sembol biçimleri,
yanıt zarfları ve WebSocket protokolleri farklıdır. TRCrypto.Net bu farkları kapatır. Her
borsa bağımsız bir pakettir ve iki yüzey sunar:

| Yüzey | Ne işe yarar |
|---|---|
| **Native** | Borsanın kendi uçları, alanları ve sembol biçimi |
| **Shared** | `CryptoExchange.Net.SharedApis` ile, aynı kodu her borsada çalıştırmak |

> [!IMPORTANT]
> **Bu proje resmi değildir.** BtcTurk, Binance TR, CoinTR, Paribu, Bitlo ya da JKorf ile bir
> bağlantısı yoktur; borsaların API değişikliklerinden ve kesintilerinden sorumlu değildir.

---

## Desteklenen borsalar

| Paket | Piyasa verisi | WebSocket | Hesap ve emir | NuGet |
|---|---|---|---|---|
| [`TRCrypto.BtcTurk`](src/TRCrypto.BtcTurk/README.md) | ✅ | ✅ | ✅ | [![NuGet](https://img.shields.io/nuget/v/TRCrypto.BtcTurk?style=flat-square&logo=nuget&logoColor=white&label=)](https://www.nuget.org/packages/TRCrypto.BtcTurk) |
| [`TRCrypto.BinanceTR`](src/TRCrypto.BinanceTR/README.md) | ✅ | ✅ | ✅ | [![NuGet](https://img.shields.io/nuget/v/TRCrypto.BinanceTR?style=flat-square&logo=nuget&logoColor=white&label=)](https://www.nuget.org/packages/TRCrypto.BinanceTR) |
| [`TRCrypto.CoinTR`](src/TRCrypto.CoinTR/README.md) | ✅ | ✅ | henüz yok | [![NuGet](https://img.shields.io/nuget/v/TRCrypto.CoinTR?style=flat-square&logo=nuget&logoColor=white&label=)](https://www.nuget.org/packages/TRCrypto.CoinTR) |
| [`TRCrypto.Paribu`](src/TRCrypto.Paribu/README.md) | ✅ | ✅ | henüz yok | geliştiriliyor |
| [`TRCrypto.Bitlo`](src/TRCrypto.Bitlo/README.md) | ✅ | ✅ | henüz yok | geliştiriliyor |

> [!WARNING]
> **Emir verme ve iptal henüz canlı denenmedi.** BtcTurk ve Binance TR'de imzalama ile okuma
> uçları gerçek hesaplarda doğrulandı; gerçek emir vermeyi gerektiren uçlar doğrulanmadı.
> Kullanmadan önce düşük bakiyeli bir hesapta deneyin.

**OKX TR için ayrı paket gerekmez.** Global OKX ile aynı API'yi kullanır; `JK.OKX.Net` ile
TRCrypto yan yana çalışır: [rehber ve örnek](examples/TRCrypto.Examples.OkxTr/README.md)

**Gate TR için de ayrı paket gerekmez.** `GateIo.Net` adres değiştirilerek Gate TR'ye bağlanır:
[rehber ve örnek](examples/TRCrypto.Examples.GateTr/README.md)

Binance TR'de ticker yalnızca WebSocket üzerinden gelir, çünkü borsa bu veriyi REST'te
anahtarsız sunmaz. BtcTurk'ün kullanıcıya özel akışları henüz yoktur. Çekim ve yatırma uçları
bilinçli olarak kapsam dışıdır. Neyin nasıl doğrulandığı: [docs/DURUM.md](docs/DURUM.md)

---

## Kurulum

İhtiyacınız olan borsayı kurun; paketler birbirine bağımlı değildir.

```bash
dotnet add package TRCrypto.BtcTurk
dotnet add package TRCrypto.BinanceTR
dotnet add package TRCrypto.CoinTR
```

Yayındaki sürüm `1.0.1`. Kırıcı bir değişiklik yalnızca ana sürümle gelir; her paket
yayından önce bir önceki sürüme karşı otomatik olarak denetlenir.

---

## Hızlı başlangıç

Piyasa verisi için API anahtarı gerekmez.

```csharp
using TRCrypto.BtcTurk.Clients;

var client = new BtcTurkRestClient();

var result = await client.SpotApi.ExchangeData.GetTickerAsync("BTCTRY");
if (!result.Success)
{
    Console.WriteLine(result.Error);
    return;
}

Console.WriteLine($"BTC/TRY: {result.Data.LastPrice:N0}");
```

### Gerçek zamanlı veri

```csharp
var socket = new BtcTurkSocketClient();

var sub = await socket.SpotApi.SubscribeToTickerUpdatesAsync("BTCTRY",
    update => Console.WriteLine(update.Data.LastPrice));
if (!sub.Success)
{
    Console.WriteLine(sub.Error);
    return;
}

// Isiniz bitince aboneligi kapatin
await sub.Data.CloseAsync();
```

Bağlantı koptuğunda kütüphane yeniden bağlanır ve abonelikleri kendiliğinden kurar.

### Aynı kod, üç borsa

Aşağıdaki kodun hiçbir yerinde borsaya özgü bir sembol biçimi yoktur:

```csharp
using CryptoExchange.Net.SharedApis;

var symbol = new SharedSymbol(TradingMode.Spot, "BTC", "TRY");

IGetOrderBookRest[] exchanges =
[
    new BtcTurkRestClient().SpotApi.SharedApi,
    new BinanceTRRestClient().SpotApi.SharedApi,
    new CoinTRRestClient().SpotApi.SharedApi
];

foreach (var exchange in exchanges)
{
    var book = await exchange.GetOrderBookAsync(new GetOrderBookRequest(symbol, 5), CancellationToken.None);
    if (book.Success)
        Console.WriteLine($"{exchange.Exchange}: {book.Data.Bids[0].Price:N0}");
}
```

`SharedApi`, her işlemi ayrı bir arayüzle sunar ve yeni kod için önerilir. `SharedClient`
aynı nesnenin eski, toplu arayüzlü görünümüdür.

---

## Bilmeniz gerekenler

- **Hatalar istisna olarak fırlatılmaz.** `Data`'ya erişmeden önce `Success` alanına bakın.
  Bazı borsalar hatayı HTTP 200 içinde döndürür; kütüphane bunu başarısız sonuca çevirir.
- **İstemcileri yeniden kullanın.** İş parçacığı güvenlidirler; her istek için yenisini
  oluşturmayın. Bağımlılık enjeksiyonu için `AddTRCryptoBtcTurk()` gibi hazır metotlar vardır.
- **Zaman aşımına uğrayan emir yeniden denenmez.** Emir borsada oluşmuş olabilir; önce
  durumunu sorgulayın.
- **Çekim iznini açmayın.** Kütüphanenin hiçbir özelliği bu izne ihtiyaç duymaz.

---

## Belgeler

Hepsi aranabilir biçimde [dokümantasyon sitesinde](https://erenemrearik.github.io/TRCrypto.Net/).

| Konu | Belge |
|---|---|
| API anahtarı alma ve güvenli saklama | [docs/credentials/](docs/credentials/README.md) |
| Durum ve yol haritası | [docs/DURUM.md](docs/DURUM.md) |
| Borsa farkları ve tasarım kararları | [docs/MIMARI.md](docs/MIMARI.md) |
| Doğrulanmış uç envanterleri | [docs/vendor/](docs/vendor/) |
| Değişiklik günlüğü | [CHANGELOG.md](CHANGELOG.md) |
| Katkı rehberi | [CONTRIBUTING.md](CONTRIBUTING.md) |
| Güvenlik açığı bildirimi | [SECURITY.md](SECURITY.md) |

---

## Kaynaktan derleme

.NET 10 SDK gerekir.

```bash
dotnet build -c Release
dotnet run --project examples/TRCrypto.Examples.Console     # borsalara karsi canli dogrulama
dotnet run --project examples/TRCrypto.Examples.Dashboard   # canli piyasa panosu, localhost:5180
dotnet run --project examples/TRCrypto.Examples.OkxTr       # OKX TR ile yan yana
dotnet run --project examples/TRCrypto.Examples.GateTr      # Gate TR ile yan yana
```

Testler ve secret taraması kancası: [CONTRIBUTING.md](CONTRIBUTING.md)

## Hedef platformlar

`net8.0` · `net9.0` · `net10.0` · `netstandard2.0` · `netstandard2.1`

## Lisans

[MIT](LICENSE)
