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

[JKorf/CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) 13.7.0 üzerine kuruludur.

</div>

> [!IMPORTANT]
> **Bu proje resmi değildir.** Bağımsız bir çalışmadır; BtcTurk, Binance TR, Paribu,
> CoinTR veya JKorf ile resmi bir bağlantısı yoktur. Borsaların API'lerinde yapacağı
> değişikliklerden veya hizmet kesintilerinden sorumlu değildir.

---

## Neden?

Türkiye borsalarının API yüzeyleri, kimlik doğrulama şemaları, sembol formatları ve
WebSocket protokolleri birbirinden farklıdır. Her geliştirici HttpClient, HMAC imzalama,
yeniden bağlanma ve model eşleme kodunu yeniden yazmak zorunda kalır.

TRCrypto her borsa için **iki yüzey** sunar:

| Yüzey | Ne işe yarar |
|---|---|
| **Native API** | Borsanın tüm özelliklerine ve özgün alanlarına erişim |
| **Shared API** | `CryptoExchange.Net.SharedApis` ile borsadan bağımsız kod |

---

## Durum

<table>
<tr><th>Paket</th><th>Kapsam</th><th>Durum</th><th>NuGet</th></tr>
<tr>
  <td><code>TRCrypto.BtcTurk</code></td>
  <td>Piyasa verisi · mum · hesap · emirler · WebSocket · SharedApis</td>
  <td><img src="https://img.shields.io/badge/tamamland%C4%B1-1B6340?style=flat-square" alt="tamamlandı"></td>
  <td><a href="https://www.nuget.org/packages/TRCrypto.BtcTurk"><img src="https://img.shields.io/nuget/vpre/TRCrypto.BtcTurk?style=flat-square&logo=nuget&logoColor=white&label=" alt="TRCrypto.BtcTurk NuGet"></a></td>
</tr>
<tr>
  <td><code>TRCrypto.BinanceTR</code></td>
  <td>Piyasa verisi · hesap · emirler · kullanıcı akışı · WebSocket · SharedApis</td>
  <td><img src="https://img.shields.io/badge/tamamland%C4%B1-1B6340?style=flat-square" alt="tamamlandı"></td>
  <td><a href="https://www.nuget.org/packages/TRCrypto.BinanceTR"><img src="https://img.shields.io/nuget/vpre/TRCrypto.BinanceTR?style=flat-square&logo=nuget&logoColor=white&label=" alt="TRCrypto.BinanceTR NuGet"></a></td>
</tr>
<tr>
  <td><code>TRCrypto.CoinTR</code></td>
  <td>Piyasa verisi · mum · WebSocket · SharedApis</td>
  <td><img src="https://img.shields.io/badge/herkese%20a%C3%A7%C4%B1k%20y%C3%BCzey-1B6340?style=flat-square" alt="herkese açık yüzey"></td>
  <td><a href="https://www.nuget.org/packages/TRCrypto.CoinTR"><img src="https://img.shields.io/nuget/vpre/TRCrypto.CoinTR?style=flat-square&logo=nuget&logoColor=white&label=" alt="TRCrypto.CoinTR NuGet"></a></td>
</tr>
<tr>
  <td><code>TRCrypto.Paribu</code></td><td>Piyasa verisi · WebSocket · SharedApis</td>
  <td><img src="https://img.shields.io/badge/geli%C5%9Ftiriliyor-1F3E8C?style=flat-square" alt="geliştiriliyor"></td>
  <td>—</td>
</tr>
<tr>
  <td><code>TRCrypto.Clients</code></td><td>Toplu paket</td>
  <td><img src="https://img.shields.io/badge/planland%C4%B1-9E9E9E?style=flat-square" alt="planlandı"></td>
  <td>—</td>
</tr>
</table>

**BtcTurk:** piyasa verisi, mum verisi, bakiye, emir işlemleri, işlem geçmişi ve gerçek
zamanlı akışlar. Okuma uçları gerçek bir hesaba karşı doğrulandı.

**Binance TR:** pariteler, emir defteri, işlemler, hesap ve emir uçları ile gerçek zamanlı
akışlar. Ticker yalnızca WebSocket üzerinden gelir, çünkü borsa REST tarafında anahtarsız
ticker sunmuyor.

**CoinTR:** pariteler, ticker, emir defteri, işlemler, mum verisi ve gerçek zamanlı
akışlar. Hepsi anahtarsız çalışır ve canlı doğrulandı.

Üçünün de sunduğu yüzeyler hem native hem SharedApis üzerinden kullanılabilir.

**Henüz yok.** BtcTurk'te kullanıcıya özel WebSocket akışları, Paribu adaptörü. Binance
TR'nin imzalaması ve okuma uçları canlı bir hesapta doğrulandı; emir verme, iptal ve
kullanıcı akışı henüz canlı denenmedi. CoinTR'nin private uçları, imzalama gerçek bir hesapta doğrulanana kadar yayımlanmayacak.

