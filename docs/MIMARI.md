# Mimari ve Borsa Farkları

Bu belge kodun neden böyle kurulduğunu anlatır. Dört borsanın farklarını, hata vermeden
yanlış çalışan davranışları ve bir katkıcıyı şaşırtabilecek tasarım kararlarını toplar.

Uçların ayrıntısı [uç envanterlerinde](vendor/), her bulgunun ölçümü
[spesifikasyonun ekindedir](spec/TRCrypto-teknik-spesifikasyon-v1.0.md).

---

## Her borsa neden ayrı bir adaptör

Borsalar aynı işi yapar ama neredeyse hiçbir ayrıntıda anlaşmaz. Ortak bir uygulamaya
indirgemek, farkları gizler ve hatayı hangi borsanın ürettiğini belirsizleştirir. Bu yüzden
her borsa bağımsız bir pakettir (ADR-003); ortak olan yalnızca dışarıya sunulan yüzeydir.

| | BtcTurk | Binance TR | CoinTR | Paribu | Bitlo |
|---|---|---|---|---|---|
| Sembol | `BTCTRY` | REST'te `BTC_TRY`, abonelikte `btctry`, akışta `BTCTRY` | `BTCTRY` | `btc_tl` | `BTC-TRY` |
| Başarı göstergesi | `success` alanı | `code == 0` | `code == "00000"`, metin | HTTP durumu; zarf yok | HTTP durumu; boş gövde hatadır |
| Hata mesajı | `message` | `msg`, emir oluşturmada `message` | `msg` | `message` | `message` ya da `error` |
| Kimlik bilgisi | anahtar, secret | anahtar, secret | anahtar, secret, **parola** | anahtar, secret | anahtar, secret |
| Secret | Base64, çözülür | ham metin | ham metin | ham metin | ham metin |
| İmzalanan değer | anahtar + zaman damgası | sorgu dizesi | zaman damgası + metot + **yol** + sorgu + gövde | zaman damgası + sorgu + gövde | anahtar + zaman damgası |
| İmza kodlaması | Base64 | onaltılık | Base64 | Base64 | onaltılık |
| JSON alan eşleşmesi | harf büyüklüğüne **duyarsız** | duyarlı | duyarlı | duyarlı | duyarlı |
| Değişim oranı | yüzde | yüzde | **kesir** | yüzde | yüzde |
| REST ticker | var | yok, yalnızca akışta | var | var | var |
| Saat toleransı | geniş | 5 saniye | belgelenmedi | 5 saniye | 2 dakika |

Pratikte en çok iki satır can yakar. **Saat toleransı:** birkaç saniyelik kayma BtcTurk'te
fark edilmezken Binance TR'de bütün imzalı istekleri reddettirir. **Değişim oranı:** CoinTR
`-0.00912` gönderir ve bu yüzde 0,912 düşüştür; olduğu gibi aktarılan değer yüz kat küçük
ama yine geçerli bir sayıdır.

---

## İki yüzey, tek nesne

Her istemci paylaşılan yüzeyi iki özellikten verir. İkisi aynı nesneyi döndürür:

| Özellik | İçerik |
|---|---|
| `SharedClient` | V1: `IOrderBookRestClient` gibi toplu arayüzler |
| `SharedApi` | V2: `IGetOrderBookRest` gibi, tek işleme karşılık gelen arayüzler |

Arayüzler bilerek ayrıdır. V1 ve V2 aynı adlı üyeler taşır; tek arayüzde birleşirlerse
`SharedClient.GetOrderBookAsync(...)` çağrısı belirsizleşir ve kullanıcı kodu derlenmez. Bu
bir kez oldu ve yayından hemen önce yakalandı.

V2 kendi mantığını taşımaz, V1'e delege eder. Seçenek nesneleri de ortaktır; böylece
doğrulama kuralları tek yerde kalır.

### Yetenekler kurucuda kaydedilir

CryptoExchange.Net 13'te bir seçenek nesnesi, kaydedilmediği sürece hiçbir işlem türünü
desteklemiyor görünür. Derleme geçer, yapısal testler geçer, ama her paylaşılan çağrı
`TradingMode.Spot is not supported` ile reddedilir. `CapabilityRegistration` kaydı yapar,
`CapabilityAssert` ise bildirilen yeteneklerin uygulanan arayüzlerle birebir örtüştüğünü
denetler.

### Hassas günlük kapalı gelir

CryptoExchange.Net'in `LogSensitiveData` seçeneği varsayılan olarak açıktır ve imzalı
isteklerin başlıklarını `Debug` düzeyinde yazar. Her adaptörün REST ve WebSocket seçenekleri
bunu kapatır. Yeni bir adaptörde unutulursa `LogSecurityTests` karşılığı kırılır.

---

## Hata vermeden yanlış çalışan davranışlar

Bu projenin asıl değeri burada: aşağıdakilerin hiçbiri hata döndürmez.

### Akışlarda

