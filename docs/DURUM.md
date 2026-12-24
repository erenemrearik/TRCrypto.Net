# Proje Durumu

> **Son güncelleme:** 24 Aralık 2026
> Bu dosya, projeye ara verip döndüğünüzde ya da yeni biri katıldığında okunacak
> tek sayfalık özettir. Ayrıntı için ilgili belgelere bakın.

---

## Tek cümleyle

BtcTurk **tamamlandı.** REST, WebSocket, kimlik doğrulama ve shared yüzey çalışıyor;
yalnızca kullanıcıya özel socket akışları eksik ve bunlar hesapta emir hareketi
gerektiriyor.

**Binance TR tamamlandı.** Piyasa verisi, WebSocket, imzalama, hesap ve emir uçları ile
kullanıcı akışı hazır. Dokümante edilmiş 24 uçtan 14'ü uygulandı; kalan 10'un 6'sı çekim
ve yatırma olduğu için kapsam dışı (ADR-007), 3'ü kaldırılmak üzere deprecated edilmiş
eski kullanıcı akışı uçları, 1'i de borsa boş döndürdüğü için atlandı.

İmzalama ve okuma uçları 24 Aralık 2026'da gerçek bir hesapta doğrulandı. Doğrulama, geçmiş
emirlerin listede sessizce eksik kaldığını da buldu; düzeltildi (D-54). Emir verme, iptal
ve kullanıcı akışı henüz canlı denenmedi.

**CoinTR'nin herkese açık yüzeyi tamamlandı.** Altı REST ucu, üç WebSocket kanalı ve
paylaşılan okuma yüzeyi canlı doğrulandı. Private uçlar, imzalama gerçek bir hesapta
denenene kadar yayımlanmayacak.

Piyasa panosu artık üç borsayı yan yana gösteriyor ve üçü de tek bir
`ITickerSocketClient` ile dinleniyor.

**Üç paket de NuGet'te, ilk kararlı sürüm `1.0.0` ile.** Genel API'ye söz verildi ve her
paket yayından önce bir önceki sürüme karşı otomatik olarak denetleniyor. Kurulum ve yayın
hattının nasıl çalıştığı aşağıda.

**CryptoExchange.Net 13.1.0'a geçildi.** Paylaşılan istemciler 13 ile gelen ince taneli
(V2) arayüzleri de uyguluyor; V1 arayüzleri değişmeden duruyor. Göç sırasında birim
testlerinin göremediği bir hata canlı çalıştırmada yakalandı ve sabitlendi; ayrıntı
aşağıda ve `docs/spec/` ekinde E.13. Geçiş `0.2.0-preview.1` ile yayınlandı.

**CryptoExchange.Net 13.7.0'a yükseltildi; `1.0.0` ile yayınlandı.** 13.4.0'dan sonraki üç
sürüm emir defteri derinliğini paylaşılan API'ye taşıdı. Göç sırasında BtcTurk'ün
derinlik tanımının yeni API'de istisna fırlattığı ve borsanın 100 kademenin üzerini
sessizce kestiği bulundu (D-53); ikisi de testle sabitlendi. Derleme, 296 birim testi ve
üç borsaya karşı canlı örnek geçti. Ayrıntı aşağıda.

**Paribu geliştiriliyor.** Herkese açık dört REST ucu, dört WebSocket kanalı ve
paylaşılan okuma yüzeyi canlı doğrulandı. Paket henüz yayınlanmıyor; hesap ve emir uçları,
imzalama gerçek bir hesapta denendikten sonra yazılacak.

---

## Tamamlananlar

### M0. Proje temeli ✅

| Ne | Nerede |
|---|---|
| Solution, 5 hedef platform, merkezi paket yönetimi | `Directory.Build.props`, `Directory.Packages.props` |
| Deterministic Release build, SourceLink, snupkg | `src/Directory.Build.props` |
| Analyzer'lar warnings-as-errors | `.editorconfig` |
| CI (derle/test/paketle/secret tara) | `.github/workflows/ci.yml` |
| Secret koruması | `.gitignore`, `.gitleaks.toml`, `.githooks/pre-commit`, `.env.example` |

### M1. BtcTurk public piyasa verisi ✅

**Native uçlar** (`client.SpotApi.ExchangeData`):

| Uç | Metod |
|---|---|
| `/api/v2/server/exchangeinfo` | `GetExchangeInfoAsync` · `GetServerTimeAsync` |
| `/api/v2/ticker` | `GetTickersAsync` · `GetTickerAsync` |
| `/api/v2/ticker/currency` | `GetTickersByQuoteAssetAsync` |
| `/api/v2/orderbook` | `GetOrderBookAsync` |
| `/api/v2/trades` | `GetTradesAsync` |

