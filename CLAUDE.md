# TRCrypto.Net

Türkiye'deki lisanslı kripto platformları için .NET client ekosistemi.
[JKorf/CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) 13.7.0 üzerine kuruludur.

Her borsa bağımsız bir NuGet paketidir ve iki yüzey sunar: borsanın tüm özelliklerine
erişen **native** yüzey ve `CryptoExchange.Net.SharedApis` ile borsadan bağımsız kod
yazmayı sağlayan **shared** yüzey.

Ayrıntılı durum ve yol haritası: [docs/DURUM.md](docs/DURUM.md)
Dokümantasyon sitesi: <https://erenemrearik.github.io/TRCrypto.Net/>

---

## Bu depoda çalışırken uyulacak kurallar

Aşağıdakiler tercih değil, projenin çalışma biçimidir. Her biri yaşanmış bir hatanın
sonucudur.

### 1. Endpoint uydurulmaz

Yalnızca resmi dokümantasyondan ya da canlı denemeden doğrulanmış uçlar yazılır.
Doğrulanamayan bir uç, tahmin edilerek yazılmak yerine `docs/vendor/` altında
"dondurulmamış" olarak işaretlenir.

Borsaların dokümantasyonu eksik ve zaman zaman yanlıştır. Şimdiye kadar 56 sapma tespit
edildi ve `docs/spec/` ekinde D-1 ile D-56 arasında numaralanarak belgelendi. Bir davranışı
doğrulamadan koda yazmak, bu listenin uzamasına değil, sessiz hatalara yol açar.

### 2. Sessiz başarısızlıklar en tehlikelisidir

Bu borsalarda en sık karşılaşılan sorun, hata dönmeyen ama yanlış çalışan davranışlardır:

- BtcTurk tüm ticker aboneliğinde olay adı boş bırakılırsa istek **onaylanır** ve hiç
  mesaj gelmez.
- Binance TR'de yanlış sembol biçimiyle abone olunursa bağlantı kurulur, veri akmaz.
- Binance TR'nin `market/trades` ve `market/klines` uçları başarı koduyla **boş liste**
  döndürür.
- Yönlendirme eşlemesi gövde tipine göre kayıtlıdır; yeni bir tip için kayıt unutulursa
  abonelik başarılı görünür ama mesaj ulaşmaz.
- CoinTR'de abonelik onayı hem `event` hem `arg.channel` taşır; kanal önce okunursa onay
  veri aboneliğine gider ve isteği bekleyen sorgu hiç yanıt almaz.
- CoinTR emir defteri kanalında kademe sayısı kanal adının parçasıdır; desteklenmeyen bir
  değerde ne onay ne veri gelir.
- CoinTR değişim oranını kesir olarak gönderir; doğrudan aktarmak değeri yüz kat küçük
  gösterir ve sonuç yine geçerli bir sayı olduğu için fark edilmez.
- CryptoExchange.Net 13'te paylaşılan seçenek nesneleri `SharedApiBase.SetCapabilities`
  ile kaydedilmezse desteklenen işlem türü listesi boş kalır; her paylaşılan çağrı
  reddedilir ve socket'ten veri gelmez. Derleme temizdi, birim testlerinin tamamı
  geçiyordu; hatayı canlı çalıştırma yakaladı. `CapabilityRegistration` bunu kurucuda
  yapar ve `CapabilityAssert` denetler.
- BtcTurk emir defteri `limit` ne olursa olsun en fazla 100 kademe döndürür; fazlası hata
  vermeden kesilir (D-53). 13.6'dan beri `GetSupportedDepth` bildirilen derinliğe güvenir;
  bildirilen derinlik listesi boş kalırsa istisna fırlatır. 13.7.0 göçünde derleme ve
  testlerin tamamı yeşilken bunu yeni API'nin kaynağını okumak buldu.
- Binance TR emir listesi `type` gönderilmezse geçmiş emirleri hata vermeden dışarıda
  bırakır (D-54). İstekteki `type` emir türü değil kapsamdır. Yanıt çözümleme testleri
  bunu göremez; gönderilen isteği de denetlemek gerekir.
- Paribu emir defteri tanımadığı parite için HTTP 200 ile `null` döndürür. Paribu'nun parite
  listesi ise `User-Agent` taşımayan isteği boş gövdeli 403 ile reddeder (D-55); birim
  testleri yeşilken bunu canlı test buldu.

