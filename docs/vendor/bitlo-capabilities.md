# Bitlo Uç Envanteri

> **Kaynak:** [docs.bitlo.com](https://docs.bitlo.com/)
> **Erişim ve ölçüm tarihi:** 24 Aralık 2026
>
> Bu dosya kopyalanmış bir doküman değildir; kaynağı belirtilmiş bir envanterdir. Yalnızca
> resmi dokümantasyondan ya da canlı denemeden doğrulanan uçlar yazılır.

## Genel

| Alan | Değer |
|---|---|
| Piyasa verisi | `https://api4.bitlo.com` |
| Mumlar | `https://api3.bitlo.com` |
| Hesap ve emir | `https://api.bitlo.com` |
| Akış | `wss://api4.bitlo.com/ws/websocket`, STOMP 1.2 |
| Sembol biçimi | `BTC-TRY`, büyük harf ve tireli |
| Quote varlıklar | `TRY` ve `USDT` |
| İstek limiti | Belgelenmemiş |
| API anahtarı | Müşteri desteğinden istenir |

## Public uçlar (canlı doğrulandı)

Hiçbiri API anahtarı gerektirmez.

| Method | Path | Parametreler |
|---|---|---|
| GET | `/config` | yok |
| GET | `/market/ticker/all` | yok |
| GET | `/market/market-ticker` | `market` |
| GET | `/market/orderbook` | `market` |
| GET | `/market/orderbook/fills` | `market` |
| GET | `/api/v3/klines/history` | `symbol`, `resolution`, `from`, `to` (saniye) |

Zorunlu bir parametre eksikse HTTP 400 döner. Belge bir sunucu saatinden söz eder ama ucunu
yazmaz; `/time` 404 verir.

### Tanınmayan parite (D-59)

| Uç | `YOK-TRY` için yanıt | `btc-try` için yanıt |
|---|---|---|
| `/market/market-ticker` | HTTP 200, sıfır bayt | HTTP 200, sıfır bayt |
| `/market/orderbook` | HTTP 200, sıfır bayt | HTTP 200, sıfır bayt |
| `/market/orderbook/fills` | HTTP 500 | HTTP 500 |
| `/api/v3/klines/history` | HTTP 200, `s` alanı `null` | Kabul edilir |

### Parite listesi

375 paritenin 79'u işleme kapalıydı (`tradeDisabledReason: MARKET_DISABLED`). Kapalı paritede
emir defteri boş gelir; ticker eski fiyatı, mumlar sıfır hacimli düz çizgiyi göstermeyi sürdürür.
`/market/ticker/all` listede bulunmayan iki pariteyi de (`AI-TRY`, `BEAM-TRY`) döndürdü.

### Emir defteri

Belge her yönde 20 kademe yazar, canlı yanıt 50 taşıdı (D-62). `limit` ve `size` yok sayılır.
Kademe bir dizi değil, anahtarları `"0"` (fiyat) ve `"1"` (miktar) olan bir nesnedir; canlı
yanıtta `"1"` önce gelir.

### Mumlar

| `resolution` | Mumların başlangıcı (UTC) |
|---|---|
| `15` | çeyrek saatler |
| `60` | saat başı |
| `240` | 01:00, 05:00, 09:00, 13:00, 17:00, 21:00 |
| `1D` | 00:00 |
| `1W` | pazartesi 00:00 |

`1`, `5`, `30`, `120`, `D`, `1M` ve anlamsız bir değer olan `77` denendi; hepsi HTTP 200 ve
`no_data` döndürdü (D-60). `from` ve `to` saat
başına aşağı yuvarlanır (D-61), sonra `to` dahil sayılır. Hacim base varlık
cinsindendir. Bir yıllık 15 dakikalık aralık 35.041 mumla kesilmeden geldi.

## Hata biçimi

| Kaynak | Gövde |
|---|---|
| Belgelenen | `{"code": 123, "message": "...", "timestamp": "..."}` |
| Piyasa verisi sunucusu | `{"status": 500, "error": "Internal Server Error", "path": "..."}` |
| Güvenlik duvarı | HTML sayfası, HTTP 403 |

Anahtarsız hesap isteği belgelenen biçimde ama `code: 0` ve boş mesajla HTTP 403 döndürdü. Hata
kodlarının listesi yayımlanmıyor.

Güvenlik duvarı `curl` kimliğiyle gelen istekleri engelledi; kendi adını gönderen ya da hiç
`User-Agent` taşımayan istekler kabul edildi.

## Kimlik doğrulama (canlı denenmedi)

| Başlık | Değer |
|---|---|
| `x-pubkey` | API anahtarı |
| `x-nonce` | Milisaniye zaman damgası, sunucu saatinden en fazla 2 dakika sapabilir |
| `x-signature` | HMAC-SHA256(`anahtar + nonce`), küçük harfli onaltılık |

Secret ham metin olarak kullanılır. Yol, sorgu ve gövde imzaya girmez.

## Private uçlar (dondurulmamış)

Belgede vardır, gerçek hesapta denenmedi ve kütüphanede yoktur.

| Method | Path |
|---|---|
| GET | `/customer/account/summary` |
| GET | `/market/order/open` |
| GET | `/market/order/all` |
| POST | `/market/order` |
| POST | `/market/cancel` |

## Akış (canlı doğrulandı)

Belgedeki `wss://api4.bitlo.com/ws` adresi bir SockJS ucudur ve doğrudan WebSocket bağlantısını
HTTP 400 ile reddeder. Ham WebSocket `/ws/websocket` yolundadır (D-63).

| Kanal | Belgede | İçerik |
|---|---|---|
| `/topic/ticker/all` | var | Bütün paritelerin özeti, saniyede bir, yaklaşık 100 KB. Alanlar REST ile aynı |
| `/topic/market/{parite}` | var | Emir defteri farkları; görüntü gönderilmez |
| `/topic/ticker/{parite}` | yok | Özet, 2 ile 3 saniyede bir. `ask` ve `bid` yok, hacim farklı (D-65); kütüphane kullanmaz |

Belgenin Java örneğindeki `/topic/ticker/*` ve `/topic/market/*` joker kanallarından ikincisi
denendi ve bütün paritelerin farklarını tek abonelikte taşıdı. Kütüphane kullanmaz.

### Oturum

| Gönderilen | Yanıt |
|---|---|
| `CONNECT` | `CONNECTED`, `heart-beat:0,0` |
| Oturum açmadan `SUBSCRIBE` | Yanıt ve veri yok |
| Geçerli `SUBSCRIBE`, `receipt` başlığıyla | Onay yok, veri gelir |
| Tanınmayan ya da küçük harfli parite, var olmayan kanal | Yanıt ve veri yok |
| Kanal adı olmayan `SUBSCRIBE` | `ERROR` ve bağlantının kapanması |

Hiç trafik olmayan bağlantı 60. saniyede kapandı. 30 saniyede bir satır sonu gönderen bağlantı
400 saniyelik ölçüm boyunca açık kaldı.

### Emir defteri farkı

| Alan | Anlamı |
|---|---|
| `beginSequenceId`, `endSequenceId` | Sıra numarası; REST'teki `sequenceId` ile aynı sayaç |
| `bids`, `asks` | `["fiyat", "miktar"]` dizileri; miktar `0` ise kademe silinmiştir |
| `timestamp` | Milisaniye |

Gözlenen bütün farklarda iki sıra numarası eşitti ve yalnızca bir kademe değişiyordu. REST
görüntüsüne farklar sırayla uygulandığında, ardından alınan sekiz REST görüntüsünün hepsiyle
kademe kademe aynı defter çıktı.
