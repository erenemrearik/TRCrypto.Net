---
name: upgrade-cryptoexchange
description: CryptoExchange.Net bağımlılığını yeni bir sürüme taşır. Kullanıcı CryptoExchange.Net'i yükseltmek istediğinde ya da bir Dependabot PR'ı bu paketi güncellediğinde kullanılır.
---

# CryptoExchange.Net yükseltmesi

Derlemenin ve testlerin geçmesi bu işte yeterli değildir. 13.1.0'da ikisi de yeşilken her
paylaşılan çağrı reddediliyordu; 13.7.0'da yeni bir metot BtcTurk'te istisna fırlatıyordu.

1. `compat/cryptoexchange-X.Y.Z` dalını açın.
2. Aradaki **bütün** sürümlerin notlarını okuyun. Notlar arayüzleri kullananlara yazılır;
   uygulayanları etkileyen değişiklikler eksik olabilir.
3. Paketin nuspec'indeki platform gruplarına bakın. `Directory.Packages.props` aynı ayrımı
   (net8.0/net9.0 ve net10.0/netstandard2.x) aynalar. Geride kalan bir sabitleme `NU1109`
   verir.
4. Derleyin. Derleyici ilk hata dalgasında durur; maliyeti ilk çıktıdan tahmin etmeyin.
5. Yeni bir yapıcı parametresi ya da seçenek varsa anlamını kaynak koddan okuyun. Derleme
   geçsin diye verilen varsayılan değer yanlış olabilir; borsanın davranışını ölçün.
6. `verify` skill'ini uygulayın. Binance TR'nin canlı testleri burada mutlaka yerelde,
   Türkiye'den çalıştırılır; CI bu borsayı denetleyemez.
7. Örnek uygulamada abonelik kapatıldıktan sonra mesaj gelmediğini de görün.
8. Sürüm numarasını README'lerde ve `docs/DURUM.md` içinde güncelleyin. Kütüphanenin
   davranışına dair bir bulgu varsa `docs/spec/` ekinde E.13'e yazın.

CryptoExchange.Net'in ana sürümü değişiyorsa bu paketler de ana sürüm atlar: iki ana sürüm
aynı uygulamada birlikte kurulamaz.
