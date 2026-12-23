# Yayın Rehberi

Bu belge yeni bir sürümü NuGet'e çıkarmanın adımlarını anlatır. Yayın hattı tek seferlik
kuruldu; her sürümde yapılacak iş, bir etiket atmak ve GitHub'da onay vermektir.

Komutlar `cmd.exe` içinde çalışır.

---

## Bir kez kuruldu, tekrar gerekmez

Yayın **Trusted Publishing** ile yapılır. Depoda saklanan bir API anahtarı yoktur: GitHub
kısa ömürlü bir kimlik belgesi üretir, NuGet onu kayıtlı politikayla doğrular ve bir saat
geçerli, tek kullanımlık bir anahtar döndürür.

İki yerde yapılandırma vardır. İkisi de yerinde durduğu sürece dokunmanız gerekmez.

| Yer | Ayar | Değer |
|---|---|---|
| nuget.org → Trusted Publishing | Repository Owner | `erenemrearik` |
| | Repository | `TRCrypto.Net` |
| | Workflow File | `release.yml` |
| | Environment | `nuget` |
| | Glob Pattern | `TRCrypto.*` |
| GitHub → Settings → Environments | Ortam adı | `nuget` |
| | Required reviewers | siz |

> [!WARNING]
> Ortam adı iki tarafta da tam olarak `nuget` olmalıdır. Biri değişirse NuGet anahtar
> vermez ve yayın adımı hata verir. Hata mesajı politikanın eşleşmediğini söyler ama
> hangi alanın eşleşmediğini söylemez; ilk bakılacak yer bu tablodur.

---

## Her sürümde

### 1. Sürüm numarasına karar verin

1.0.0 ile genel API'ye söz verildi. Sürüm numarası bu sözü taşır:

| Değişiklik | Sürüm | Örnek |
|---|---|---|
| Hata düzeltmesi, genel API aynı | yama | `1.0.0` → `1.0.1` |
| Yeni uç ya da özellik, mevcut kod kırılmıyor | minör | `1.0.0` → `1.1.0` |
| Mevcut kod kırılıyor ya da CryptoExchange.Net ana sürümü değişti | **ana** | `1.0.0` → `2.0.0` |

Kırıcı bir değişikliği gözden kaçırmak mümkün değildir: `dotnet pack` paketi
`src/Directory.Build.props` içindeki `PackageValidationBaselineVersion` sürümüyle
karşılaştırır ve kaldırılan ya da imzası değişen her genel üye için `CP` koduyla durur.
Bu durumda ya değişiklik geri alınır ya da ana sürüm artırılır; denetim susturulmaz.

Bir sürümü kararlı yayından önce denemek için sona `-rc.N` eklenir (`1.1.0-rc.1`).
Etiketinde kısa çizgi olan her sürüm NuGet'te ve GitHub'da otomatik olarak ön sürüm
işaretlenir ve `--prerelease` olmadan kurulmaz.

> [!IMPORTANT]
> NuGet'te yayınlanan bir sürüm **silinemez**, yalnızca listeden kaldırılabilir. Aynı
> numara bir daha kullanılamaz. Emin değilseniz önce `-rc.N` ile çıkarın.

### 2. Değişiklik günlüğünü güncelleyin

`CHANGELOG.md` içindeki ilk başlık yayınlanacak sürüm olur:

```markdown
## [1.1.0] - 14 Ocak 2027
```

Bu başlık önemlidir: sitenin giriş sayfası yayınlanan sürümü buradan okur. Başlık
`[Yayınlanmadı]` kaldıkça site "henüz yayınlanmadı" der.

### 3. Sürüm numarasını belgelere yazın

Kurulum notlarında sürüm geçer ve paket README'leri NuGet'e paketin içinde gider:

- `README.md` ve `README.en.md`
- `src/TRCrypto.BtcTurk/README.md`, `src/TRCrypto.BinanceTR/README.md`,
  `src/TRCrypto.CoinTR/README.md`
- `Directory.Build.props` içindeki `VersionPrefix` (etiket zaten sürümü belirler; bu
  yalnızca yerel derlemelerin doğru numarayı göstermesi içindir)

Unutursanız sorun değil: denetim aracı README'lerdeki sürümün değişiklik günlüğüyle
aynı olmasını zorunlu tutar ve CI durur.

### 4. Doğrulayın

```cmd
dotnet build -c Release
dotnet test -c Release --filter "FullyQualifiedName!~IntegrationTests"
node tools/site/build.mjs
node tools/site/check.mjs
node tools/audit/docs-vs-code.mjs
dotnet run --project examples/TRCrypto.Examples.Console -c Release
```

Sonuncusu canlı borsalara bağlanır ve en çok atlanan adımdır. Atlamayın: 0.2.0
hazırlanırken derleme ve testlerin tamamı geçtiği halde her paylaşılan çağrının
reddedildiğini yalnızca bu adım gösterdi.

### 5. Commit'leyip gönderin, CI'ın yeşil olmasını bekleyin

```cmd
git add -A
git commit -m "Prepare 1.1.0"
git push origin main
```

CI üç iş çalıştırır: derleme ve test, dokümantasyon sitesi, secret taraması. Üçü yeşil
olmadan etikete geçmeyin. Durum: <https://github.com/erenemrearik/TRCrypto.Net/actions>

