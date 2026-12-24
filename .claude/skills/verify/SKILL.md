---
name: verify
description: TRCrypto.Net'te bir değişikliğin gerçekten çalıştığını doğrular. Kod, test ya da belge değiştikten sonra, iş bitti denmeden ya da commit atılmadan önce kullanılır.
---

# Doğrulama

Sıralama önemlidir: tek derleme, ardından birbirinden bağımsız adımlar paralel.

## 1. Derle

```bash
dotnet build -c Release
```

Beş hedef platformun tamamı 0 uyarıyla derlenmelidir. `NU190x` görürseniz neden sizin
değişikliğiniz olmayabilir; bir bağımlılığa güvenlik kaydı açılmıştır.

## 2. Testleri çalıştır

Derleme bittiyse `--no-build` ile projeler aynı anda çalıştırılabilir:

```bash
dotnet test -c Release --no-build --filter "FullyQualifiedName!~IntegrationTests"
dotnet test tests/TRCrypto.<Borsa>.IntegrationTests -c Release --no-build
```

Canlı testlerden yalnızca değişen borsanınkiler gerekir. CoinTR'nin canlı test projesi
yoktur; onun yerine örnek uygulama çalıştırılır.

Kimlik bilgisi isteyen testler anahtar yoksa atlanır. Atlanan test geçmiş sayılmaz; raporda
söylenir.

## 3. Değişen davranışı gerçekten çalıştır

```bash
dotnet run --project examples/TRCrypto.Examples.Console -c Release
```

Paylaşılan yüzeye dokunduysanız çıktıda üç borsadan da fiyat geldiğini ve `Native == Shared`
satırlarını görün.

Bir de başarısız olması gereken bir şey deneyin: olmayan bir parite, sınır dışı bir `limit`,
aynı kanala ikinci abonelik. Bu borsalar geçersiz isteğe çoğu zaman hata dönmez.

## 4. Testin yakaladığını göster

Kritik bir düzeltmede düzeltmeyi geçici olarak geri alın, ilgili testin **kırıldığını**
görün, sonra geri koyun. Derlenmeyen bir geri alma hiçbir şey kanıtlamaz.

## 5. Belgeler ve site

```bash
node tools/site/build.mjs
node tools/site/check.mjs
node tools/audit/docs-vs-code.mjs
```

Test eklendiyse `docs/DURUM.md` içindeki birim test sayısı güncellenir. Yeni bir `.md`
dosyası `tools/site/build.mjs` gezintisine eklenir.

## Rapor

Çalıştırılan her adımın sonucunu, atlananları ve nedenini yazın. Kırılan bir canlı testi
"borsa kaynaklı" diye geçmeyin; önce yanıtı ham haliyle görün.