| Borsa | Davranış |
|---|---|
| BtcTurk | Tüm pariteler aboneliğinde olay adı boş bırakılırsa istek onaylanır, mesaj gelmez |
| Binance TR | Yanlış sembol biçimiyle bağlantı kurulur, veri akmaz |
| CoinTR | Emir defterinde kademe sayısı kanal adının parçasıdır; desteklenmeyen değerde ne onay ne veri gelir |
| CoinTR | Abonelik onayı `event` ile birlikte `arg.channel` da taşır; önce kanal okunursa onay kaybolur |
| Paribu | Açık bir emir defteri kanalına yeniden abone olmak onay getirir, görüntü getirmez (D-58) |
| Paribu | Çok kanallı isteğin onayı parçalanır; ilk parça bütünün yanıtı değildir (D-56) |

### REST'te

| Borsa | Davranış |
|---|---|
| BtcTurk | Emir defteri 100 kademenin üzerini sessizce keser (D-53) |
| Binance TR | `market/trades` ve `market/klines` başarı koduyla boş liste döndürür |
| Binance TR | Emir listesi `type` gönderilmezse geçmiş emirleri dışarıda bırakır (D-54) |
| CoinTR | Sınır dışı kademe isteğini hata vermeden kabul eder |
| Paribu | Tanınmayan paritede emir defteri HTTP 200 ile `null` döndürür |
| Bitlo | Tanınmayan paritede ticker ve emir defteri HTTP 200 ile boş gövde döndürür (D-59) |
| Bitlo | Sunulmayan mum aralığı hata değil, "veri yok" yanıtı alır (D-60) |
| Bitlo | Oturum açılmadan ya da yanlış pariteye yapılan abonelik hata vermez, veri de gelmez (D-63) |
| Bitlo | Emir defteri farklarının yaklaşık yüzde biri sırasız gelir (D-64) |
| Bitlo | Mum aralığının iki ucu da saat başına yuvarlanır; en yeni 15 dakikalık mumlar eksik kalır (D-61) |

Kütüphane bunların çoğunu ya düzeltir ya da ağa çıkmadan reddeder. Binance TR'nin boş dönen iki
ucu ise hiç sunulmaz; yerlerine toplu işlemler ucu ve mum akışı kullanılır.

---

## Akış mesajı abonesini nasıl bulur

Gelen her mesaj iki soruyla yönlendirilir: türü ne ve hangi pariteye ait. İkisi de borsaya
özgü alanlardan okunur (`*SocketMessageHandler`). Eşleme gövde tipine göre kayıtlıdır; yeni
bir tip için `AddTopicMapping` unutulursa abonelik başarılı görünür ama mesaj ulaşmaz.
Yönlendirme testleri bunu canlı akıştan alınmış örneklerle denetler.

Emir defteri borsaya göre değişir. BtcTurk ve CoinTR her seferinde görüntü gönderir. Binance
TR kademeli görüntü ve fark akışını ayrı sunar. Paribu bir görüntü ve ardından farklar
gönderir; kütüphane bunları birleştirir, sıra atlanırsa yanlış defter göstermek yerine yeni
görüntü ister.

Bitlo yalnızca farkları gönderir ve bir kısmını sırasız teslim eder. Kütüphane görüntüyü REST'ten
alır, farkları sıraya dizer. Bunun için WebSocket istemcisi içinde bir REST istemcisi taşır;
bunu yapan tek adaptördür. Kanal adı pariteyi de içerdiği için `AddTopicMapping` gerekmez.

---

## Emir istekleri yeniden denenmez

Zaman aşımına uğrayan bir emir isteği borsada işlenmiş olabilir. Otomatik yeniden deneme aynı
emri iki kez verebilir (ADR-009). Kütüphane sonucu olduğu gibi bildirir; durumu sorgulamak
çağırana aittir.

Çekim ve yatırma uçları hiç yazılmaz (ADR-007). Bu sayede kütüphaneyi kullanan bir anahtarın
çekim iznine hiçbir zaman ihtiyacı olmaz.

---

## Bağımlılık sürümleri platforma göre ayrılır

CryptoExchange.Net, net10.0 ve netstandard2.x için Microsoft.Extensions 11'e, net8.0 ve
net9.0 için 10'a bağlıdır. Geçişli sabitleme açık olduğu için tek bir sürüm yazmak iki yönde
de derlemeyi durdurur: 10 seçilirse restore `NU1109` verir, 11 seçilirse eski platformlar
desteklenmez. `Directory.Packages.props` bu yüzden iki koşullu grup taşır.

Aynı dosya System.Text.Json'ı da yamalı sürüme sabitler. Paket geçişli gelir ve bilinen bir
açığı olan sürümü, bu paketleri kuran uygulamalara taşınmasın diye elle yükseltilmiştir.

---

## Belgeler koddan nasıl ayrışmıyor

Sitedeki paket listesi, test sayıları ve sürüm `tools/lib/facts.mjs` tarafından depodan
türetilir. Bir dönem elle yazılıyorlardı: depoda üç borsa ve yayınlanmış bir sürüm varken
site "2 borsa, NuGet'e yayınlanmadı" diyordu ve hiçbir denetim o sayfaya bakmıyordu.

`tools/audit/docs-vs-code.mjs` ise iki tarafı karşılaştırır: kodda olup README'de olmayan
uçları, README'de anlatılıp kodda bulunmayan metotları ve bildirilip uygulanmamış arayüzleri
bulur. Bir cümlenin güncel olup olmadığını ölçemez; onu okuyan insan denetler.