Böyle bir davranış bulunduğunda testle sabitlenir ve testin gerçekten yakaladığı,
düzeltme geri alınarak kanıtlanır.

### 3. Test önce yazılır, sonra kanıtlanır

Yeni bir uç ya da davranış için önce fixture ve test yazılır, kırmızı olduğu görülür,
sonra uygulama yazılır. Kritik bir düzeltmede test, düzeltme geçici olarak geri alınarak
gerçekten kırmızıya döndüğü doğrulanır. Geçtiğini görmek yetmez; yakaladığını görmek
gerekir.

### 4. İki test türü ayrıdır

| Tür | Ne yapar | Ne zaman çalışır |
|---|---|---|
| Birim | Ağa çıkmaz; sabit yanıtlarla çözümleme, istek kurulumu ve doğrulama | Her PR'da |
| Canlı (`*.IntegrationTests`) | Borsanın gerçek API'sine çıkar | Haftalık zamanlanmış iş |

Canlı testler PR akışında çalıştırılmaz: borsanın istek limitini her PR için yakmamak ve
derlemeyi borsanın erişilebilirliğine bağımlı kılmamak için. Kimlik bilgisi isteyen canlı
testler anahtar tanımlı değilse atlanır, başarısız olmaz.

Binance TR Türkiye dışından gelen isteklere `/not-support` sayfası döndürür; GitHub
runner'ları yurt dışındadır. Ağa çıkan Binance TR testleri bu sayfayı görünce atlanır
(`RegionAccess`), dolayısıyla haftalık iş Binance TR'yi fiilen denetlemez. Binance TR canlı
testleri her CryptoExchange.Net yükseltmesinde **lokalde** çalıştırılır.

```bash
dotnet test -c Release --filter "FullyQualifiedName!~IntegrationTests"   # yalnizca birim
dotnet test -c Release --filter "FullyQualifiedName~IntegrationTests"    # yalnizca canli
```

### 5. Kimlik bilgileri depoya girmez

API anahtarları yalnızca `dotnet user-secrets` ile, depo dizininin tamamen dışında
saklanır. Anahtar, secret ve imza hiçbir günlük satırına, istisna mesajına ya da telemetri
alanına girmez. `.gitignore`, `.gitleaks.toml` ve pre-commit kancası bunu ayrıca korur.

Kullanıcıya kurulum anlatırken kabuğun `cmd.exe` olduğu varsayılır; PowerShell sözdizimi
çalışmaz.

### 6. Dil ayrımı

| Nerede | Dil |
|---|---|
| Commit mesajları, PR başlıkları, dal adları | İngilizce |
| Kod içi yorumlar, XML dokümantasyonu | Türkçe |
| `docs/` altındaki belgeler ve site | Türkçe |
| Kullanıcıyla konuşma | Türkçe |

**Commit mesajlarına `Co-Authored-By` satırı eklenmez.** Kullanıcı bunu açıkça istedi ve
geçmiş commit'lerden de temizletti.

### 7. Yazım biçimi

Belgeler ve site metinleri akıcı, profesyonel ve doğrudan olmalıdır. Uzun tire noktalama
olarak kullanılmaz; cümle yeniden kurulur. Teknik terimlerin içindeki kısa
çizgi (`user-secrets`, `least-privilege`) korunur.

Her belge, bir kararın **neden** verildiğini de anlatır. Bu depodaki belgelerin değeri,
borsaların dokümantasyonunun anlatmadığı şeyleri anlatmalarıdır.

---

## Yapı

```
src/TRCrypto.BtcTurk/          BtcTurk adaptörü
src/TRCrypto.BinanceTR/        Binance TR adaptörü
src/TRCrypto.CoinTR/           CoinTR adaptörü
src/TRCrypto.Paribu/           Paribu adaptörü (geliştiriliyor, yayınlanmaz)
tests/*.UnitTests/             Ağa çıkmayan testler
tests/*.IntegrationTests/      Canlı API testleri
examples/TRCrypto.Examples.Console/    Uctan uca canli dogrulama
examples/TRCrypto.Examples.Dashboard/  Uc borsali canli piyasa panosu
docs/DURUM.md                  Nerede kaldık, ne kaldı
docs/credentials/              Borsa başına API anahtarı rehberi
docs/vendor/                   Doğrulanmış uç envanteri
docs/spec/                     Teknik spesifikasyon ve D-1..D-56 doğrulama ekleri
docs/index.html                Üretilen dokümantasyon sitesi
tools/lib/facts.mjs            Depodan türetilen sayılar; site ve denetim buradan okur
tools/site/                    Siteyi üreten betikler
tools/audit/                   Doküman ve kod tutarlılık denetimi
assets/                        Logo, wordmark ve sosyal önizleme kartı
```