### M2. Kimlik doğrulama ve private REST ✅

İmzalama zinciri: `Base64(HMAC-SHA256(Base64Decode(secret), apiKey + stamp))`,
başlıklar `X-PCK` / `X-Stamp` / `X-Signature`. Resmi test vektörü olmadığı için
deterministik vektörler üretilip testlere sabitlendi.

**Hesap** (`client.SpotApi.Account`):

| Uç | Metod |
|---|---|
| `/api/v1/users/balances` | `GetBalancesAsync` |
| `/api/v1/users/transactions/trade` | `GetUserTradesAsync` |

**Emirler** (`client.SpotApi.Trading`):

| Uç | Metod |
|---|---|
| `GET /api/v1/openOrders` | `GetOpenOrdersAsync` |
| `GET /api/v1/allOrders` | `GetOrdersAsync` |
| `GET /api/v1/order/{id}` | `GetOrderAsync` |
| `POST /api/v1/order` | `PlaceOrderAsync` |
| `DELETE /api/v1/order` | `CancelOrderAsync` |

### Kline verisi ayrı bir sunucuda ✅

`GET graph-api.btcturk.com/v1/klines/history` → `ExchangeData.GetKlinesAsync`

Bu uç **ayrı bir host** kullanır, **standart zarfı taşımaz** ve zaman damgalarını
**saniye** cinsinden döndürür. Ayrıntı: [vendor/btcturk-kline-and-trades.md](vendor/btcturk-kline-and-trades.md)

### Shared yüzey ✅

`client.SpotApi.SharedClient` şu arayüzleri uygular:

`ISpotSymbolRestClient` · `ISpotTickerRestClient` · `IOrderBookRestClient` ·
`IRecentTradeRestClient` · `IKlineRestClient` · `IBalanceRestClient` ·
`ISpotOrderRestClient`

Yani BtcTurk artık borsadan bağımsız kodun tüm ortak REST işlemlerini destekliyor.


### M3. WebSocket ✅

Protokol resmi dokümanda gövdesiz listelendiği için **canlı bağlantıdan** çözüldü.
Ayrıntı: [vendor/btcturk-websocket.md](vendor/btcturk-websocket.md)

| Kanal | Metod | Shared |
|---|---|---|
| ticker | `SubscribeToTickerUpdatesAsync` | `ITickerSocketClient` |
| trade | `SubscribeToTradeUpdatesAsync` | `ITradeSocketClient` |
| orderbook | `SubscribeToOrderBookUpdatesAsync` | `IOrderBookSocketClient` |

Mesajlar `[tip, gövde]` dizisi biçimindedir; yönlendirme dizinin ilk elemanına göre
yapılır. Yeniden bağlanma ve abonelik geri kurma kütüphane tarafından sağlanır.


### M4. Binance TR ✅

Envanter canlı denemeyle çıkarıldı; dokümantasyon hangi uçların gerçekten public
olduğunu söylemiyor. Ayrıntı: [vendor/binance-tr-capabilities.md](vendor/binance-tr-capabilities.md)

| Uç | Metod |
|---|---|
| `/open/v1/common/time` | `GetServerTimeAsync` |
| `/open/v1/common/symbols` | `GetSymbolsAsync` |
| `/open/v1/market/depth` | `GetOrderBookAsync` |
| `/open/v1/market/agg-trades` | `GetAggregatedTradesAsync` |

**WebSocket** (`socket.SpotApi`): ticker · trade · aggTrade · depth · depth5/10/20 · kline

Ayrıntı: [vendor/binance-tr-websocket.md](vendor/binance-tr-websocket.md)

**Bağımlılık enjeksiyonu:** `services.AddTRCryptoBinanceTR(...)` çağrısı REST ve
WebSocket istemcilerini birlikte kaydeder.

**Private uçlar** (`client.SpotApi.Account` ve `client.SpotApi.Trading`): hesap bilgisi,
emir oluşturma, emir listesi, emir ayrıntısı, emir iptali ve işlem geçmişi. İmzalama
etkin; canlı hesap doğrulaması anahtar geldiğinde yapılacak.

**Shared yüzey:** REST tarafında `ISpotSymbolRestClient` · `IOrderBookRestClient` ·
`IRecentTradeRestClient` · `IBalanceRestClient` · `ISpotOrderRestClient`; socket
tarafında `ITickerSocketClient` · `ITradeSocketClient` · `IOrderBookSocketClient` ·
`IKlineSocketClient`.