Çekim ve yatırma uçları bilinçli olarak kapsam dışıdır (ADR-007).
Ayrıntı: [docs/DURUM.md](docs/DURUM.md)

---

## Kurulum

Paketler NuGet'te kararlı sürüm olarak yayında: `1.0.0`. İhtiyacınız olan borsayı kurun;
her biri bağımsızdır.

```bash
dotnet add package TRCrypto.BtcTurk
dotnet add package TRCrypto.BinanceTR
dotnet add package TRCrypto.CoinTR
```

`1.0.0` ile genel API'ye söz verildi: kırıcı bir değişiklik yalnızca ana sürümle gelir ve
her paket yayınlanmadan önce bir önceki sürüme karşı otomatik olarak denetlenir. Binance
TR'de emir verme, iptal ve kullanıcı akışı henüz canlı denenmedi; ayrıntı yukarıda.

NuGet sayfaları: [TRCrypto.BtcTurk](https://www.nuget.org/packages/TRCrypto.BtcTurk) ·
[TRCrypto.BinanceTR](https://www.nuget.org/packages/TRCrypto.BinanceTR) ·
[TRCrypto.CoinTR](https://www.nuget.org/packages/TRCrypto.CoinTR)

---

## Hızlı başlangıç

Piyasa verisi için kimlik bilgisi gerekmez.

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

### Gerçek zamanlı

```csharp
var socket = new BtcTurkSocketClient();

var sub = await socket.SpotApi.SubscribeToTickerUpdatesAsync("BTCTRY",
    update => Console.WriteLine(update.Data.LastPrice));

// ...
await sub.Data.CloseAsync();
```

### Borsadan bağımsız

Bu kodun hiçbir yerinde native sembol biçimi geçmez:

```csharp
using CryptoExchange.Net.SharedApis;

ISpotTickerRestClient tickers = client.SpotApi.SharedClient;
var symbol = new SharedSymbol(TradingMode.Spot, "BTC", "TRY");

var ticker = await tickers.GetSpotTickerAsync(new GetTickerRequest(symbol));
```

CryptoExchange.Net 13 her işlemi ayrı bir arayüze böldü. Bu ince taneli arayüzler
`SharedApi` üzerinden gelir; `SharedClient` ile aynı nesnedir ama yeni kod için önerilir:

```csharp
IGetOrderBookRest books = client.SpotApi.SharedApi;
var book = await books.GetOrderBookAsync(new GetOrderBookRequest(symbol, 10), ct);
```

> [!TIP]
> İstemciler yeniden kullanılabilir ve iş parçacığı güvenlidir. Her istek için yenisini
> oluşturmayın.

---

## Hata yönetimi

API hataları istisna olarak fırlatılmaz, sonuç nesnesi olarak döner.

> [!WARNING]
> `Data`'ya erişmeden önce **her zaman** `Success` kontrol edin. BtcTurk iş mantığı
> hatalarını HTTP 200 içinde `"success": false` olarak döndürür; kütüphane bunu başarısız
> bir sonuca çevirir.

Eksik fiyat, negatif miktar ve sınır aşımı gibi geçersiz girdiler ağa çıkılmadan reddedilir.

---

## Belgeler

| Konu | Dosya |
|---|---|
| **Dokümantasyon sitesi**, hepsi tek yerde ve aranabilir | [https://erenemrearik.github.io/TRCrypto.Net/](https://erenemrearik.github.io/TRCrypto.Net/) |
| **Nerede kaldık, sonraki adım** | [docs/DURUM.md](docs/DURUM.md) |
| API anahtarı alma ve bağlama | [docs/credentials/](docs/credentials/) |
| Borsa endpoint envanterleri | [docs/vendor/](docs/vendor/) |
| Teknik spesifikasyon + doğrulama ekleri | [docs/spec/](docs/spec/) |
| Katkı rehberi | [CONTRIBUTING.md](CONTRIBUTING.md) |
| Güvenlik açığı bildirimi | [SECURITY.md](SECURITY.md) |
| Değişiklik günlüğü | [CHANGELOG.md](CHANGELOG.md) |

---

## Geliştirme

```bash
dotnet build -c Release
dotnet test  -c Release
dotnet run --project examples/TRCrypto.Examples.Console     # borsalara karsi canli dogrulama
dotnet run --project examples/TRCrypto.Examples.Dashboard   # canli piyasa panosu, localhost:5180
```

### Secret koruması

Depoda gerçek kimlik bilgisi bulunmaz. Katkı vermeden önce pre-commit kancasını
etkinleştirin:

```bash
git config core.hooksPath .githooks
```

Kanca hazırlanan değişikliklerde secret araması yapar.
Ayrıntı: [docs/credentials/README.md](docs/credentials/README.md)

---

## Hedef platformlar

`net8.0` · `net9.0` · `net10.0` · `netstandard2.0` · `netstandard2.1`

## Lisans

MIT. Ayrıntı için [LICENSE](LICENSE) dosyasına bakın.