Her adaptör aynı iskeleti izler: `Clients/SpotApi/` altında REST ve socket istemcileri,
`Objects/Models/` altında modeller, `Objects/Internal/` altında zarf ve serileştirme,
`Enums/`, `Interfaces/`, ve kök dizinde `*Exchange`, `*Environment`, `*Errors`,
`*AuthenticationProvider`, `*ServiceCollectionExtensions`.

### Paylaşılan yüzeyin iki görünümü ayrı arayüzlerdir

Her istemci paylaşılan yüzeyi iki özellikten verir ve ikisi aynı nesneyi döndürür:

| Özellik | Arayüz | İçerik |
|---|---|---|
| `SharedClient` | `I...ApiShared` | V1: `IOrderBookRestClient`, `ITickerSocketClient` gibi toplu arayüzler |
| `SharedApi` | `I...SharedApi` | V2: `IGetOrderBookRest`, `ISubscribeTickerSocket` gibi ince taneli arayüzler |

**Bu iki arayüz birleştirilmez.** V1 ve V2 aynı adlı üyeler taşır
(`GetOrderBookOptions`, `GetOrderBookAsync`). Tek bir arayüzde birleşirlerse
`SharedClient.GetOrderBookAsync(...)` gibi doğrudan çağrılar belirsizleşir ve kullanıcı
kodu derlenmez. Bu bir kez oldu ve yayından hemen önce yakalandı;
`SharedClient_ve_SharedApi_uyelerine_dogrudan_erisilebilir` testi derlendiği sürece
kırılma geri gelmemiştir.

Dosya düzeni de bu ayrımı izler: `*Shared.cs` V1 uygulamasını, `*SharedV2.cs` ona delege
eden V2 katmanını taşır.

---

## Doğrulama

Bir işi tamamlandı saymadan önce şunlar çalıştırılır ve **çıktısı raporlanır**:

```bash
dotnet build -c Release          # 0 uyari, 5 hedef platform
dotnet test  -c Release          # tum testler yesil
node tools/site/build.mjs        # dokuman degistiyse site yeniden uretilir
node tools/site/check.mjs        # markdown isleyicisi dogrulanir
node tools/audit/docs-vs-code.mjs  # dokumanlar kodla tutarli mi
```

Uyarılar hata sayılır (`TreatWarningsAsErrors`). Beş hedef platform vardır:
`net8.0`, `net9.0`, `net10.0`, `netstandard2.0`, `netstandard2.1`.

### Derleme, kod değişmeden de kırılabilir

`TreatWarningsAsErrors` NuGet güvenlik denetimini de kapsar. Bir bağımlılık için yeni bir
güvenlik danışma kaydı yayınlandığında restore `NU1902` üretir ve derleme durur. Depoda
hiçbir şey değişmemiş olsa bile.

Bu bir kez yaşandı: `Microsoft.SourceLink.GitHub` 8.0.0'ın bağımlılığı olan
`Microsoft.Build.Tasks.Git` 8.0.0 için kayıt açıldı ve gece boyunca yeşil olan derleme
sabah kırmızıya döndü. Çözüm sürümü yükseltmek değil, paketi tamamen kaldırmak oldu:
.NET 8'den beri SourceLink SDK'nın içinde geliyor ve ayrı paket yalnızca ikinci bir sürüm
zinciri yaratıyordu.

Böyle bir hatada sıra şudur: önce bağımlılığa gerçekten ihtiyaç var mı diye bakılır,
sonra yükseltme denenir. Denetimi susturmak son çaredir ve gerekçesi yazılır.

### Kütüphane yükseltmesi canlı doğrulamadan bitmez

CryptoExchange.Net yükseltmeleri bir uyumluluk dalında (`compat/cryptoexchange-X.Y.Z`)
yapılır ve şu üçü geçmeden ana dala alınmaz: derleme, birim testleri ve
`examples/TRCrypto.Examples.Console`'un üç borsaya karşı canlı çalışması.

Üçüncüsü süs değildir. 13.1.0 göçünde derleme temizdi ve birim testlerinin tamamı
geçiyordu, ama canlı örnek her paylaşılan çağrının reddedildiğini gösterdi. Birim
testleri yapıyı denetler; bir isteğin gerçekten doğrulamadan geçip borsaya ulaştığını
yalnızca canlı çalıştırma gösterir.