Bu aşamada aynı kod ilk kez iki borsayla çalıştı ve canlı olarak doğrulandı. Tek bir
`SharedSymbol` ile iki borsadan paralel fiyat okundu, her biri kendi sembol biçimini
(`BTCTRY` / `BTC_TRY`) kullanırken çağıran kod hiçbirini görmedi. CoinTR ile sayı üçe çıktı.

BtcTurk'tan üç önemli fark:

1. **Zarf farklı.** `success` alanı yok, başarı `code == 0`; mesaj `msg`; zarfta `timestamp`
2. **Sembol alt çizgili.** `BTC_TRY` kullanılır, BtcTurk ise `BTCTRY` yazar
3. **Ticker REST'te anahtarsız alınamıyor.** `/api/v3/*` burada public değil, ama socket'te çalışıyor

### M5. CoinTR (herkese açık yüzey) ✅

Envanter kod yazılmadan önce dondurulmuştu; ayrıntı ve dört borsanın imzalama
karşılaştırması: [vendor/cointr-capabilities.md](vendor/cointr-capabilities.md)

| Uç | Metod |
|---|---|
| `/api/v2/public/time` | `GetServerTimeAsync` |
| `/api/v2/spot/public/symbols` | `GetSymbolsAsync` |
| `/api/v2/spot/market/tickers` | `GetTickersAsync` |
| `/api/v2/spot/market/orderbook` | `GetOrderBookAsync` |
| `/api/v2/spot/market/fills` | `GetTradesAsync` |
| `/api/v2/spot/market/candles` | `GetKlinesAsync` |

**WebSocket** (`socket.SpotApi`): ticker · books1/books5/books15 · trade

**Bağımlılık enjeksiyonu:** `services.AddTRCryptoCoinTR(...)` çağrısı REST ve WebSocket
istemcilerini birlikte kaydeder.

**Shared yüzey:** REST tarafında `ISpotSymbolRestClient` · `ISpotTickerRestClient` ·
`IOrderBookRestClient` · `IRecentTradeRestClient` · `IKlineRestClient`; socket tarafında
`ITickerSocketClient` · `ITradeSocketClient` · `IOrderBookSocketClient`.

Bu borsanın diğerlerinden dört farkı var:

1. **Kimlik bilgisi üç parçalı.** Anahtar ve secret'a ek olarak bir parola her istekte
   `ACCESS-PASSPHRASE` başlığında gider
2. **Yol imzaya dahil.** Dört borsa arasında imzalanan değere istek yolunu katan tek
   borsa budur; yol atlandığında imza sessizce geçersiz olur
3. **Değişim oranı kesir.** `change24h` alanı `-0.00912` gönderir ve bu yüzde 0,912
   düşüş demektir; doğrudan aktarmak değeri yüz kat küçük gösterir
4. **Bütün sayısal değerler metin.** Ondalık basamak sayısı ve komisyon oranı dahil

### Belgeler ✅

| Dosya | İçerik |
|---|---|
| `docs/credentials/README.md` | Genel güvenlik: saklama, least-privilege, sızıntı durumu |
| `docs/credentials/btcturk.md` | BtcTurk'te adım adım API anahtarı alma ve bağlama |
| `docs/credentials/binance-tr.md` | Binance TR'de anahtar alma; imzalama şemasının BtcTurk'ten farkları |
| `docs/credentials/cointr.md` | CoinTR'de anahtar alma; üç parçalı kimlik bilgisi ve dört borsanın imza karşılaştırması |
| `docs/vendor/` | Üç borsanın resmi kaynaklı uç envanteri, istek limitleri, kline ve işlem geçmişi |
| `docs/spec/` | Orijinal spesifikasyon + doğrulama ekleri (D-1…D-58) |

---

## Yapılmayanlar

