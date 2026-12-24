namespace TRCrypto.Bitlo.Enums;

/// <summary>Mum araligi. Sayisal deger saniyedir.</summary>
/// <remarks>
/// Borsa yalnizca bu bes araligi sunar. Baskasinda hata vermez, veri yokmus gibi yanitlar.
/// </remarks>
public enum KlineInterval
{
    /// <summary>On bes dakika.</summary>
    FifteenMinutes = 60 * 15,

    /// <summary>Bir saat.</summary>
    OneHour = 60 * 60,

    /// <summary>Dort saat; 01:00, 05:00, 09:00 UTC gibi saatlerde baslar.</summary>
    FourHours = 60 * 60 * 4,

    /// <summary>Bir gun; UTC gece yarisi baslar.</summary>
    OneDay = 60 * 60 * 24,

    /// <summary>Bir hafta; pazartesi UTC gece yarisi baslar.</summary>
    OneWeek = 60 * 60 * 24 * 7
}
