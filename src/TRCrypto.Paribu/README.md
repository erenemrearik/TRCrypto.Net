# TRCrypto.Paribu

Paribu REST ve WebSocket API'leri için .NET client kütüphanesi.
[CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) üzerine kuruludur.

> **Resmi değildir.** Bu paket bağımsız bir çalışmadır; Paribu ile bir bağlantısı yoktur.

> [!WARNING]
> **Geliştirme aşamasındadır ve NuGet'te yoktur.** Herkese açık REST uçları ve
> WebSocket akışları hazır, ikisi de canlı doğrulandı. Hesap ve emir uçları henüz yok.

Hedef platformlar: `net8.0` · `net9.0` · `net10.0` · `netstandard2.0` · `netstandard2.1`

## Hızlı başlangıç

```csharp
using TRCrypto.Paribu.Clients;

var client = new ParibuRestClient();

var result = await client.SpotApi.ExchangeData.GetTickersAsync("btc_tl");
if (!result.Success)
{
    Console.WriteLine(result.Error);
    return;
}

Console.WriteLine($"{result.Data[0].LastPrice:N0} (%{result.Data[0].ChangePercentage:N2})");
```

### Gerçek zamanlı

```csharp
var socket = new ParibuSocketClient();

var sub = await socket.SpotApi.SubscribeToOrderBookUpdatesAsync("btc_tl",
    update => Console.WriteLine($"{update.Data.Bids[0].Price} / {update.Data.Asks[0].Price}"));
if (!sub.Success)
{
    Console.WriteLine(sub.Error);
    return;
}

// ...
await sub.Data.CloseAsync();
```

## Sembol formatı

Paribu sembolleri **küçük harf ve alt çizgiyle** yazar ve Türk lirasını `TRY` değil **`tl`**
olarak gösterir. Paylaşılan yüzeyde her zaman `TRY` kullanılır; çeviriyi kütüphane yapar.

```csharp
ParibuExchange.FormatSymbol("BTC", "TRY", TradingMode.Spot);  // "btc_tl"
```

Çeviri iki yönlüdür: `GetSpotSymbolsAsync` pariteyi `BTC/TRY` olarak bildirir, native adı
`Name` alanında kalır. Yapılmasaydı üç borsada `BTC/TRY` arayan kod Paribu'yu hata almadan
dışarıda bırakırdı.

## Desteklenen uçlar

| Uç | Metod |
|---|---|
| `/initials/config` | `GetSymbolsAsync` |
| `/market/ticker` | `GetTickersAsync` |
| `/orderbook` | `GetOrderBookAsync` |
| `/trades` | `GetTradesAsync` |

| Akış kanalı | Metod |
|---|---|
| `orderbook` | `SubscribeToOrderBookUpdatesAsync` |
| `book-ticker` | `SubscribeToBookTickerUpdatesAsync` |
| `match-price` | `SubscribeToLastPriceUpdatesAsync` |
| `matches` | `SubscribeToTradeUpdatesAsync` |

Paylaşılan yüzey REST'te parite, ticker, emir defteri ve son işlem arayüzlerini; akışta emir
defteri, en iyi fiyat ve işlem arayüzlerini uygular. Borsa mum ucu ve 24 saatlik özet akışı
sunmadığı için mum arayüzü ile akış üzerinden ticker arayüzü yoktur.

## Bilinmesi gerekenler

- **Tanınmayan parite üç uçta üç ayrı yanıt alır.** Emir defteri HTTP 200 ile `null` döner;
  kütüphane bunu hataya çevirir. Ticker genel sunucu hatası (`5001`) verir. İşlemler boş
  liste döner ve bu, işlem görmemiş bir pariteden ayırt edilemez.
- **Parite listesi kaldırılmış pariteleri de içerir.** `IsTrading` ile ayırın.
- **Sınırlar istemcide denetlenir.** Emir defteri 1-100 kademe, işlemler 1-20 kayıt kabul
  eder. Borsa emir defterinde sınır dışı değeri hata vermeden düzeltir; kütüphane reddeder.
- **Emir defteri akışı her seferinde tam defteri verir.** Borsa bir görüntü ve ardından
  farklar gönderir; birleştirmeyi kütüphane yapar. Bir fark atlanırsa yanlış defter
  göstermek yerine yeni görüntü istenir ve gelene kadar güncelleme gelmez.
- **En iyi fiyat akışında bir taraf boş olabilir.** Native modelde bu alan `null` gelir.
  Paylaşılan model iki tarafı da zorunlu tuttuğu için böyle bir güncelleme iletilmez.
- **Akış API'si beta'dır.** Borsa mesaj biçiminin değişebileceğini belirtir.
- **Bağlantı sayısı sınırlıdır.** Borsa adres başına 8 bağlantıya izin verir. Tek bir
  `ParibuSocketClient` kullanın; bağımlılık enjeksiyonu istemciyi tekil kaydeder.
- **İstemci kendini tanıtır.** Parite listesi `User-Agent` taşımayan isteği boş gövdeli 403
  ile reddettiği için her istek `TRCrypto.Paribu/<sürüm>` başlığını taşır.