| Konu | Neden |
|---|---|
| **Kullanıcıya özel socket akışları** | Giriş çalışıyor, ama mesaj gövdeleri (423/441/451/452/453) hesapta **hareket olmadan gelmiyor** ve hiçbir yerde belgelenmemiş. Modelleri yazmak için gerçek emir hareketi gerekiyor |
| **`tax` alanının shared karşılığı** | BtcTurk işlem başına vergi bildiriyor; `SharedUserTrade` bunu temsil edemiyor. Native modelde korunur, shared yüzeyde yalnızca komisyon aktarılır |
| **Emir uçlarının canlı doğrulaması** | Gerçek emir vermeyi gerektirir; bilinçli olarak ertelendi. İmzalama ve okuma uçları canlı doğrulandı |
| **Binance TR: emir verme, iptal ve kullanıcı akışı** | Kod hazır, canlı denenmedi; gerçek emir vermeyi gerektirir. İmzalama ve okuma uçları doğrulandı |
| **Binance TR: REST ticker** | Borsa anahtarsız REST ticker sunmuyor; **socket üzerinden çalışıyor** |
| **Paribu adaptörü** | Herkese açık REST ve WebSocket tamamlandı ve canlı doğrulandı. Private uçlar yazılmadı |
| **BtcTurk: kullanıcıya özel socket akışları** | Giriş çalışıyor ama mesaj gövdeleri hesapta hareket olmadan gelmiyor. Binance TR'de bu boşluk kapandı |
| **CoinTR: private uçlar** | İmzalama sağlayıcısı yazıldı ama canlı bir hesapla denenmedi. Yayımlanmamış bir yüzeyi bildirmek `Discover()` çıktısını yanıltıcı hale getirirdi; uçlar anahtar bağlandığında açılacak |
| **`gitleaks` yerel taraması** | Araç makinede kurulu değil. Yapılandırma ve hook hazır; CI'da çalışacak |

---

## Doğrulama durumu

Son çalıştırma (24 Aralık 2026, CryptoExchange.Net 13.7.0):

```
dotnet build -c Release   →  0 uyari, 0 error, 5 TFM
dotnet test  -c Release   →  362/362 birim · canli: Binance TR 16, Paribu 11 gecti; BtcTurk'un
                             kimlik isteyen 8 testi bu kosuda calistirilmadi
                             birim testler her PR'da, canli testler haftalik iste
dotnet pack  -c Release   →  .nupkg + .snupkg
canlı API                 →  BtcTurk, Binance TR ve CoinTR; native == shared
```

Örnek uygulama canlı public API'ye karşı uçtan uca doğrulama yapar
(kimlik bilgisi gerekmez):

```bash
dotnet run --project examples/TRCrypto.Examples.Console
```

Son bölüm (`[11] Uc borsa, tek kod`) projenin varlık nedenini çalıştırarak gösterir:
tek bir `SharedSymbol` ile üç borsadan REST ve WebSocket üzerinden fiyat okunur, çağıran
kod hiçbir borsanın sembol biçimini veya zarfını görmez.

---

## Bilinmesi gereken kararlar

1. **Endpoint'ler uydurulmaz.** Yalnızca resmi dokümantasyondan doğrulanan uçlar yazılır
   (ADR-010). Doğrulanamayan uç, yazılmak yerine `docs/vendor/` altında "dondurulmamış"
   olarak işaretlenir.
2. **Fixture'lar canlı API'den alınır.** Resmi örnek yanıtlar eksik ya da yanıltıcı olabiliyor;
   aşağıdaki bulgular bunun kanıtı.
3. **Enum'larda `Unknown` üyesi tanımlanmaz.** CryptoExchange.Net konvansiyonu: bilinmeyen
   değer tanımsız bir enum değerine düşer, `Enum.IsDefined` ile tespit edilir.
4. **Sembol adı ayrıştırılmaz.** BtcTurk base/quote'u ayrı alanlarda veriyor.
5. **Varlık türü tahmin edilmez.** Borsa `currencyType` alanıyla bildiriyor.
6. **Çekim izni hiçbir yerde önerilmez.** Kütüphane bu izne ihtiyaç duymaz.

---

## Dokümantasyonda olmayan, canlı API'de bulunan davranışlar

Ayrıntısı `docs/spec/` ekinde D-7…D-31. En önemlisi:

> **`code` alanının tipi uçlar arasında tutarsız:** çoğu uç `0` (sayı) döndürürken
> emir defteri `"SUCCESS"` (metin) döndürüyor. `int` olarak modellemek emir defteri
> çağrılarını tamamen kırıyordu.

Diğerleri: başarılı yanıtta `message` boş string (null değil); `numeratorSymbol` vs
`numerator` isim tutarsızlığı; ticker tek parite için de dizi döndürüyor; işlem
yanıtında dokümante edilmemiş `side` alanı.

---

## NuGet yayını ✅

| Sürüm | Tarih | Ne getirdi |
|---|---|---|
| `1.0.0` | 24 Aralık 2026 | İlk kararlı sürüm, API sözü, CryptoExchange.Net 13.7.0 |
| `0.2.0-preview.1` | 6 Ekim 2026 | CryptoExchange.Net 13.1.0, `SharedApi` (V2) |
| `0.1.0-preview.1` | 8 Eylül 2026 | İlk yayın: BtcTurk, Binance TR, CoinTR |

