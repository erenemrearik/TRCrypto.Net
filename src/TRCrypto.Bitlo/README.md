# TRCrypto.Bitlo

Bitlo REST API'si için .NET client kütüphanesi.
[CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) üzerine kuruludur.

> **Resmi değildir.** Bu paket bağımsız bir çalışmadır; Bitlo ile bir bağlantısı yoktur.

> [!WARNING]
> **Geliştirme aşamasındadır ve NuGet'te yoktur.** Herkese açık REST uçları hazır ve canlı
> doğrulandı. WebSocket akışları ile hesap ve emir uçları henüz yok.

Hedef platformlar: `net8.0` · `net9.0` · `net10.0` · `netstandard2.0` · `netstandard2.1`

## Hızlı başlangıç

```csharp
using TRCrypto.Bitlo.Clients;

var client = new BitloRestClient();

var result = await client.SpotApi.ExchangeData.GetTickerAsync("BTC-TRY");
if (!result.Success)
{
    Console.WriteLine(result.Error);
    return;
}

Console.WriteLine($"{result.Data.LastPrice:N0} (%{result.Data.ChangePercentage:N2})");
```

## Sembol formatı

Bitlo sembolleri **büyük harf ve tireyle** yazar. Paylaşılan yüzeyde çeviriyi kütüphane yapar.

```csharp
BitloExchange.FormatSymbol("BTC", "TRY", TradingMode.Spot);  // "BTC-TRY"
```

## Desteklenen uçlar

| Uç | Metod |
|---|---|
| `/config` | `GetExchangeInfoAsync` |
| `/market/ticker/all` | `GetTickersAsync` |
| `/market/market-ticker` | `GetTickerAsync` |
| `/market/orderbook` | `GetOrderBookAsync` |
| `/market/orderbook/fills` | `GetTradesAsync` |
| `/api/v3/klines/history` | `GetKlinesAsync` |

Paylaşılan yüzey parite, ticker, emir defteri, son işlem ve mum arayüzlerini uygular.

## Bilinmesi gerekenler

- **Tanınmayan parite çoğu uçta hata değildir.** Ticker ve emir defteri HTTP 200 ile boş gövde,
  mumlar HTTP 200 ile boş alanlar döndürür; kütüphane bunları `UnknownSymbol` hatasına çevirir.
  Son işlemler ucu HTTP 500 verir ve bu, gerçek bir sunucu arızasından ayırt edilemez.
- **Emir defteri ve son işlemlerde sayı seçilemez.** Borsa her yönde en fazla 50 kademe ve son
  12 işlemi gönderir. Paylaşılan yüzeyde `Limit` verirseniz fazlasını kütüphane ayıklar.
- **Yalnızca beş mum aralığı vardır:** 15 dakika, 1 saat, 4 saat, 1 gün, 1 hafta. Borsa başka bir
  değere hata vermez, veri yokmuş gibi yanıtlar; kütüphane isteği göndermeden reddeder.
- **Mum aralığını kütüphane düzeltir.** Borsa başlangıcı da bitişi de saat başına yuvarlar; saatin
  içindeki en yeni 15 dakikalık mumlar hata olmadan eksik kalırdı. Kütüphane bitişi tamamlar ve
  istediğiniz aralığın dışını ayıklar.
- **Parite listesi kapalı pariteleri de içerir.** `IsTrading` ile ayırın. Kapalı paritenin
  ticker'ı gelmeye devam eder ama fiyatı eskidir; en iyi alış ve satış `0` görünür.
- **İstek limiti borsanın değil, kütüphanenindir.** Borsa bir limit yayımlamadığı için sunucu
  başına saniyede 10 istek uygulanır. `RateLimiterEnabled = false` ile kapatılabilir.
- **İstemci kendini tanıtır.** Borsanın güvenlik duvarı bazı istemci adlarını 403 ile engeller;
  her istek `TRCrypto.Bitlo/<sürüm>` başlığını taşır.