Maliyet de ilk derleme çıktısından tahmin edilmez. Derleyici ilk hata dalgasında durur;
13.1.0'da ilk deneme "12 dosya, 32 hata" gösterdi, gerçek iş üç dalga sonra ortaya çıktı.

### Microsoft.Extensions sürümü hedef platforma göre ayrılır

CryptoExchange.Net 13.3.0'dan beri net10.0 ve netstandard2.x için Microsoft.Extensions
11'e, net8.0 ve net9.0 için 10'a bağlıdır. Geçişli sabitleme açık olduğundan
`Directory.Packages.props` içindeki sürüm kütüphanelerin her hedefine de uygulanır, bu
yüzden tek bir sürüm yazılamaz:

- Tek sürüm 10.x olursa net10.0'da istenen 11.0.0 aşağı çekilir; restore `NU1109` ile durur.
- Tek sürüm 11.0.0 olursa 11 paketleri net8.0/net9.0'ı desteklemediği için uyarı verir;
  `TreatWarningsAsErrors` derlemeyi durdurur.

Dosya bu yüzden iki koşullu grup taşır. Bu, 13.4.0 göçünde yaşandı. Bir sonraki
CryptoExchange.Net yükseltmesinde ilk bakılacak yer, paketin nuspec'indeki platform
gruplarının hâlâ aynı ayrımı yapıp yapmadığıdır.

Doküman değiştirip siteyi yeniden üretmezseniz CI derlemeyi durdurur.

### Sitedeki sayılar elle yazılmaz

Paket listesi, test sayıları, sapma sayısı, hedef platformlar ve yayınlanan sürüm
`tools/lib/facts.mjs` tarafından depodan türetilir. Site de denetim aracı da aynı modülü
okur, dolayısıyla ikisi ayrışamaz.

Bu kural bir hatanın sonucudur: giriş sayfası `template.html` içinde elle yazılıydı ve
kod ilerledikçe sessizce eskidi. Depoda üç borsa, 277 test ve yayınlanmış bir sürüm
varken site "2 borsa, 212 test, NuGet'e yayınlanmadı" diyordu. Kimse fark etmedi, çünkü
hiçbir kontrol o sayfaya bakmıyordu.

İki sonucu vardır:

1. **Test eklemek siteyi de değiştirir.** Test sayısı giriş sayfasında görünür, bu
   yüzden test ekledikten sonra `node tools/site/build.mjs` çalıştırmak gerekir. CI
   aksi halde durur. Rahatsız edici değil, istenen davranış budur: sayı tek yerden
   gelirse yanlış olamaz.
2. **Yeni bir `.md` dosyası siteye eklenmek zorundadır.** Denetim aracı depodaki tüm
   markdown dosyalarını tarar; sitede olmayan her dosya için `tools/audit` içindeki
   dışarıda bırakma listesine gerekçe yazılmalıdır.

---

## Borsalar arasındaki farklar

Bu farklar ADR-003'ün ("her borsa bağımsız adaptör") gerekçesidir. Tek bir ortak
uygulamaya indirgenemezler.

| | BtcTurk | Binance TR | CoinTR |
|---|---|---|---|
| Sembol biçimi | `BTCTRY` | REST'te `BTC_TRY`, abonelikte `btctry`, akışta `BTCTRY` | `BTCTRY` |
| Başarı göstergesi | `success` alanı | `code == 0` | `code == "00000"`, metin |
| Hata mesajı alanı | `message` | `msg`, emir oluşturmada `message` | `msg` |
| Kimlik bilgisi | anahtar + secret | anahtar + secret | anahtar + secret + **parola** |
| Secret | Base64, çözülerek kullanılır | Ham metin, çözülmez | Ham metin, çözülmez |
| İmzalanan değer | anahtar + zaman damgası | sorgu dizesi | zaman damgası + metot + **yol** + sorgu + gövde |
| İmza kodlaması | Base64 | Onaltılık | Base64 |
| İmza başlıkları | `X-PCK`, `X-Stamp`, `X-Signature` | `X-MBX-APIKEY` ve `signature` parametresi | `ACCESS-KEY`, `ACCESS-PASSPHRASE`, `ACCESS-SIGN`, `ACCESS-TIMESTAMP` |
| Alan eşleşmesi | Harf büyüklüğüne **duyarsız** olmalı | Harf büyüklüğüne **duyarlı** olmalı | Harf büyüklüğüne **duyarlı** olmalı |
| Emir durumu | Metin | Sayı | Metin |
| REST ticker | Var | Yok, yalnızca WebSocket | Var |
| Değişim oranı | Yüzde | Yüzde | **Kesir**, yüzde değil |
| Sayısal değerler | Karışık | Karışık | **Hepsi metin** |
| Zaman toleransı | Geniş | `recvWindow` varsayılan 5000 ms | Belgelenmedi |

