# API Kimlik Bilgileri

Bu klasör, TRCrypto ile bir Türk kripto borsasına bağlanmak için gereken API anahtarlarının
**nasıl alınacağını, saklanacağını ve kullanılacağını** anlatır.

İki okuyucu kitlesi için yazılmıştır:

- **Kütüphaneyi kullanan geliştirici:** kendi hesabını kendi uygulamasına bağlayacak kişi
- **TRCrypto'ya katkı veren geliştirici:** private endpoint testlerini çalıştıracak kişi

| Borsa | Rehber | Anahtar ne zaman gerekir |
|---|---|---|
| BtcTurk | [btcturk.md](btcturk.md) | Hesap ve emir uçları için gerekir |
| Binance TR | [binance-tr.md](binance-tr.md) | Hesap ve emir uçları için gerekir |
| CoinTR | [cointr.md](cointr.md) | Bu sürümde anahtar kullanan uç yok |
| Paribu | henüz yok | Hesap ve emir uçlarıyla birlikte yazılacak |
| Bitlo | henüz yok | Hesap ve emir uçlarıyla birlikte yazılacak |

---

## Önce şunu bilin: çoğu şey için anahtar GEREKMEZ

Piyasa verisi (fiyat, emir defteri, işlemler, pariteler) **herkese açıktır**. Bunlar için
API anahtarı oluşturmanıza gerek yoktur:

```csharp
var client = new BtcTurkRestClient();          // kimlik bilgisi yok
var ticker = await client.SpotApi.ExchangeData.GetTickerAsync("BTCTRY");
```

Anahtar yalnızca **hesabınıza özel** işlemler için gerekir: bakiye görüntüleme, emir verme,
emir iptali, işlem geçmişi.

---

## Altın kural: en az yetki (least privilege)

Bir API anahtarı, verdiğiniz izinlerin tamamını yapabilen bir vekildir. Anahtar sızarsa,
verdiğiniz her izin saldırganın eline geçer.

> ### ⚠️ Çekim (Withdrawal / Para Çekme) iznini AÇMAYIN
>
> TRCrypto hiçbir özelliği için çekim iznine ihtiyaç duymaz. Çekim izni olan bir anahtar
> sızarsa **varlıklarınız geri alınamaz biçimde transfer edilebilir**. Sızan bir okuma
> anahtarı can sıkıcıdır; sızan bir çekim anahtarı paranızı kaybettirir.

Yapmanız gereken:

- Yalnızca ihtiyacınız olan izinleri işaretleyin
- **IP allow-list'i mutlaka doldurun** ki anahtar başka bir IP'den kullanılamasın
- Emir denemeleri için ana hesabınızı değil, **ayrı ve düşük bakiyeli bir hesap** kullanın
- Anahtarları düzenli aralıklarla yenileyin
- Farklı ortamlar (geliştirme / üretim) için **ayrı anahtarlar** kullanın

---

## Anahtarlarınızı nerede saklamalısınız

### ❌ Asla

- Kaynak koda gömmek (`new BtcTurkCredentials("abc123", "xyz")`)
- `appsettings.json` içine yazıp commit etmek
- Slack/WhatsApp/e-posta ile göndermek
- Ekran görüntüsü veya log çıktısı paylaşırken maskelememek

> Bir secret git geçmişine bir kez girerse, dosyayı silmek yetmez, çünkü geçmişte kalır.
> Tek doğru çözüm **anahtarı borsada iptal edip yenisini oluşturmaktır**.

### ✅ Yerel geliştirmede: `dotnet user-secrets`

Değerler proje klasörünün **tamamen dışında**, kullanıcı profilinizde düz metin olarak
saklanır. Depoda bulunmadıkları için yanlışlıkla commit edilemezler.

```bash
cd <projeniz>
dotnet user-secrets init
dotnet user-secrets set "BtcTurk:ApiKey"    "buraya-public-key"
dotnet user-secrets set "BtcTurk:ApiSecret" "buraya-base64-secret"
```

Okuma:

```csharp
var config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var credentials = new BtcTurkCredentials(
    config["BtcTurk:ApiKey"]!,
    config["BtcTurk:ApiSecret"]!);
```

Bu deponun canlı testlerini çalıştıracaksanız `init` gerekmez; ilgili
`tests/TRCrypto.<Borsa>.IntegrationTests` klasöründe yalnızca `set` komutlarını verin.

### ✅ Alternatif: ortam değişkenleri

Canlı testler `BTCTURK_API_KEY` gibi ortam değişkenlerini de okur; adların listesi
[`.env.example`](../../.env.example) dosyasındadır.

