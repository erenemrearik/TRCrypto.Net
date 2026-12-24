using CryptoExchange.Net.RateLimiting;
using CryptoExchange.Net.RateLimiting.Guards;
using CryptoExchange.Net.RateLimiting.Interfaces;
using CryptoExchange.Net.SharedApis;

namespace TRCrypto.Bitlo;

/// <summary>Bitlo borsasina ait sabit bilgiler ve sembol bicimlendirme kurallari.</summary>
public static class BitloExchange
{
    /// <summary>Borsa adi.</summary>
    public const string ExchangeName = "Bitlo";

    /// <summary>Kullaniciya gosterilecek ad.</summary>
    public const string DisplayName = "Bitlo";

    /// <summary>Borsanin ana web sitesi.</summary>
    public static string Url { get; } = "https://www.bitlo.com";

    /// <summary>Resmi API dokumantasyonu.</summary>
    public static string[] ApiDocsUrl { get; } = ["https://docs.bitlo.com"];

    /// <summary>Platform ustverisi.</summary>
    public static PlatformInfo Metadata { get; } = new(
        ExchangeName,
        DisplayName,
        string.Empty,
        Url,
        ApiDocsUrl,
        PlatformType.CryptoCurrencyExchange,
        CentralizationType.Centralized,
        BitloEnvironment.All);

    /// <summary>Istek limiti yapilandirmasi.</summary>
    public static BitloRateLimiters RateLimiter { get; set; } = new();

    /// <summary>Istek parametrelerinin nasil serilestirilecegini belirler.</summary>
    internal static ParameterSerializationSettings ParameterSettings { get; } = new()
    {
        Decimal = DecimalSerialization.String
    };

    /// <summary>Bir varlik adini kanonik ada cevirir; <c>TL</c> ve <c>TRY</c> ayni varliktir.</summary>
    /// <param name="asset">Varlik adi; buyuk/kucuk harf duyarsizdir.</param>
    /// <returns>Kanonik varlik adi, ornegin <c>TRY</c>.</returns>
    public static string NormalizeAsset(string asset)
    {
        if (string.IsNullOrEmpty(asset))
            return string.Empty;

        var upper = asset.ToUpperInvariant();
        return upper == "TL" ? "TRY" : upper;
    }

    /// <summary>Native sembolu denetler ve buyuk harfe cevirir.</summary>
    /// <remarks>
    /// Ticker ve emir defteri kucuk harfli sembole HTTP 200 ile bos govde, son islemler 500
    /// dondurur; mumlar ise kabul eder. Tutarsizlik cagirana birakilmaz.
    /// </remarks>
    internal static string NormalizeSymbol(string symbol)
        => string.IsNullOrWhiteSpace(symbol)
            ? throw new ArgumentException("Sembol bos olamaz.", nameof(symbol))
            : symbol.ToUpperInvariant();

    /// <summary>Base ve quote varligi Bitlo'nun bekledigi native sembol adina cevirir.</summary>
    /// <remarks>Bitlo sembolleri <b>buyuk harf ve tireli</b> yazar: <c>BTC-TRY</c>.</remarks>
    /// <param name="baseAsset">Base varlik, ornegin <c>BTC</c>.</param>
    /// <param name="quoteAsset">Quote varlik, ornegin <c>TRY</c>.</param>
    /// <param name="tradingMode">Islem turu. Bitlo yalnizca spot destekler.</param>
    /// <param name="deliverTime">Vadeli islemler icin teslim tarihi; kullanilmaz.</param>
    /// <returns>Native sembol adi, ornegin <c>BTC-TRY</c>.</returns>
    public static string FormatSymbol(
        string baseAsset,
        string quoteAsset,
        TradingMode tradingMode,
        DateTime? deliverTime = null)
        => $"{NormalizeAsset(baseAsset)}-{NormalizeAsset(quoteAsset)}";
}

/// <summary>Bitlo API'sinin istek limiti yapilandirmasi.</summary>
/// <remarks>
/// <b>Borsa bir istek limiti yayimlamaz.</b> Buradaki saniyede 10 istek, borsanin degil
/// kutuphanenin sectigi temkinli bir tavandir: API bir guvenlik duvarinin arkasindadir ve
/// asiri istegin sonucu belgelenmemistir. <c>RateLimiterEnabled</c> ile kapatilabilir.
/// </remarks>
public class BitloRateLimiters
{
    internal IRateLimitGate Rest { get; }

    /// <summary>Bir istek limitine takildiginda tetiklenir.</summary>
    public event Action<RateLimitEvent>? RateLimitTriggered;

    /// <summary>Istek limiti kullanimi guncellendiginde tetiklenir.</summary>
    public event Action<RateLimitUpdateEvent>? RateLimitUpdated;

    /// <summary>Yeni bir yapilandirma olusturur.</summary>
    public BitloRateLimiters()
    {
        Rest = new RateLimitGate("Rest")
            .AddGuard(new RateLimitGuard(
                RateLimitGuard.PerHost,
                Array.Empty<IGuardFilter>(),
                10,
                TimeSpan.FromSeconds(1),
                RateLimitWindowType.Sliding));

        Rest.RateLimitTriggered += x => RateLimitTriggered?.Invoke(x);
        Rest.RateLimitUpdated += x => RateLimitUpdated?.Invoke(x);
    }
}