Paribu bu tabloya üçüncü bir biçim ekler: `btc_tl`. Türk lirasını `TRY` değil **`TL`**
olarak yazan tek borsadır, sembolleri küçük harflidir ve imza yükü zaman damgası, sorgu
dizesi ve gövdenin birleşimidir. Ayrıntı: `docs/vendor/paribu-capabilities.md`.

Son satır pratikte önemlidir: birkaç saniyelik saat kayması BtcTurk'te sorun çıkarmazken
Binance TR'de tüm imzalı istekleri reddettirir. `ServerTimeIntegrationTests` bunu her
çalıştırmada ölçer.

---

## Şu an nerede

**BtcTurk** REST, WebSocket, kimlik doğrulama ve shared yüzey tamamlandı; okuma uçları
gerçek bir hesaba karşı doğrulandı.

**Binance TR tamamlandı**: piyasa verisi, WebSocket, imzalama, hesap ve emir uçları ile
kullanıcı akışı. Dokümante edilmiş 24 uçtan 14'ü uygulandı. Kalan 10'un 6'sı çekim ve
yatırma (ADR-007), 3'ü kaldırılmak üzere deprecated edilmiş eski kullanıcı akışı uçları,
1'i borsanın boş döndürdüğü işlem ucu.

İmzalama ve okuma uçları (hesap, emir sorgulama, işlem geçmişi) 24 Aralık 2026'da canlı bir
hesapta doğrulandı. Önceki `3702` reddinin nedeni şema değil anahtar çiftiydi (D-46). Emir
verme, iptal ve kullanıcı akışı canlı denenmedi.

**CoinTR** herkese açık yüzeyi tamamlandı: altı REST ucu, üç WebSocket kanalı ve
paylaşılan okuma yüzeyi, hepsi canlı doğrulandı. Private uçlar yayımlanmadı; resmi
dokümantasyondaki imzalama tarifi çalışmıyor, kütüphanedeki şema çalışan bir
entegrasyondan doğrulandı ama gerçek bir hesapta denenmedi.

**Paribu** geliştiriliyor. Herkese açık dört REST ucu ve paylaşılan okuma yüzeyi yazıldı ve
canlı doğrulandı; sırada V2 akışları var. İmzalama belgeden yazıldı, gerçek bir hesapta
denenmedi. Paket `IsPackable=false` ile yayından uzak tutulur: yayın işi `src/` altındaki
her projeyi paketler ve NuGet'e giden bir sürüm silinemez. Envanter:
`docs/vendor/paribu-capabilities.md`.

Platform sırası: BtcTurk, Binance TR, CoinTR, Paribu. Önceki planda yer alan Bitexen ve
ICRYPEX şimdilik kapsam dışıdır.

Temel kütüphane CryptoExchange.Net 13.7.0. Paylaşılan istemciler V1 arayüzlerini korur
ve 13'ün ince taneli V2 arayüzlerini de uygular; V2 üyeleri V1 uygulamasına delege eder.
V1'e `SharedClient`, V2'ye `SharedApi` üzerinden erişilir.
Göçün bulguları `docs/spec/` ekinde E.13'te.

Üç paket de NuGet'te ilk kararlı sürümle yayında: `1.0.0`. Önceki sürümler
`0.2.0-preview.1` (6 Ekim 2026) ve `0.1.0-preview.1` (8 Eylül 2026). Yeni bir sürüm
çıkarmanın adımları `docs/YAYIN.md` içinde.

1.0 ile genel API'ye söz verildi: kırıcı değişiklik ana sürüm demektir. `dotnet pack`
paketi `PackageValidationBaselineVersion` ile karşılaştırır ve kırıcı bir değişiklikte
`CP` koduyla durur; bu hata susturulmaz. Her yayından sonra taban sürüm güncellenir.
Yayın Trusted Publishing ile yapılır; depoda API anahtarı saklanmaz ve `nuget`
environment'ı onay ister. Ayrıntı: `.github/workflows/release.yml`.