Üç paket de nuget.org'da:

```bash
dotnet add package TRCrypto.BtcTurk
dotnet add package TRCrypto.BinanceTR
dotnet add package TRCrypto.CoinTR
```

Paket sayfaları: [TRCrypto.BtcTurk](https://www.nuget.org/packages/TRCrypto.BtcTurk) ·
[TRCrypto.BinanceTR](https://www.nuget.org/packages/TRCrypto.BinanceTR) ·
[TRCrypto.CoinTR](https://www.nuget.org/packages/TRCrypto.CoinTR)

Yayın **Trusted Publishing (OIDC)** ile yapılır. Depoda kalıcı bir API anahtarı
saklanmaz: GitHub kısa ömürlü bir kimlik belgesi üretir, NuGet bunu kayıtlı politikayla
doğrular ve bir saat geçerli, tek kullanımlık bir anahtar döndürür. Politikanın
eşleşmesi gereken dört alan `release.yml` başında yazılıdır.

Sürüm etiketi push edildiğinde akış derler, birim testlerini koşar ve paketleri üretir;
sonra `nuget` environment'ında **onay bekler**. Onay verilmeden nuget.org'a hiçbir şey
gitmez. Bu kapı bilinçli konuldu: NuGet'te yayınlanan bir sürüm silinemez, yalnızca
listeden kaldırılabilir.

Yeni bir sürümü adım adım çıkarmak için: [YAYIN.md](YAYIN.md)

Yayın sonrası doğrulama depoya bakmayan ayrı bir projeyle yapıldı: üç paket
nuget.org'dan kurulup aynı `SharedSymbol` ile üç borsadan emir defteri okundu.

**1.0.0'da canlı doğrulanmamış iki yüzey var.** İkisi farklı ele alınır:

| Yüzey | Durum | Paylaşılan yüzeyde |
|---|---|---|
| CoinTR private uçları | Yayımlanmadı | Bildirilmez; `Discover()` yalnızca herkese açık işlemleri raporlar |
| Binance TR emir verme, iptal ve kullanıcı akışı | Yayında, canlı denenmedi. İmzalama ve okuma uçları doğrulandı | **Bildirilir**: `ISpotOrderRestClient`, `IBalanceSocketClient`, `ISpotOrderSocketClient` |

Önceki sürüm notları "doğrulanmayan hiçbir şey paylaşılan yüzeyde bildirilmiyor" diyordu.
Bu CoinTR için doğrudur, Binance TR için değildir: `Discover()` Binance TR'nin emir
verme ve iptal işlemlerini de raporlar. Bunlar canlı denenene kadar 1.0.0 belgelerinde
açıkça "denenmedi" olarak geçer.

---

## CryptoExchange.Net 13 göçü ✅

Temel kütüphane 12.5.0'dan önce 12.5.1 yamasına, sonra 13.1.0'a yükseltildi. Göç bir
uyumluluk dalında yapıldı ve canlı doğrulamadan geçmeden ana dala alınmadı.

**Neden gerekliydi.** 12.5.1 yaması, üç adaptörün de kullandığı konu filtreli
yönlendirmede abonelik sorgusunun erken başarılı sayılması hatasını düzeltiyordu. 13 ise
paylaşılan API'yi ince taneli yeteneklere bölen bir ana sürüm; JKorf ekosisteminin geri
kalanı bu yöne geçiyor.

**Neler değişti.** Yedi paylaşılan istemci 13'ün V2 arayüzlerini de uyguluyor. V2'ye
yeni `SharedApi` özelliğinden erişilir; `SharedClient` aynı nesnenin V1 görünümüdür ve
yayınlanmış sürümle birebir aynı kaldı. İkisi ayrı arayüzlerdir, çünkü aynı adlı üyeler
taşırlar ve birleştirilmeleri kullanıcı kodunu kırardı. Her V2
üyesi mevcut V1 uygulamasına delege eder; davranış tek yerde kalır. Seçenek özellikleri
V1 ile aynı nesneyi döndürür, böylece doğrulama kuralları ve yetenek listesi tek bir
yapılandırmayı paylaşır.

**Canlıda yakalanan hata.** Göçün ilk hali derlendi ve birim testlerinin tamamı geçti.
Canlı örnek ise her paylaşılan çağrının `TradingMode.Spot is not supported` ile
reddedildiğini gösterdi. 13'te seçenek nesneleri desteklenen işlem türlerini yalnızca
`SharedApiBase.SetCapabilities` ile öğreniyor; bizim istemcilerimiz bu tabandan
türeyemediği için listeler boş kalıyordu. Seçenekler artık kurucuda
`CapabilityRegistration` ile kaydediliyor ve bunu üç ayrı test denetliyor.

Ayrıntı ve bulgular: `docs/spec/` ekinde E.13.

### 13.4.0 yükseltmesi

13.1.0'dan 13.4.0'a geçiş `compat/cryptoexchange-13.4.0` dalında yapıldı. Kaynak kodda
değişiklik gerekmedi. 13.4.0'da kaldırılan `AllowTopicsOnTheSameConnection` ayarı hiçbir
adaptörde kullanılmıyordu.

**Paket tarafındaki iş.** CryptoExchange.Net 13.3.0'dan beri net10.0 ve netstandard2.x için
Microsoft.Extensions 11'e, net8.0 ve net9.0 için 10'a bağlı. Depoda geçişli sabitleme
açık olduğundan tek bir sürüm iki şekilde de derlemeyi durduruyordu: 10.x seçilince
restore `NU1109` (sürüm düşürme) verdi, 11.0.0 seçilince 11 paketleri net8.0/net9.0 için
"desteklenmiyor" uyarısı üretti. `Directory.Packages.props` artık CryptoExchange.Net'in
kendi ayrımını aynalayan iki koşullu grup taşıyor; uyarı susturulmadı.

**Canlı doğrulama.** Örnek uygulama üç borsada REST ve WebSocket üzerinden çalıştı;
`Native == Shared`, `Discover()` Spot raporladı, abonelik kapatıldıktan sonra mesaj
gelmedi. Sonuncusu, 13.4.0'ın abonelik çakışma algılamasını değiştirmesi nedeniyle
özellikle kontrol edildi.

Aynı dalda test ve örnek bağımlılıkları da güncellendi: Microsoft.NET.Test.Sdk 18.12.0,
xunit.runner.visualstudio 4.0.1, coverlet.collector 10.1.1, Xunit.SkippableFact 1.5.85.
`xunit` 2.9.3'te kaldı; v3'e geçiş ayrı bir iştir.

### System.Text.Json güvenlik danışması (10 Aralık 2026)

GHSA-jhxf-6qff-p2jg (CVE-2026-128145, hizmet reddi) System.Text.Json 10.0.0 ile 10.0.15
arasını ve 11.0.0'ı kapsıyor. Paket CryptoExchange.Net üzerinden geçişli geldiği için depoda
hiçbir şey değişmeden restore her projede `NU1903` ile durdu; `main` ve açık PR'lar aynı gün
kırmızıya döndü. Bu, `NU1902` olayından sonra ikinci örnek.

Önce bağımlılığa gerçekten ihtiyaç olup olmadığına bakıldı: System.Text.Json
CryptoExchange.Net'in çalışması için zorunlu, kaldırılamaz. Bu yüzden yükseltme yapıldı.
`Directory.Packages.props` içindeki iki koşullu gruba yamalı sürüm eklendi: net8.0/net9.0
için 10.0.16, net10.0/netstandard2.x için 11.0.1. Geçişli sabitleme açık olduğundan
sabitleme yayınlanan paketlere de doğrudan bağımlılık olarak yansır; bu paketleri kuran
bir uygulama açıklı sürümü kendiliğinden almaz. Denetim susturulmadı.
Üç gün sonra CryptoExchange.Net 13.7.0 aynı sürümlere kendisi geçti; sabitleme yine de
duruyor, çünkü bir sonraki danışmada ilk müdahale noktası orası.

### 13.7.0 yükseltmesi

13.4.0'dan 13.7.0'a geçiş `compat/cryptoexchange-13.7.0` dalında yapıldı. Sürüm notlarında
öne çıkanlar: 13.5.0 emir ve işlem izleyicilerinde farklı sembollerde aynı kimliğin
karışmasını düzeltti, 13.6.0 emir defteri derinliğini (`SharedDepthSupport`,
`GetSupportedDepth`) ve `SharedModel` temel sınıfını ekledi, 13.7.0 System.Text.Json
açığını kapatan .NET paket sürümlerine geçti ve yeniden bağlanma beklerken `CloseAsync`
çağrısının takılmasını düzeltti.

**Derleme tek dalgada bitti.** İki iş vardı. Önce Microsoft.Extensions sabitlemeleri
10.0.16 ve 11.0.1'e çekildi; 13.7.0 bunları istiyor ve geride kalan sabitleme `NU1109`
verdi. Platform ayrımı aynı kaldı. Sonra `SubscribeOrderBookOptions` yapıcısı zorunlu bir
`fullDepthSupported` parametresi kazandı ve üç adaptörde derleme durdu.

**Derleyicinin göstermediği hata.** Üç adaptöre `false` vermek derlemeyi ve 293 testin
tamamını yeşile döndürdü. Ama BtcTurk akış seçenekleri boş kademe listesiyle
tanımlanmıştı ve yeni `GetSupportedDepth` boş listede istisna fırlatıyor. Bu, yeni API'nin
kaynağı okunarak bulundu. Doğru değer tahmin edilmedi, ölçüldü: BtcTurk REST'te de akışta
da en fazla 100 kademe döndürüyor ve REST'te fazlasını hata vermeden kesiyor (D-53).
Paylaşılan yüzey artık REST için üst sınırı 1000 değil 100, akış için sabit 100 kademe
bildiriyor. Binance TR (5, 10, 20) ve CoinTR (1, 5, 15) için tam derinlik yok olarak
tanımlandı; Binance TR REST'in 1000 sınırı canlı doğrulandı.

**Canlı doğrulama.** Örnek uygulama üç borsada REST ve WebSocket üzerinden çalıştı;
`Native == Shared`, `Discover()` Spot raporladı, abonelik kapatıldıktan sonra mesaj
gelmedi, BtcTurk defteri 100 kademeyle geldi. Binance TR canlı testleri lokalde geçti.

13.7.0 iki yenilik daha getirir: yeni bir bağımlılık olan `NSec.Cryptography` (net8.0 ve
üzeri, yerel libsodium taşır) ve net11.0 hedefi. TRCrypto henüz net11.0 hedeflemiyor; bu, .NET 11 yayınlandığında
ayrı bir karar olacak.

Test bağımlılıkları da güncellendi: Microsoft.NET.Test.Sdk 18.13.0,
xunit.runner.visualstudio 4.0.2.

---

## Sonraki adım

**1. Paribu adaptörü (M6)**

Herkese açık REST, WebSocket akışları ve paylaşılan okuma yüzeyi tamamlandı. Hesap ve emir uçları, imzalama gerçek bir hesapta denendikten
sonra açılır. Yayından önce `TRCrypto.Paribu.csproj` içindeki `IsPackable=false` kaldırılır.

**2. CoinTR private uçları**

Herkese açık yüzey tamamlandı. Bakiye, emir ve işlem geçmişi uçları imzalama gerçek bir
hesapta kabul edildiğinde açılacak.

**3. Toplu paket**

`TRCrypto.Clients`, üç adaptörü tek bağımlılıkla getiren paket olarak planlanıyor.
Henüz kodu yazılmadı ve NuGet'te yok.

**4. Paylaşılan katmanı JKorf yapısına hizalamak (isteğe bağlı)**

JKorf'un borsa kütüphaneleri 13'te paylaşılan kodu, `SharedApiBase`'den türeyen ayrı bir
sınıfa taşıdı. Bizde paylaşılan kod API istemcisinin içinde kaldı ve seçenekler
`CapabilityRegistration` ile kaydediliyor. Bu doğru çalışıyor ve testlerle denetleniyor,
ama ekosistemin geri kalanından yapısal olarak ayrışıyor. Taşıma yaklaşık 3.100 satırlık
paylaşılan kodu etkiler; acil değil, ileride bir sürüm 13'ün bu yolu zorunlu kılarsa
gündeme gelir.

---

## Platform listesi

| Sıra | Platform | Durum |
|---|---|---|
| 1 | BtcTurk | ✅ Tamamlandı |
| 2 | Binance TR | ✅ Tamamlandı; okuma uçları canlı doğrulandı, emir verme denenmedi |
| 3 | CoinTR | ✅ Herkese açık yüzey tamamlandı; private uçlar imza doğrulamasını bekliyor |
| 4 | Paribu | Geliştiriliyor: herkese açık REST ve WebSocket tamam |

Liste 8 Eylül 2026'da güncellendi. Önceki planda yer alan Bitexen ve ICRYPEX şimdilik
kapsam dışıdır; ileride yeniden değerlendirilebilir.

---

## ✅ Canlı hesap doğrulaması yapıldı (26 Ağu 2026)

Gerçek bir hesaba karşı doğrulananlar. Yalnızca okuma yapıldı, emir oluşturulmadı:

| Doğrulama | Sonuç |
|---|---|
| REST imzalama | ✅ Kabul edildi |
| Bakiye ucu | ✅ Ayrıştırıldı; toplam = serbest + kilitli |
| Ondalık ayırıcı | ✅ **Nokta.** Dokümantasyondaki virgüllü örnek yanıltıcıymış |
| Socket giriş imzası | ✅ `publicKey + nonce`, REST'ten farklı. Dört aday denendi |

**Hâlâ doğrulanmayan:** emir oluşturma/iptal uçları ve özel akış mesajları.

### Özel akışlar neden bekliyor

Giriş çalışıyor, ama `423` (UserTrade), `441` (OrderMatch), `451`/`452`/`453` (Order*)
mesajlarının **gövdeleri hiçbir yerde belgelenmemiş** ve bu mesajlar yalnızca hesapta
emir hareketi olduğunda üretiliyor. Giriş sonrası 45 saniye dinlendi; hiçbiri gelmedi.

Modelleri yazmak için gerçek bir emir vermek gerekirdi. Bu bilinçli olarak ertelendi:
alan adlarını tahmin etmek, projenin endpoint uydurmama kuralının ihlali olurdu.

Hazır olduğunda iki yol var:

| Yol | Öğrenilenler | Risk |
|---|---|---|
| Piyasadan uzak limit emri + iptal | ,  | Emir asla eşleşmez, para el değiştirmez. *Al-Sat* izni gerekir |
| Gerçek eşleşen emir | + ,  | Gerçek para hareket eder, komisyon ödenir. Ayrı ve düşük bakiyeli hesap şart |

---

## ⚠️ Açık konu: haftalık canlı iş Binance TR'ye ulaşamıyor

Binance TR, Türkiye dışından gelen isteklere JSON yerine `/not-support` sayfasını
döndürüyor. GitHub'ın barındırdığı runner'lar yurt dışında olduğu için haftalık "Canli API"
işi bu yüzden kırmızı kaldı ve fark edilmedi: 14 Eylül ile 19 Ekim 2026 arasındaki altı
çalışmanın altısı da başarısız. Sürekli kırmızı olan bir iş, gerçek bir değişikliği de görünmez kılar.

Binance TR'nin ağa çıkan canlı testleri artık bu sayfayı tanıyınca **gerekçesiyle
atlanıyor** (`RegionAccess`). Tanıyıcı bilerek dar tutuldu: yalnızca `/not-support` içeren
HTML engel sayılır; zaman aşımı, 5xx ya da başka bir gövde testi eskisi gibi kırar.
`RegionAccessTests` bunu sabitler. Lokalde, Türkiye'den çalıştırıldığında testler atlanmaz.

İş 19 Ekim'den beri **hiç çalışmadı**; GitHub'da etkin görünüyor ve nedeni bilinmiyor.
Bu yüzden atlama davranışı runner üzerinde henüz görülmedi.

Sonuç olarak haftalık iş Binance TR'yi fiilen denetlemiyor. Kalıcı çözüm, işi Türkiye'de
çalışan bir self-hosted runner'a taşımaktır; o zamana kadar Binance TR canlı testleri her
yükseltmede lokalde çalıştırılır.

---

## ⚠️ Açık konu: sistem saati

Geliştirme makinesinin saati düzeltildi; kalan sapma **~1,8 saniye**. Değer BtcTurk ve
Binance TR sunucularına karşı ayrı ayrı ölçüldü ve ikisi de aynı sonucu verdiği için
ölçüm hatası değil, gerçek bir kayma.

| | Tolerans | Durum |
|---|---|---|
| BtcTurk | geniş | ✅ sorun yok, imzalı uçlar canlı doğrulandı |
| Binance TR | `recvWindow` varsayılan **5000 ms** | ⚠️ pencere içinde, ama payı ~3,2 saniye |

Binance TR'nin penceresi dar olduğu için bu kayma büyürse imzalı istekler reddedilir.
`ServerTimeIntegrationTests` her çalıştırmada sapmayı ölçer ve pencere aşılırsa
başarısız olur. Böylece sorun, anahtarı bağladıktan sonra değil öncesinde görünür.

Makine etki alanına bağlı olduğundan saat etki alanı denetleyicisinden gelir; kalıcı
çözüm sistem yöneticisi tarafındadır.

```bash
dotnet test --filter "FullyQualifiedName~ServerTimeIntegrationTests" -l "console;verbosity=detailed"
```
