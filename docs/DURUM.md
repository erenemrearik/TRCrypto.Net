# Proje Durumu

> **Son güncelleme:** 24 Aralık 2026
>
> Projeye ara verip dönen ya da yeni katılan biri için özet. Sürüm sürüm ne değiştiği
> [değişiklik günlüğünde](../CHANGELOG.md), tasarım kararları [MIMARI.md](MIMARI.md) içindedir.

---

## Özet

Üç paket NuGet'te kararlı sürümde: `1.0.1`. Paribu ve Bitlo geliştiriliyor.

| Borsa | Piyasa verisi | WebSocket | Hesap ve emir | Kullanıcı akışı | NuGet |
|---|---|---|---|---|---|
| BtcTurk | ✅ | ✅ | ✅ emir verme canlı denenmedi | yok | `1.0.1` |
| Binance TR | ✅ | ✅ | ✅ emir verme canlı denenmedi | ✅ canlı denenmedi | `1.0.1` |
| CoinTR | ✅ | ✅ | yayımlanmadı | yok | `1.0.1` |
| Paribu | ✅ | ✅ | yok | yok | yayınlanmadı |
| Bitlo | ✅ | yok | yok | yok | yayınlanmadı |

Temel kütüphane CryptoExchange.Net 13.7.0. Bitexen ve ICRYPEX şimdilik kapsam dışıdır.

---

## Neler canlı doğrulandı

"Tamamlandı" ile "canlı denendi" aynı şey değildir. Ayrım aşağıdadır.

| Yüzey | Durum |
|---|---|
| BtcTurk, Binance TR, CoinTR ve Paribu'nun herkese açık REST uçları ve akışları | ✅ Doğrulandı |
| Bitlo'nun herkese açık REST uçları | ✅ 24 Aralık 2026 |
| BtcTurk imzalama, bakiye, emir ve işlem okuma | ✅ Gerçek hesapta, 26 Ağustos 2026 |
| Binance TR imzalama, hesap, emir ve işlem okuma | ✅ Gerçek hesapta, 24 Aralık 2026 |
| BtcTurk ve Binance TR'de emir verme ve iptal | Denenmedi; gerçek emir gerektirir |
| Binance TR kullanıcı akışı | Denenmedi; hesapta emir hareketi gerektirir |
| CoinTR, Paribu ve Bitlo imzalama | Denenmedi; hesap ve anahtar gerektirir |

Denenmeyen emir uçları **paylaşılan yüzeyde bildirilir**: `Discover()` BtcTurk ve Binance
TR için emir verme ve iptali de raporlar. CoinTR'nin private uçları ise hiç yayımlanmadı.
Resmi belgedeki imzalama tarifi çalışmadığı için şema çalışan bir entegrasyondan alındı ve
gerçek bir hesapta denenmeden kullanıcıya sunulmayacak.

---

## Son doğrulama

24 Aralık 2026, CryptoExchange.Net 13.7.0:

```
dotnet build -c Release   →  0 uyari, 0 hata, 5 hedef platform
birim testleri            →  421/421 birim
canli testler             →  Binance TR 20/20, Paribu 11/11, Bitlo 10/10
                             BtcTurk'un kimlik isteyen 8 testi bu kosuda calistirilmadi
```

Örnek uygulama, üç yayınlanmış borsaya kimlik bilgisi olmadan uçtan uca bağlanır:

```bash
dotnet run --project examples/TRCrypto.Examples.Console
```

Son bölümü projenin varlık nedenini gösterir: tek bir `SharedSymbol` ile üç borsadan fiyat
okunur ve çağıran kod hiçbir borsanın sembol biçimini görmez.

---

## Sırada ne var

**1. Paribu hesap ve emir uçları.** Herkese açık yüzey tamamlandı. İmzalama belgeden yazıldı;
uçlar, salt okunur bir anahtarla gerçek hesapta denendikten sonra eklenecek. İlk yayından
önce `TRCrypto.Paribu.csproj` içindeki `IsPackable=false` kaldırılır.

**2. Bitlo akışları ve hesap uçları.** Herkese açık REST yüzeyi tamamlandı. Akış STOMP
protokolünü kullanıyor ve mesaj gövdeleri belgelenmemiş; önce canlı ölçülecek. Hesap uçları için
API anahtarı Bitlo müşteri desteğinden isteniyor.

