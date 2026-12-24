# Değişiklik Günlüğü

Bu dosyanın biçimi [Keep a Changelog](https://keepachangelog.com/tr/1.1.0/) temel alır ve
proje [Semantic Versioning](https://semver.org/lang/tr/) kullanır.

## [1.0.1] - 24 Aralık 2026

Güvenlik düzeltmesi. Bütün kullanıcıların yükseltmesi önerilir; genel API değişmedi.

### Güvenlik

- **API anahtarı ve imza artık günlüğe yazılmaz.** Günlük düzeyi `Debug` ya da `Trace` iken
  imzalı isteklerin başlıkları ve sorgu dizesi olduğu gibi yazılıyordu. BtcTurk ve Binance
  TR'de API anahtarı ile imza, Binance TR kullanıcı akışında ayrıca dinleme tokeni
  görünüyordu. **Secret hiçbir sürümde yazılmadı.** `Information` ve üstü düzeylerde bu
  satırlar üretilmez.

  Önceki sürümlerden kalan `Debug` günlüklerinizi başkasıyla paylaştıysanız ya da ortak bir
  sistemde sakladıysanız günlükleri silin ve anahtarı yenileyin.

### Değişti

- **Günlükler varsayılan olarak daha az ayrıntı taşır.** CryptoExchange.Net'in
  `LogSensitiveData` seçeneği artık kapalı gelir. İstek gövdesi, sorgu, başlıklar ve ham
  yanıtlar yazılmaz; hata satırları da ham yanıtı taşımaz. Yerelde sorun ararken açılabilir:

  ```csharp
  var client = new BtcTurkRestClient(options => options.LogSensitiveData = true);
  ```

- Paket README'leri yenilendi. BtcTurk'te emir verme ve iptalin canlı denenmediği artık
  açıkça yazıyor

## [1.0.0] - 24 Aralık 2026

İlk kararlı sürüm. Üç paket artık `--prerelease` olmadan kurulur:

```bash
dotnet add package TRCrypto.BtcTurk
dotnet add package TRCrypto.BinanceTR
dotnet add package TRCrypto.CoinTR
```

`0.2.0-preview.1` kullanan kod, Binance TR'nin aşağıdaki iki metodu dışında değişmeden
derlenir. Paketler yayınlanmadan önce önizleme sürümüne karşı API uyumluluk denetiminden
geçti; bulunan tek fark budur ve bilinçli olarak 1.0'dan önce yapıldı.

### Kırıcı değişiklik

- **Binance TR `GetOrdersAsync`:** `OrderType? type` yerine `OrderQueryScope scope` geldi.
  Borsanın bu parametresi emir türü değil listenin kapsamıdır; eski haliyle yanlış emirleri
  getiriyordu. Varsayılan `All`, açık ve geçmiş emirlerin tümünü döndürür.
- **Binance TR `GetOrdersAsync` ve `GetUserTradesAsync`:** `fromId`'den sonra
  `QueryDirection? direction` eklendi. `fromId` verildiğinde zorunludur; borsa yönsüz isteği
  reddediyor. Sonraki parametreleri konumla veren çağrılar güncellenmelidir.

### API sözü

Bu sürümden itibaren [Semantic Versioning](https://semver.org/lang/tr/) uygulanır:

- **Yama** (`1.0.x`): hata düzeltmesi, genel API aynı
- **Minör** (`1.x.0`): yeni uç ya da özellik, mevcut kod kırılmaz
- **Ana** (`x.0.0`): kırıcı değişiklik. CryptoExchange.Net'in ana sürümü değiştiğinde de
  ana sürüm artar, çünkü iki ana sürüm aynı uygulamada birlikte kurulamaz

Söz elle tutulmaz: `dotnet pack` her paketi bir önceki yayınlanmış sürümle karşılaştırır
ve kırıcı bir değişiklikte paket üretilmez.

### Güvenlik

- **System.Text.Json yamalı sürüme sabitlendi.** 10 Aralık 2026'da yayımlanan
  GHSA-jhxf-6qff-p2jg (CVE-2026-128145, hizmet reddi) 10.0.0 ile 10.0.15 arasını ve
  11.0.0'ı kapsıyor. Paket CryptoExchange.Net üzerinden geçişli gelir. Paketler artık
  düzeltilmiş sürümü doğrudan bağımlılık olarak taşır: net8.0 ve net9.0 için 10.0.16,
  net10.0 ve netstandard2.x için 11.0.1. Böylece bu paketleri kuran bir uygulama açıklı
  sürümü kendiliğinden almaz.

### Değişti

- **CryptoExchange.Net 13.7.0.** 13.1.0'dan yükseltildi. Abonelik çakışma algılamasındaki
  ve izleyicilerde farklı sembollerde aynı kimliğin karışmasındaki düzeltmeler gelir;
  paylaşılan emir defteri seçenekleri artık `DepthSupport` ve `GetSupportedDepth` sunar.
  13.7.0 net8.0 ve üzeri için `NSec.Cryptography` bağımlılığını getirir.
- **Microsoft.Extensions bağımlılıkları platforma göre ayrıldı.** net8.0 ve net9.0
  uygulamalarına 10.0.16, net10.0 ve netstandard2.x uygulamalarına 11.0.1 gider. Bu,
  CryptoExchange.Net'in kendi ayrımıdır; net8.0 uygulamasına desteklemediği 11 paketleri
  taşınmaz.
- **Paket sayfaları.** README'ler ve dokümantasyon sitesi her paketin nuget.org sayfasına
  bağlanır.

### Düzeltildi

- **Binance TR geçmiş emirleri artık listelenir.** Paylaşılan kapalı emir sorgusu kapsamı
  göndermediği için borsa hata vermeden boş liste döndürüyordu (D-54).
- **BtcTurk paylaşılan emir defteri derinliği gerçeği bildirir.** Borsa REST'te de akışta
  da en fazla 100 kademe döndürür ve REST'te fazlasını hata vermeden keser (D-53). REST
  seçenekleri üst sınırı 1000 olarak bildiriyordu; 500 kademe isteyen kod 100 alıyor ve
  fark etmiyordu. Sınır artık 100'dür ve daha büyük bir istek ağa çıkmadan
  `ArgumentError` ile reddedilir. Akış seçenekleri sabit 100 kademe bildirir; boş liste
  `GetSupportedDepth` çağrısında istisna fırlatıyordu. Native uç değişmedi.

### Bilinen sınırlamalar

- **Binance TR:** imzalama ve okuma uçları canlı bir hesapta doğrulandı. Emir verme, iptal
  ve kullanıcı akışı henüz canlı denenmedi
- **BtcTurk:** emir oluşturma ve iptal canlı olarak denenmedi; okuma uçları ve imzalama
  gerçek bir hesapta doğrulandı. Kullanıcıya özel socket akışları henüz yok
- **CoinTR:** yalnızca herkese açık uçlar sunulur; private uçlar imzalama canlı bir
  hesapta doğrulanınca eklenecek
- Hedef platformlar değişmedi. .NET 8 ve .NET 9'un Microsoft desteği 10 Kasım 2026'da
  bitti; CryptoExchange.Net onları bıraktığında burada da bir sonraki ana sürümde
  bırakılır

## [0.2.0-preview.1] - 6 Ekim 2026

Temel kütüphane CryptoExchange.Net 13.1.0'a geçti. Minör sürüm numarası bu yüzden arttı:
CryptoExchange.Net 12 kullanan bir uygulama bu sürümle aynı projede kurulamaz.

`SharedClient` ve onun arayüzleri `0.1.0-preview.1` ile birebir aynıdır; mevcut kullanıcı
kodu değişmeden derlenir. Yeni olan, aynı nesnenin ince taneli görünümünü veren
`SharedApi` özelliğidir. Bu özellik genel istemci arayüzlerine (`IBtcTurkRestClientSpotApi`
gibi) eklendiği için o arayüzleri elle uygulayan sahte (fake) sınıflar güncellenmelidir.

```bash
dotnet add package TRCrypto.BtcTurk   --prerelease
dotnet add package TRCrypto.BinanceTR --prerelease
dotnet add package TRCrypto.CoinTR    --prerelease
```

### Değişti

- **CryptoExchange.Net 13.1.0.** Temel kütüphane 12.5.0'dan 13.1.0'a yükseltildi. Bu
  kütüphane için bir ana sürüm geçişidir; CryptoExchange.Net 12 kullanan bir uygulamayla
  aynı projede birlikte kurulamaz.
- **Paylaşılan API V2.** Üç adaptör artık 13 ile gelen ince taneli arayüzleri de sunuyor
  (`IGetOrderBookRest`, `IGetTicker`, `ISubscribeTickerSocket` gibi). Bunlara yeni
  `SharedApi` özelliğinden erişilir: `client.SpotApi.SharedApi`. `SharedClient` aynı
  nesnenin V1 görünümüdür ve değişmedi. İkisi ayrı arayüzlerdir, çünkü V1 ve V2 aynı adlı
  üyeler taşır; tek arayüzde birleştirilselerdi `SharedClient` üzerinden doğrudan yapılan
  çağrılar belirsizleşir ve derlenmezdi.
- **Yetenek listesi.** Her paylaşılan istemci desteklediği işlemleri `Capabilities`
  üzerinden bildiriyor ve `Transport` ile REST mi WebSocket mi olduğunu söylüyor.
- **Emir defteri sıra numarası.** Borsa veriyorsa `SharedOrderBook.SequenceNumber`
  dolduruluyor: Binance TR'de REST ve kademeli akış, BtcTurk'te emir defteri akışı.
- **Binance TR emir akışı ücreti.** Ücret ve ücret varlığı emir düzeyinden son dolumun
  üzerine (`SharedSpotOrderUpdate.LastTrade`) taşındı. Borsa ücreti her dolum için ayrı
  bildirir; emir düzeyinde tutmak birden fazla dolumda yalnızca sonuncusunu gösterirdi.

### Düzeltildi

- **Binance TR emir akışında yanlış ortalama fiyat.** `AveragePrice` alanına akışın `L`
  değeri yazılıyordu; bu ortalama değil son dolumun fiyatıdır. Alan artık doldurulmuyor,
  son dolumun fiyatı `LastTrade.Price` içinde.
- **CryptoExchange.Net 12.5.1 düzeltmeleri.** Konu filtreli yönlendirmelerde abonelik
  sorgusunun erken başarılı sayılması ve kimlik doğrulamalı isteklerde önbellek sorunu.

Göçün ayrıntısı ve bulunan bulgular: `docs/spec/` ekinde E.13.

## [0.1.0-preview.1] - 8 Eylül 2026

İlk yayın. Üç borsa adaptörü NuGet'te:

```bash
dotnet add package TRCrypto.BtcTurk   --prerelease
dotnet add package TRCrypto.BinanceTR --prerelease
dotnet add package TRCrypto.CoinTR    --prerelease
```

Ön sürüm olmasının nedeni, iki yüzeyin canlı bir hesapta henüz doğrulanmamış olmasıdır:
Binance TR'nin private uçları ve CoinTR'nin imzalama şeması. İkisi de paylaşılan yüzeyde
bildirilmiyor, dolayısıyla `Discover()` yalnızca kanıtlanmış olanı raporlar. Herkese açık
piyasa verisi ve WebSocket akışları üç borsada da canlı doğrulandı.

Güncel durum ve sonraki adımlar: [docs/DURUM.md](docs/DURUM.md)

### Eklendi

- **Proje temeli.** Solution yapısı, merkezi paket yönetimi, beş hedef platform
  (`net8.0`, `net9.0`, `net10.0`, `netstandard2.0`, `netstandard2.1`), deterministic
  Release build, SourceLink, sembol paketi
- **`TRCrypto.BtcTurk`.** BtcTurk public piyasa verisi:
  - `GetExchangeInfoAsync`: pariteler, varlıklar, sunucu saati
  - `GetServerTimeAsync`
  - `GetTickersAsync` · `GetTickerAsync` · `GetTickersByQuoteAssetAsync`
  - `GetOrderBookAsync`
  - `GetTradesAsync`
- **Kimlik doğrulama.** HMAC-SHA256 imzalama (`X-PCK` / `X-Stamp` / `X-Signature`)
- **Hesap ve emir uçları.** Bakiye, işlem geçmişi, açık emirler, emir geçmişi,
  emir sorgulama, emir oluşturma ve iptal
- **Mum verisi.** Ayrı bir sunucu üzerinde çalışan grafik API'si
- **WebSocket.** Ticker, tüm pariteler, işlem ve emir defteri akışları; yeniden bağlanma ve
  abonelik geri kurma dahil
- **Borsadan bağımsız yüzey** (`SharedApis`). REST tarafında sembol, ticker, emir
  defteri, işlem, mum, bakiye ve emir arayüzleri; WebSocket tarafında ticker, işlem
  ve emir defteri arayüzleri; `Discover()` ile yetenek keşfi
- **İstek limitleri.** Resmi dokümantasyondan alınan değerlerle uygulanıyor
- **Bağımlılık enjeksiyonu:** `services.AddTRCryptoBtcTurk(...)`
- **`TRCrypto.BinanceTR`.** Binance TR piyasa verisi ve hesap uçları:
  - `GetServerTimeAsync` · `GetSymbolsAsync`
  - `GetOrderBookAsync` · `GetAggregatedTradesAsync`
  - **Hesap ve emir uçları:** hesap bilgisi, emir oluşturma ve iptali, emir listesi,
    emir ayrıntısı, işlem geçmişi
  - **Kimlik doğrulama:** HMAC-SHA256 imzalama (`X-MBX-APIKEY` ve `signature`)
  - **WebSocket.** Ticker, işlem, toplu işlem, emir defteri (tam ve kademeli) ve
    mum akışları
  - **Borsadan bağımsız yüzey.** REST tarafında sembol, emir defteri, işlem, bakiye ve
    emir arayüzleri; WebSocket tarafında ticker, işlem, emir defteri ve mum arayüzleri
  - `services.AddTRCryptoBinanceTR(...)`
- **`TRCrypto.CoinTR`.** CoinTR herkese açık piyasa verisi:
  - `GetServerTimeAsync` · `GetSymbolsAsync`
  - `GetTickersAsync` · `GetOrderBookAsync` · `GetTradesAsync` · `GetKlinesAsync`
  - **WebSocket.** Ticker, emir defteri (1, 5 ve 15 kademe) ve işlem akışları
  - **Borsadan bağımsız yüzey.** REST tarafında sembol, ticker, emir defteri, işlem ve
    mum arayüzleri; WebSocket tarafında ticker, işlem ve emir defteri arayüzleri
  - **Kimlik doğrulama.** Üç parçalı kimlik bilgisi ve HMAC-SHA256 imzalama
    (`ACCESS-KEY` / `ACCESS-PASSPHRASE` / `ACCESS-SIGN` / `ACCESS-TIMESTAMP`);
    private uçlar canlı doğrulanana kadar yayımlanmadı
  - `services.AddTRCryptoCoinTR(...)`
- **Piyasa panosu örneği.** Üç borsanın Türk lirası paritelerini yan yana gösteren canlı
  ekran (`examples/TRCrypto.Examples.Dashboard`). Üçü de tek bir `ITickerSocketClient`
  ile dinlenir; abone olan kodda borsaya göre dallanma yoktur
- **Bağımlılık enjeksiyonu.** Tek çağrı hem REST hem WebSocket istemcisini kaydeder;
  socket istemcisi tekil olarak paylaşılır
- **Belgeler.** Borsa başına API anahtarı rehberi (`docs/credentials/`), resmi kaynaklı
  endpoint envanteri (`docs/vendor/`), teknik spesifikasyon ve doğrulama ekleri (`docs/spec/`)
- **Secret koruması.** `.gitignore` blokları, `gitleaks` yapılandırması, pre-commit
  kancası; kimlik bilgilerinin loglara sızmadığını doğrulayan birim testleri

### Bilinen sınırlamalar

- **BtcTurk:** kullanıcıya özel socket akışları (emir/bakiye bildirimleri) henüz yok.
  Socket girişi canlı doğrulandı, ancak mesaj gövdeleri hesapta hareket olmadan
  gelmiyor ve hiçbir yerde belgelenmemiş
- **BtcTurk:** okuma uçları ve imzalama gerçek bir hesaba karşı doğrulandı; emir
  oluşturma ve iptal, gerçek emir vermeyi gerektirdiği için bilinçli olarak ertelendi
- **Binance TR:** private uçlar canlı bir hesaba karşı çalıştırılmadı. Şema resmi
  dokümantasyondan alındı, imzalama yayımlanmış test vektörüyle doğrulandı; gerçek
  hesap doğrulaması anahtar geldiğinde yapılacak
- **Binance TR:** REST ticker yok, çünkü borsa bu veriyi anahtarsız sunmuyor. Ticker
  yalnızca WebSocket üzerinden alınabilir
- **CoinTR:** private uçlar (bakiye, emir, işlem geçmişi) yayımlanmadı. Resmi
  dokümantasyondaki imzalama tarifi çalışmıyor; kütüphanedeki şema çalışan bir
  entegrasyondan doğrulandı ama gerçek bir hesapta denenmedi
- Paribu adaptörü için uç envanteri çıkarıldı, kod yazılmadı

### Notlar

Geliştirme sırasında üç borsanın API'sinde de, resmi dokümantasyonda yer almayan
davranışlar tespit edildi; tümü `docs/spec/` ekinde (D-1…D-52) belgelendi. Öne çıkanlar:

- **BtcTurk:** `code` alanı uçlar arasında farklı tiplerde (sayı / metin) dönüyor
- **Binance TR:** `market/trades` ve `market/klines` uçları başarı koduyla **boş liste**
  döndürüyor. Hata dönmedikleri için sessizce "işlem yok" olarak okunabilirler
- **Binance TR:** tek borsa içinde üç ayrı sembol biçimi kullanılıyor (`BTC_TRY`
  REST'te, `btctry` abonelikte, `BTCTRY` akış gövdesinde)
- İki borsa zıt serileştirme ayarı gerektiriyor: BtcTurk'te alan eşleşmesi harf
  büyüklüğüne duyarsız, Binance TR'de duyarlı olmalı
- **CoinTR:** değişim oranı yüzde değil kesir olarak geliyor (`-0.00912` yüzde 0,912
  düşüş demektir) ve bütün sayısal değerler metin olarak gönderiliyor
