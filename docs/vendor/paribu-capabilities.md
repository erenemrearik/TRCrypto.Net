# Paribu Uç Envanteri

> **Kaynak:** [docs.paribu.com/api](https://docs.paribu.com/api)
> **Erişim tarihi:** 4 Eylül 2026, yeniden ölçüm 24 Aralık 2026
>
> Bu dosya kopyalanmış bir doküman değildir; kaynağı belirtilmiş bir envanterdir. Yalnızca
> resmi dokümantasyondan ya da canlı denemeden doğrulanan uçlar yazılır.

## Genel

| Alan | Değer |
|---|---|
| Base URL | `https://api.paribu.com` |
| Yol öneki | **Yok.** Yollar base URL'e doğrudan eklenir, `/api` öneki yazılmaz |
| Sembol biçimi | `btc_tl`, **küçük harf ve alt çizgili** |
| Quote varlıklar | `tl` ve `usdt` |
| Kimlik doğrulama | `Authorization` başlığında ham anahtar, `X-Signature` başlığında Base64 HMAC-SHA256 |
| Zaman damgası | `X-Timestamp` başlığı, Unix **milisaniye**, ±5 saniye pencere |
| Emir defteri zaman damgası | Yanıt gövdesinde **saniye** |

## Kritik 1: sembol adında TRY değil TL kullanılır

Paribu Türk lirasını `tl` olarak yazar, `try` olarak değil. BtcTurk `TRY`, Binance TR de
`TRY` kullanır.

| Borsa | BTC/Türk lirası paritesi |
|---|---|
| BtcTurk | `BTCTRY` |
| Binance TR | `BTC_TRY` |
| **Paribu** | **`btc_tl`** |

Sembol biçimlendirmesi bu farkı çevirmek zorundadır. Spesifikasyonun RISK-05 maddesi
(TL ve TRY takma adı) burada teorik bir risk değil, günlük bir gerçektir.

Sembol ayrıca **küçük harflidir.** Büyük harfin sonucu uca göre değişir: `/orderbook` ve
`/trades` kabul eder, `/market/ticker` 500 döndürür, V2 akışları `2002` (malformed channel)
verir. Kütüphane her zaman küçük harf gönderir.

## Kritik 2: bilinmeyen yol hata değil, HTML döndürür

`www.paribu.com` üzerindeki tanımsız bir yol **HTTP 200** ve tek sayfa uygulamasının HTML
kabuğunu döndürür. Denenen dört tanımsız yolun dördü de 200 verdi.

Durum koduna bakarak uç varlığı çıkarmak bu borsada güvenilir değildir; yanıtın
`Content-Type` başlığı da denetlenmelidir. Bu, bir uç yanlış yazıldığında sorunun
"ayrıştırma hatası" olarak görünmesine ve gerçek nedenin geç anlaşılmasına yol açar.

Doğru taban `api.paribu.com`'dur.

## Kritik 3: tanınmayan parite üç uçta üç ayrı yanıt alır

| Uç | `yok_tl` için yanıt |
|---|---|
| `/orderbook` | HTTP 200, gövde `null` |
| `/market/ticker` | HTTP 500, `code: 5001` |
| `/trades` | HTTP 200, boş liste |

Üçü de "bilinmeyen parite" demez. İlki en tehlikelisidir: başarılı görünür. Kütüphane
`null` gövdeyi hataya çevirir; `/trades` yanıtı ise işlem görmemiş bir pariteden ayırt
edilemediği için olduğu gibi iletilir.

## Kritik 4: `/initials/config`, `User-Agent` olmadan 403 döndürür (D-55)

Gövde boştur ve neden belirtilmez. Diğer herkese açık uçlar aynı isteği kabul eder.
CryptoExchange.Net bu başlığı kendiliğinden göndermez.

## Public uçlar (canlı doğrulandı)

Hiçbiri API anahtarı gerektirmez.

| Method | Path | Durum |
|---|---|---|
| GET | `/market/ticker` | ✅ Canlı doğrulandı |
| GET | `/orderbook` | ✅ Canlı doğrulandı |
| GET | `/trades` | ✅ Canlı doğrulandı |
| GET | `/initials/config` | ✅ Canlı doğrulandı |

Mum (kline) ve sunucu saati ucu belgelenmemiştir.

### `GET /market/ticker`

`market` parametresi isteğe bağlıdır. Verilmezse tüm pariteler döner.

Yanıt bir **dizidir**, tek parite istendiğinde bile:

```json
[
  {
    "market": "btc_tl",
    "low": "3710152",
    "high": "3950000",
    "first": "3727682",
    "last": "3928181",
    "volume": "40.653359",
    "pair_volume": "153959746",
    "change": "200499",
    "percentage": "5.37",
    "average": "3787134"
  }
]
```

| Alan | Anlamı |
|---|---|
| `market` | Native parite adı |
| `low` · `high` | Son 24 saatteki en düşük ve en yüksek fiyat |
| `first` · `last` | 24 saat önceki ve en son işlem fiyatı |
| `volume` | Base varlık cinsinden hacim |
| `pair_volume` | Quote varlık cinsinden hacim |
| `change` · `percentage` | Mutlak ve yüzde değişim |
| `average` | Ortalama fiyat |

Bütün sayısal değerler **metin** olarak gelir.

### `GET /orderbook`

`market` zorunludur. `limit` 1-100 arasıdır, varsayılan 20'dir; 100'ün üzeri hata vermeden
100'e indirilir, geçersiz değer 20 sayılır. İstenen sayının döndüğü 1, 5, 50 ve 100 için
ölçüldü.

> 4 Eylül'deki belge bu parametreyi `depth` adıyla veriyordu ve borsa onu yok sayıyordu.
> Belge artık `limit` diyor; `depth` hâlâ etkisizdir.

```json
{
  "timestamp": 1788472458,
  "bids": [["3922677", "0.037471"], ["3922675", "0.044722"]],
  "asks": [["3928000", "0.012000"], ["3929500", "0.030000"]],
  "last_offset": 891808614,
  "seq": 95302996
}
```

Kademeler `[fiyat, miktar]` dizisidir ve her iki değer de metindir.

> Zaman damgası **saniye** cinsindendir. Kimlik doğrulamadaki `X-Timestamp` ise
> milisaniyedir; aynı borsa içinde iki farklı birim kullanılır.

### `GET /trades`

`market` ve `limit` (1-20) zorunludur; eksik ya da sınır dışı `limit` 400 ve `4001` alır.

```json
[{ "price": "2419474.00000000", "amount": "0.11823100",
   "time": "2026-12-24T00:15:42.506658373Z", "trade": "buy" }]
```

En yeni işlem baştadır. İşlem kimliği yoktur.

### `GET /initials/config`

Tek zarflı uçtur; veri `payload` altındadır. `scope=markets` yalnızca pariteleri getirir,
bilinmeyen bir kapsam 500 ve boş gövde döndürür. Borsa dakikada bir sorgu önerir.

```json
"agix_tl": {
  "pairs": { "market": "agix", "payment": "tl" },
  "precisions": { "amount": 1, "price": 3 },
  "steps": { "amount": "0.1", "price": "0.001" },
  "suspended": "system_messages.market_suspended",
  "unlisted": true
}
```

`suspended` mantıksal değer değil metindir ve işlem gören paritede hiç gönderilmez.
24 Aralık'ta listedeki 475 pariteden 16'sı kaldırılmıştı ve hiçbirinin ticker'ı yoktu; dördü
yalnızca `unlisted` taşıyordu, yani tek alana bakmak yetmez.

## WebSocket V2 (beta)

Adres `wss://api.paribu.com/v1/wapi/stream`, anahtarsızdır. Dört kanalın dördü de
uygulandı ve canlı doğrulandı. 24 saatlik özet kanalı yoktur. Belge, mesaj biçiminin
değişebileceğini söyler.

```json
{ "method": "subscribe", "channels": ["orderbook:btc_tl"], "id": "1" }
```

Her mesaj `{ "e", "E", "s", "r" }` zarfıyla gelir. Türü `r.t` belirler; `e` ayırt edici
değildir, çünkü emir defteri, en iyi fiyat ve son fiyat mesajlarının üçü de
`e = "orderbook"` taşır. `e` ile `E` ayrı alanlardır.

| Kanal | `r.t` | Gövde |
|---|---|---|
| `orderbook` | `snapshot` · `diff` · `heartbeat` | `sq` sıra numarası, `b` ve `a` kademeleri; miktar `0` kademeyi siler |
| `book-ticker` | `book-ticker` | `b`, `bq`, `a`, `aq`, `u`; boş taraf `""` |
| `match-price` | `match-price` | `p` fiyat, `T` zaman |
| `matches` | **`match`** | `i`, `p`, `q`, `S` (`BUY`/`SELL`), `T` |

Son satıra dikkat: kanal adı ile mesaj türü aynı değildir. Aynı sanılırsa abonelik
onaylanır ama işlem gelmez.

### Emir defterini birleştirmek

Görüntü 100 kademedir ve farklar 100 kademelik pencereyi korur. Bir fark yalnızca `sq` tam
olarak bir sonrakiyse uygulanır. Küçükse yinelemedir ve atılır; büyükse arada bir fark
kaybolmuştur ve defter yeni bir görüntüyle baştan kurulur. `heartbeat` sırayı ilerletmez,
yineler; sakin bir paritede kayıp farkı ele veren odur.

### Belgede yazmayan ya da belgeden sapan davranışlar (24 Aralık 2026)

- Tek istekte birden çok kanal istenirse onay **aynı `id` ile parça parça** gelebilir (D-56).
- Emir defterinin görüntüsü **onaydan önce** gelebilir.
- Zaten açık bir kanala yeniden abone olmak onay döndürür ama görüntü göndermez (D-58).
- `id` metin olmalıdır. Sayı gönderilirse `3001 invalid JSON` döner ve hata `id` taşımaz;
  isteği bekleyen taraf yanıtı eşleyemez.

### Hata kodları

| Kod | Anlamı | Kalıcı mı |
|---|---|---|
| `2001` | Bilinmeyen kanal | Evet |
| `2002` | Hatalı kanal biçimi; büyük harfli parite de bunu alır | Evet |
| `2003` | Bilinmeyen parite | Evet |
| `2005` | Bağlantı başına kanal sınırı aşıldı | Evet |
| `3007` | Abonelik istekleri çok sık | Hayır |
| `5004` | Akış ya da parite listesi geçici olarak ulaşılamaz | Hayır; bilinmeyen parite de zaman zaman bunu alır (D-57) |

### Sınırlar

Anahtarsız bağlantılar için: adres başına 8 bağlantı, bağlantı başına 128 kanal, saniyede 5
abonelik isteği ve 5 dakikada 24 bağlantı denemesi.

## Kimlik doğrulama

Private uçların tamamı HMAC-SHA256 imzası ister. İmzasız istek `401 Unauthorized` alır.

| Başlık | Değer |
|---|---|
| `Authorization` | Ham public anahtar. **`Bearer` öneki yoktur** |
| `X-Signature` | `HMAC-SHA256(secret, payload)` sonucunun **Base64** hali |
| `X-Timestamp` | Unix **milisaniye**. Şu an isteğe bağlı, ileride zorunlu olacak; ±5 saniye |

`POST` ve `PUT` isteklerinde ayrıca `Content-Type: application/json` gönderilir.

### İmza yükü

```
payload = timestamp + queryString + body
```

Üç parça **ayırıcı olmadan** peş peşe eklenir.

| Parça | Kural |
|---|---|
| `timestamp` | `X-Timestamp` başlığındaki değerin aynısı. Başlık gönderilmiyorsa boş metin |
| `queryString` | Baştaki `?` olmadan, URL'de göründüğü haliyle ham sorgu dizesi. Sorgu yoksa boş metin |
| `body` | Ham istek gövdesi. `GET` ve `DELETE` için boş metin |

**İstek yolu imzaya dahil değildir.** Bu, üç borsanın üçünde de farklı olan bir ayrıntıdır
ve yanlış varsayılırsa imza sessizce geçersiz olur.

### Üç borsanın imzalama şeması

| | BtcTurk | Binance TR | Paribu |
|---|---|---|---|
| Anahtar başlığı | `X-PCK` | `X-MBX-APIKEY` | `Authorization` |
| İmza yeri | `X-Signature` başlığı | `signature` parametresi | `X-Signature` başlığı |
| İmzalanan | `anahtar + damga` | sorgu dizesi ve gövde | `damga + sorgu + gövde` |
| Secret | Base64, çözülür | ham metin | ham metin |
| İmza kodlaması | Base64 | onaltılık | Base64 |
| Zaman damgası | `X-Stamp`, ms | `timestamp` parametresi, ms | `X-Timestamp`, ms |
| Zaman penceresi | geniş | `recvWindow`, varsayılan 5000 ms | ±5 saniye |

Üçü de HMAC-SHA256 kullanır ve üçünde de imzalanan değer farklıdır. Ortak bir yardımcı
sınıf yazma denemesi, hangi borsada yanlış imza üretildiğini gizlemekten başka bir işe
yaramaz.

## Dokümantasyonda yer alan, henüz doğrulanmamış uçlar

Aşağıdakiler resmi dokümantasyon indeksinde listelidir ancak bu envanterde henüz
dondurulmamıştır. Şemaları çıkarılmadan koda yazılmayacaktır.

| Alan | Kaynak sayfa |
|---|---|
| Emir oluşturma ve iptali | `orders/placing-orders`, `orders/cancelling-orders` |
| Emir ayrıntısı ve açık emirler | `orders/order-details-and-open-orders` |
| İstemci emir kimliği (v2) | `orders/client-order-id-v2` |
| Kullanıcı bilgisi ve varlıklar | `account/user-info`, `account/assets` |
| İşlem geçmişi | `account/trades-history` |
| Transferler | `account/transfers` |
| Yatırma ve çekme | `deposit-and-withdrawals/*` |
| Private WebSocket akışları | `streams-v2/private-streams` |

WebSocket tarafında public akışların kimlik doğrulama gerektirmediği, private akışların ise
bağlantı başına API anahtarı istediği belirtiliyor.

## İstek limitleri

`GET` istekleri dakikada 100.000 ağırlıklık bir kotadan düşer; ticker 1, emir defteri 2
ağırlıktadır. `/trades` ve `/initials/config` için ağırlık belgelenmemiştir. Aşımda 429 ve
`Retry-After` gelir. Limit kullanıcı başına tanımlıdır; anahtarsız istekler için ayrı bir
değer verilmez.

## Kaynaklar

- `docs.paribu.com/api` ve alt sayfaları, 4 Eylül 2026
- Canlı uç denemeleri, 4 Eylül ve 24 Aralık 2026