**3. CoinTR private uçları.** Bakiye, emir ve işlem geçmişi, imzalama gerçek bir hesapta kabul
edildiğinde açılır.

**4. Toplu paket.** `TRCrypto.Clients`, bütün adaptörleri tek bağımlılıkla getirecek. Kodu
yazılmadı.

**5. BtcTurk kullanıcı akışı.** Giriş çalışıyor, ama emir ve bakiye mesajlarının gövdesi hiçbir
yerde belgelenmemiş ve yalnızca hesapta emir hareketi olduğunda geliyor. Alan adlarını
tahmin etmek yerine bekletiliyor. Öğrenmenin iki yolu var:

| Yol | Risk |
|---|---|
| Piyasadan uzak bir limit emri verip iptal etmek | Emir eşleşmez, para el değiştirmez. *Al-Sat* izni gerekir |
| Gerçekten eşleşen bir emir | Para hareket eder, komisyon ödenir. Ayrı ve düşük bakiyeli hesap gerekir |

**6. Paylaşılan katmanı JKorf düzenine taşımak (isteğe bağlı).** JKorf'un kütüphaneleri
paylaşılan kodu ayrı bir sınıfta tutar, bizde API istemcisinin içindedir. Doğru çalışıyor ve
testlerle denetleniyor; CryptoExchange.Net bu yolu zorunlu kılarsa gündeme gelir.

---

## Bilinen eksikler

| Konu | Neden |
|---|---|
| Binance TR REST ticker | Borsa anahtarsız sunmuyor; veri WebSocket üzerinden gelir |
| Binance TR REST mum verisi | Borsa başarı koduyla boş liste döndürüyor; akış çalışıyor |
| BtcTurk işlem vergisi | `SharedUserTrade` vergiyi taşıyamıyor; native modelde bulunur |
| Çekim ve yatırma | Bilinçli olarak kapsam dışı (ADR-007) |

---

## Açık konular

### Haftalık canlı iş

**Zamanlayıcı durdu.** İş 19 Ekim 2026'dan beri kendiliğinden çalışmıyor; elle
tetiklendiğinde çalışıyor. 28 Kasım'daki işler GitHub hesabının fatura kilidi yüzünden
başlamamıştı; kilit kalktıktan sonra da zamanlama geri gelmedi. En olası neden bu kilit, ama
GitHub bunu doğrulayan bir kayıt göstermiyor. Zamanlama satırı değiştirildi, çünkü GitHub iş
dosyası `main` üzerinde değişince zamanlamayı yeniden kaydeder. Düzeldiği, 28 Aralık 2026
Pazartesi çalışmasıyla anlaşılacak.

**Binance TR burada denetlenemiyor.** Borsa Türkiye dışına `/not-support` sayfasını döndürür
ve GitHub'ın makineleri yurt dışındadır. Testler bu sayfayı tanıyıp gerekçesiyle atlanır; başka
her hata testi kırar. Bu borsa her CryptoExchange.Net yükseltmesinde Türkiye'den, yerelde
denetlenir. Kalıcı çözüm Türkiye'de çalışan bir self-hosted runner'dır.

**Kimlik isteyen testler de atlanıyor.** Depoda borsa anahtarı için GitHub secret'ı tanımlı
değil. İş bu haliyle BtcTurk'ün canlı davranışını denetlemiyor, çünkü bu borsanın canlı
testlerinin tamamı anahtar ister.

### Geliştirme makinesinin saati

Makinenin saati sunuculardan yaklaşık 1,8 saniye sapıyor. Binance TR'nin 5 saniyelik penceresi
içinde kalıyor; sapma büyürse imzalı istekler reddedilir. `ServerTimeIntegrationTests` bunu
her çalıştırmada ölçer.

---

## Belgeler

| Dosya | İçerik |
|---|---|
| [MIMARI.md](MIMARI.md) | Borsa farkları, sessiz başarısızlıklar, tasarım kararları |
| [credentials/](credentials/) | Borsa başına API anahtarı alma ve güvenli saklama |
| [vendor/](vendor/) | Doğrulanmış uç envanterleri |
| [spec/](spec/) | Başlangıç spesifikasyonu ve doğrulama ekleri (D-1…D-58) |
| [YAYIN.md](YAYIN.md) | NuGet'e yeni sürüm çıkarma |
| [CONTRIBUTING.md](../CONTRIBUTING.md) | Depoyu kurma ve uç ekleme |