### 6. Etiketi atın

```cmd
git tag -a v1.1.0 -m "TRCrypto.Net 1.1.0"
git push origin v1.1.0
```

Etiketin başında `v` olmalıdır; yayın akışı yalnızca `v*.*.*` biçimindeki etiketlerde
başlar.

### 7. GitHub'da onay verin

Etiket gönderilince **Release** akışı başlar: derler, birim testlerini çalıştırır, üç
paketi ve sembol paketlerini üretir. Sonra **NuGet'e yayinla** işi sizin onayınızda durur.

1. <https://github.com/erenemrearik/TRCrypto.Net/actions> adresinde **Release** çalışmasını
   açın
2. Sarı **Review deployments** düğmesine basın
3. `nuget` kutusunu işaretleyip **Approve and deploy** deyin

Onaylamadan hiçbir şey nuget.org'a gitmez. Onaydan önce **Paket icerigini dogrula**
adımına bakabilirsiniz; üç paketin içindeki beş platform klasörünü ve README'yi listeler.

### 8. Yayını doğrulayın

Paketler önce doğrulamadan geçer (imza ve zararlı yazılım taraması). İlk 10 ile 20 dakika
paket sayfası açılmayabilir ve `dotnet add package` sürümü bulamayabilir; bu normaldir.

Yayın tamamlandığında depoya bakmayan ayrı bir klasörde deneyin:

```cmd
mkdir %TEMP%\trcrypto-dogrulama
cd %TEMP%\trcrypto-dogrulama
dotnet new console
dotnet add package TRCrypto.BtcTurk
dotnet add package TRCrypto.BinanceTR
dotnet add package TRCrypto.CoinTR
```

Kararlı bir sürümde `--prerelease` **kullanmayın**: bu adımın amacı, kullanıcının yazacağı
komutun yeni sürümü bulduğunu görmektir. `-rc.N` sürümlerinde `--prerelease` gerekir.

Paketler: <https://www.nuget.org/profiles/arikerenemre>

### 9. Durum belgelerini ve doğrulama tabanını güncelleyin

`docs/DURUM.md` ve `CLAUDE.md` içinde sürümün yayında olduğunu yazın.

`src/Directory.Build.props` içindeki `PackageValidationBaselineVersion` değerini az önce
yayınlanan sürüme çekin. Unutulursa bir sonraki yayın eski bir sürümle karşılaştırılır ve
bu sürümde eklenip sonra kaldırılan bir üye fark edilmez. `-rc.N` sürümleri taban
yapılmaz; taban her zaman kararlı bir sürümdür.

1.0.0 yayınından sonra `src/TRCrypto.BinanceTR/CompatibilitySuppressions.xml` de silinir.
Dosya yalnızca 1.0'dan önce bilerek yapılan `GetOrdersAsync` ve `GetUserTradesAsync`
değişikliğini kaydeder (D-54); taban 1.0.0 olunca gerekçesi kalmaz.

Siteyi yeniden üretip commit'leyin.

---

## Sorun giderme

| Belirti | Neden ve çözüm |
|---|---|
| İşler 2 saniyede düşüyor, adımların hiçbiri çalışmamış | GitHub hesabı fatura nedeniyle kilitli; iş kaydında "account is locked due to a billing issue" yazar. Yayın da Actions üzerinde çalıştığı için kilit kalkmadan NuGet'e hiçbir şey gitmez. GitHub, Settings, Billing bölümünden çözülür |
| `dotnet pack` `CP0002`, `CP0009` gibi bir hatayla durdu | Taban sürüme göre kırıcı bir API değişikliği var. Değişikliği geri alın ya da ana sürümü artırın; yukarıdaki 1. adım |
| CI kod değişmeden kırmızıya döndü, `NU1902` | Bir bağımlılık için yeni güvenlik kaydı açıldı. Önce bağımlılığın gerekli olup olmadığına, sonra yükseltmeye bakılır. Ayrıntı `CLAUDE.md` içinde |
| **NuGet oturumu (OIDC)** adımı hata verdi | NuGet politikası eşleşmedi. Yukarıdaki tablodaki dört alanı kontrol edin, en sık neden ortam adı |
| Yayın adımı yeşil ama yeni sürüm yok | Aynı numara daha önce yayınlanmış. Akış `--skip-duplicate` kullanır, bu yüzden hata vermeden atlar. Yeni bir numara seçin |
| Onay düğmesi hiç çıkmadı | GitHub'daki `nuget` ortamı silinmiş ya da onaylayıcı listesi boş |
| Paket sayfası 404 | Doğrulama sürüyor; 20 dakika bekleyin |
| Yanlış sürüm yayınlandı | Silinemez. nuget.org'da paketin **Manage** sayfasından listeden kaldırın ve düzeltilmiş yeni bir sürüm çıkarın |

---

## Akışın kendisi

Yayın akışı `.github/workflows/release.yml` dosyasıdır. Değiştirirseniz dikkat edilecek
iki şey var: dosya adı NuGet politikasında yazılıdır, ve yayın işinin `environment: nuget`
satırı onay kapısının kendisidir. İkisi de sessizce bozulabilir.
