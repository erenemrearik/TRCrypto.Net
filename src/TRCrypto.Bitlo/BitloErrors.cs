namespace TRCrypto.Bitlo;

/// <summary>Bitlo hata kodlarinin kutuphane hata tiplerine eslenmesi.</summary>
public static class BitloErrors
{
    /// <summary>Bilinen hata kodlari.</summary>
    /// <remarks>
    /// <para>
    /// Borsa kendi hata kodlarinin listesini yayimlamaz ve gorulen hatalarda kod <c>0</c> ya da
    /// hic yoktur. Bu yuzden burada yalnizca HTTP durum kodlari vardir. Listede bulunmayan bir
    /// kod yutulmaz; ham kod ve mesaj cagirana tasinir.
    /// </para>
    /// <para>
    /// <c>500</c> "bilinmeyen parite" olarak eslenmez. Son islemler ucu taninmayan pariteye bu
    /// kodu verir, ama ayni kod gercek bir sunucu hatasi da olabilir.
    /// </para>
    /// </remarks>
    public static ErrorMapping Mapping { get; } = new(
    [
        new ErrorInfo(ErrorType.InvalidParameter, false, "Eksik ya da gecersiz parametre", "400"),
        new ErrorInfo(ErrorType.Unauthorized, false, "Gecersiz API anahtari ya da imza", "401"),
        new ErrorInfo(ErrorType.Unauthorized, false, "Yetkisiz istek ya da guvenlik duvari engeli", "403"),
        new ErrorInfo(ErrorType.SystemError, true, "Sunucu hatasi ya da son islemlerde bilinmeyen parite", "500")
    ]);
}
