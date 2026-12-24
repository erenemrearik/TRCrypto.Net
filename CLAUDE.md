# TRCrypto.Net

Türkiye'deki kripto borsaları için .NET istemci kütüphaneleri. Her borsa bağımsız bir NuGet
paketidir ve [CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) üzerine iki
yüzey sunar: borsanın tüm özelliklerini veren native yüzey ve borsadan bağımsız kod
yazdıran shared yüzey.

Kütüphane gerçek para hareket ettirebilir. Buradaki kuralların çoğu bundan ya da borsaların
eksik ve yer yer yanlış dokümantasyonundan gelir.

| Ne arıyorsunuz | Nerede |
|---|---|
| Ne bitti, ne kaldı | `docs/DURUM.md` |
| Borsalar arasındaki farklar, sessiz başarısızlıklar, tasarım kararları | `docs/MIMARI.md` |
| Uç envanteri | `docs/vendor/` |
| Belgeden sapan davranışlar (D numaralı) | `docs/spec/` eki |
| Uç ekleme ve modelleme kuralları | `CONTRIBUTING.md` |
| Yayın adımları | `docs/YAYIN.md` |

## Çalışma kuralları

**Uç uydurulmaz.** Yalnızca resmi belgeden ya da canlı denemeden doğrulanan uç yazılır;
doğrulanamayan, `docs/vendor/` altında "dondurulmamış" diye işaretlenir. Tek bir ölçümden de
kural çıkarılmaz: Paribu aynı bilinmeyen parite için iki farklı hata kodu döndürüyor ve ilk
ölçüme güvenen eşleme yanlıştı (D-57).

**Başarı kodu, çalıştığı anlamına gelmez.** Bu borsalarda en sık görülen sorun, hata
dönmeyen ama yanlış ya da eksik sonuçtur: onaylanıp hiç veri göndermeyen abonelik, sessizce
kesilen liste. Yeni bir davranışta gelen verinin içeriğine de bakın. Bulunan sapma D
numarasıyla ekte belgelenir ve testle sabitlenir.

**Testin yakaladığı görülür.** Test önce yazılır ve kırmızı görülür. Kritik bir düzeltmede
düzeltme geçici olarak geri alınıp testin yeniden kırıldığı doğrulanır; geçen bir test tek
başına kanıt değildir.

**Canlı çalıştırma atlanmaz.** Birim testleri ağa çıkmaz ve sabit yanıtlara bakar. Bu
projedeki ciddi hataların çoğu, testler yeşilken canlı çalıştırmada bulundu.

**Kimlik bilgisi depoya, günlüğe ya da istisna mesajına yazılmaz.** Anahtarlar
`dotnet user-secrets` ile depo dışında tutulur. Testlerde açıkça sahte (`FAKE`) değerler
kullanılır.

**Genel API'ye söz verildi.** 1.0'dan beri kırıcı değişiklik ana sürüm demektir.
`dotnet pack` bunu denetler ve `CP` koduyla durur; hata susturulmaz, değişiklik geri alınır
ya da ana sürüm artırılır.

**Uyarı ve güvenlik denetimi susturulmaz.** Derleme, depoda hiçbir şey değişmeden de
kırılabilir: bir bağımlılığa güvenlik kaydı açılınca restore `NU190x` ile durur. Önce
bağımlılığın gerekip gerekmediğine, sonra yükseltmeye bakılır.

## Kodda görünmeyen tuzaklar

- `SharedClient` (V1) ve `SharedApi` (V2) aynı nesnenin iki ayrı arayüzüdür ve
  birleştirilmez. Aynı adlı üyeler taşırlar; birleşince kullanıcı kodu `CS0121` ile
  derlenmez.
- Paylaşılan seçenek nesnesi kurucuda `RegisterCapabilities()` ile kaydedilir. Unutulursa
  derleme ve yapısal testler geçer, ama her paylaşılan çağrı reddedilir.
- CryptoExchange.Net'te `LogSensitiveData` açık gelir ve anahtarı `Debug` günlüğüne yazar. Yeni
  adaptörün `Default` seçenekleri bunu kapatır ve `LogSecurityTests` taşır.
- Akış mesajları gövde tipine göre yönlendirilir. Yeni tip için `AddTopicMapping`
  unutulursa abonelik başarılı görünür, mesaj gelmez.
- `src/` altındaki her proje yayınlanır. Hazır olmayan adaptör `IsPackable=false` taşır;
  NuGet'e giden sürüm silinemez.
- `docs/index.html` üretilen dosyadır. Bir `.md` değişince ya da test eklenince
  `node tools/site/build.mjs` çalıştırılır, yoksa CI durur.
- `CHANGELOG.md` içindeki ilk sürüm başlığı sitede "yayındaki sürüm" olarak görünür;
  yayından önce yeni başlık açılmaz.
- Binance TR, Türkiye dışına `/not-support` sayfası döndürür. GitHub'daki canlı testleri
  atlanır; bu borsa yalnızca Türkiye'den çalıştırılarak denetlenir.

## Komutlar

```bash
dotnet build -c Release
dotnet test  -c Release --filter "FullyQualifiedName!~IntegrationTests"   # birim, ağa çıkmaz
dotnet test  -c Release --filter "FullyQualifiedName~IntegrationTests"    # canlı borsalar
node tools/site/build.mjs && node tools/site/check.mjs && node tools/audit/docs-vs-code.mjs
```

Bir işi bitti saymadan önce `verify` skill'i, CryptoExchange.Net yükseltirken
`upgrade-cryptoexchange` skill'i izlenir.

## Dil ve yazım

Commit mesajları, PR başlıkları ve dal adları İngilizce; kod yorumları, XML dokümantasyonu,
`docs/` ve kullanıcıyla konuşma Türkçedir. Commit mesajlarına `Co-Authored-By` satırı
eklenmez; proje sahibinin açık isteğidir.

Belgeler doğrudan yazılır ve kararın nedenini de söyler. Uzun tire noktalama olarak
kullanılmaz. Test sayısı, sürüm ve paket listesi elle yazılmaz; `tools/lib/facts.mjs`
bunları depodan türetir. Kullanıcıya verilen komutlar `cmd.exe` sözdizimindedir.
