namespace TRCrypto.Paribu;

/// <summary>Paribu hata kodlarinin kutuphane hata tiplerine eslenmesi.</summary>
public static class ParibuErrors
{
    /// <summary>Bilinen hata kodlari.</summary>
    /// <remarks>
    /// <para>
    /// Kodlar resmi dokumantasyondan alinmistir; <c>401</c>, <c>4001</c> ve <c>5001</c>
    /// canli olarak da goruldu. Burada bulunmayan bir kod yutulmaz; ham kod ve mesaj
    /// cagirana tasinir.
    /// </para>
    /// <para>
    /// <c>5001</c> yalnizca "sunucu hatasi" demek degildir: <c>/market/ticker</c> tanimadigi
    /// parite icin de bunu dondurur. Ikisi ayirt edilemedigi icin "bilinmeyen parite"
    /// olarak eslenmez.
    /// </para>
    /// </remarks>
    public static ErrorMapping Mapping { get; } = new(
    [
        new ErrorInfo(ErrorType.Unauthorized, false, "Gecersiz API anahtari ya da imza", "401"),
        new ErrorInfo(ErrorType.Unauthorized, false, "Anahtarin yetkisi ya da IP izni yok", "403"),
        new ErrorInfo(ErrorType.InvalidParameter, false, "Gecersiz istek", "4001"),
        new ErrorInfo(ErrorType.UnknownSymbol, false, "Bilinmeyen parite", "4016"),
        new ErrorInfo(ErrorType.InsufficientBalance, false, "Yetersiz bakiye", "4135"),
        new ErrorInfo(ErrorType.SystemError, true, "Sunucu hatasi ya da ticker'da bilinmeyen parite", "5001"),

        // Akis (V2) kodlari. 5004 parite hatasi degildir: borsa listeye gecici olarak
        // ulasamadiginda gecerli bir pariteyi de bununla reddeder ve yeniden denenmesini
        // ister. "Bilinmeyen parite" sanilirsa cagiran kalici olarak vazgecer (D-57).
        new ErrorInfo(ErrorType.InvalidParameter, false, "Bilinmeyen kanal", "2001"),
        new ErrorInfo(ErrorType.InvalidParameter, false, "Hatali kanal bicimi", "2002"),
        new ErrorInfo(ErrorType.UnknownSymbol, false, "Bilinmeyen parite", "2003"),
        new ErrorInfo(ErrorType.RateLimitSubscription, false, "Baglanti basina abonelik siniri asildi", "2005"),
        new ErrorInfo(ErrorType.RateLimitRequest, true, "Abonelik istekleri cok sik", "3007"),
        new ErrorInfo(ErrorType.SystemError, true, "Akis gecici olarak baslatilamadi, yeniden deneyin", "5004")
    ]);
}
