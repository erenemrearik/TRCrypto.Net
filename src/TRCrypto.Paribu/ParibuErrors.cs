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
        new ErrorInfo(ErrorType.SystemError, true, "Sunucu hatasi ya da ticker'da bilinmeyen parite", "5001")
    ]);
}
