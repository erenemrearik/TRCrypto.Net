# TRCrypto.Paribu

Paribu REST API'si için .NET client kütüphanesi.
[CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) üzerine kuruludur.

> **Resmi değildir.** Bu paket bağımsız bir çalışmadır; Paribu ile bir bağlantısı yoktur.

> [!WARNING]
> **Geliştirme aşamasındadır ve NuGet'te yoktur.** Herkese açık REST uçları hazır ve canlı
> doğrulandı. WebSocket, hesap ve emir uçları henüz yok.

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

Paylaşılan yüzey parite, ticker, emir defteri ve son işlem arayüzlerini uygular. Borsa mum
ucu sunmadığı için mum arayüzü yoktur.

## Bilinmesi gerekenler

- **Tanınmayan parite üç uçta üç ayrı yanıt alır.** Emir defteri HTTP 200 ile `null` döner;
  kütüphane bunu hataya çevirir. Ticker genel sunucu hatası (`5001`) verir. İşlemler boş
  liste döner ve bu, işlem görmemiş bir pariteden ayırt edilemez.
- **Parite listesi kaldırılmış pariteleri de içerir.** `IsTrading` ile ayırın.
- **Sınırlar istemcide denetlenir.** Emir defteri 1-100 kademe, işlemler 1-20 kayıt kabul
  eder. Borsa emir defterinde sınır dışı değeri hata vermeden düzeltir; kütüphane reddeder.
- **İstemci kendini tanıtır.** Parite listesi `User-Agent` taşımayan isteği boş gövdeli 403
  ile reddettiği için her istek `TRCrypto.Paribu/<sürüm>` başlığını taşır.