> Hiçbir kod `.env` dosyasını kendiliğinden okumaz. Bu biçimi kullanıyorsanız değerleri
> kabuğunuzun ya da aracınızın ortama yüklemesi gerekir.

### ✅ CI ortamında: GitHub Actions Secrets

Repository → Settings → Secrets and variables → Actions. Değerler ortam değişkeni olarak
inject edilir; test kodu `IConfiguration` üzerinden okur, böylece yerel ve CI'da **aynı
kod yolu** çalışır.

### ✅ Üretimde

Azure Key Vault, AWS Secrets Manager, HashiCorp Vault veya platformunuzun secret store'u.

---

## Uygulamaya bağlama (DI)

```csharp
// Tek çağrı hem REST hem WebSocket istemcisini kaydeder; kimlik bilgisi ikisine de uygulanır.
builder.Services.AddTRCryptoBtcTurk(options =>
{
    options.ApiCredentials = new BtcTurkCredentials(
        builder.Configuration["BtcTurk:ApiKey"]!,
        builder.Configuration["BtcTurk:ApiSecret"]!);
});

// Kullanim: client yeniden kullanilabilir, her istek icin yenisini OLUSTURMAYIN
public sealed class PortfolioService(IBtcTurkRestClient client)
{
    public async Task<decimal?> GetTryBalanceAsync(CancellationToken ct = default)
    {
        var result = await client.SpotApi.Account.GetBalancesAsync(ct);
        if (!result.Success)
            return null;
        return result.Data.FirstOrDefault(b => b.Asset == "TRY")?.Free;
    }
}
```

---

## Günlüklerde ne görünür

Secret, API anahtarı, imza, parola ve dinleme tokeni hiçbir günlük düzeyinde yazılmaz. Birim
testleri en ayrıntılı düzeyi yakalayıp bunu her borsa için denetler. `ToString()` da kimlik
bilgisinin maskeli bir gösterimini döndürür.

> [!WARNING]
> **`1.0.0` ve önceki sürümler** `Debug` ve `Trace` düzeyinde API anahtarını ve imzayı
> yazıyordu; secret'ı yazmıyordu. `1.0.1`'e yükseltin. Eski `Debug` günlüklerini paylaştıysanız
> silin ve anahtarı yenileyin.

Korumayı `LogSensitiveData` seçeneği sağlar ve kapalı gelir. Açarsanız istek başlıkları, sorgu
ve ham yanıtlar yeniden yazılır. Yalnızca yerelde, sorun ararken açın ve çıktıyı paylaşmadan
önce temizleyin:

```csharp
var client = new BtcTurkRestClient(options => options.LogSensitiveData = true);
```

---|---|
| Secret | Kütüphane hiçbir günlük satırına yazmaz |
| API anahtarı ve imza | `Debug` ve `Trace` düzeyinde **görünür** |

Temel kütüphane CryptoExchange.Net, giden isteğin başlıklarını ve sorgu dizesini `Debug`
düzeyinde yazar. Anahtar ve imza bu alanlarda taşındığı için günlüğe girer. İmza kısa sürede
geçersizleşir ve secret olmadan yenisi üretilemez, ama anahtar hesabınızı tanımlar.

- Üretimde günlük düzeyini `Information` ya da üstünde tutun
- `Debug` çıktısını paylaşmadan önce anahtarı ve imzayı silin

Kimlik bilgisi nesnesini yanlışlıkla yazdırmak güvenlidir: `ToString()` maskeli bir değer
döndürür. Bunu BtcTurk için birim testleri denetler.

---

## Anahtarım sızdıysa ne yapmalıyım?

1. **Derhal** borsanın panelinden anahtarı silin (dakikalar önemlidir)
2. Hesap hareketlerinizi kontrol edin
3. Yeni anahtar oluşturun, IP allow-list'i doldurun
4. Sızıntı git geçmişindeyse: anahtar zaten iptal edildiği için geçmişi temizlemek
   ikincil önceliktir, ama repo herkese açıksa `git filter-repo` ile temizleyin

---

## Sorun giderme

| Belirti | Olası neden |
|---|---|
| İmza geçersiz / yetkisiz | Secret Base64 ise decode edilmemiş olabilir; anahtar/secret yer değiştirmiş olabilir |
| İstek reddedildi, anahtar doğru | IP allow-list'te bulunduğunuz IP yok |
| Zaman damgası hatası | Sistem saatiniz kaymış; NTP ile senkronize edin |
| İzin hatası | Anahtarda ilgili izin işaretli değil |
| Bakiye boş dönüyor | Anahtar farklı bir hesaba ait olabilir |
