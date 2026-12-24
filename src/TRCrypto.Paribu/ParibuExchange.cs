using CryptoExchange.Net.RateLimiting;
using CryptoExchange.Net.RateLimiting.Filters;
using CryptoExchange.Net.RateLimiting.Guards;
using CryptoExchange.Net.RateLimiting.Interfaces;
using CryptoExchange.Net.SharedApis;

namespace TRCrypto.Paribu;

/// <summary>Paribu borsasina ait sabit bilgiler ve sembol bicimlendirme kurallari.</summary>
public static class ParibuExchange
{
    /// <summary>Borsa adi.</summary>
    public const string ExchangeName = "Paribu";

    /// <summary>Kullaniciya gosterilecek ad.</summary>
    public const string DisplayName = "Paribu";

    /// <summary>Borsanin ana web sitesi.</summary>
    public static string Url { get; } = "https://www.paribu.com";

    /// <summary>Resmi API dokumantasyonu.</summary>
    public static string[] ApiDocsUrl { get; } = ["https://docs.paribu.com/api"];

    /// <summary>Platform ustverisi.</summary>
    public static PlatformInfo Metadata { get; } = new(
        ExchangeName,
        DisplayName,
        string.Empty,
        Url,
        ApiDocsUrl,
        PlatformType.CryptoCurrencyExchange,
        CentralizationType.Centralized,
        ParibuEnvironment.All);

    /// <summary>Istek limiti yapilandirmasi.</summary>
    public static ParibuRateLimiters RateLimiter { get; set; } = new();

    /// <summary>Istek parametrelerinin nasil serilestirilecegini belirler.</summary>
    internal static ParameterSerializationSettings ParameterSettings { get; } = new()
    {
        Decimal = DecimalSerialization.String
    };

    /// <summary>Bir varlik adini borsadan bagimsiz (kanonik) ada cevirir.</summary>
    /// <remarks>
    /// Paribu Turk lirasini <c>tl</c> yazar; diger borsalar ve paylasilan yuzey <c>TRY</c>
    /// kullanir. Ceviri yapilmazsa ayni parite iki borsada farkli gorunur ve borsadan
    /// bagimsiz kod Paribu'yu sessizce disarida birakir.
    /// </remarks>
    /// <param name="asset">Varlik adi; buyuk/kucuk harf duyarsizdir.</param>
    /// <returns>Kanonik varlik adi, ornegin <c>TRY</c>.</returns>
    public static string NormalizeAsset(string asset)
    {
        if (string.IsNullOrEmpty(asset))
            return string.Empty;

        var upper = asset.ToUpperInvariant();
        return upper == "TL" ? "TRY" : upper;
    }

    /// <summary>Bir varlik adini Paribu'nun kullandigi native ada cevirir.</summary>
    /// <param name="asset">Varlik adi; <c>TRY</c> ve <c>TL</c> ayni varliktir.</param>
    /// <returns>Native varlik adi, ornegin <c>tl</c>.</returns>
    public static string ToNativeAsset(string asset)
    {
        var canonical = NormalizeAsset(asset);
        return canonical == "TRY" ? "tl" : canonical.ToLowerInvariant();
    }

    /// <summary>Native sembolu denetler ve kucuk harfe cevirir.</summary>
    /// <remarks>
    /// Emir defteri ve islemler buyuk harfi kabul eder; ticker ayni sembol icin 500,
    /// akis ise "malformed channel" dondurur. Tutarsizlik cagirana birakilmaz.
    /// </remarks>
    internal static string NormalizeSymbol(string symbol)
        => string.IsNullOrWhiteSpace(symbol)
            ? throw new ArgumentException("Sembol bos olamaz.", nameof(symbol))
            : symbol.ToLowerInvariant();

    /// <summary>
    /// Base ve quote varligi Paribu'nun bekledigi native sembol adina cevirir.
    /// </summary>
    /// <remarks>
    /// Paribu sembolleri <b>kucuk harf ve alt cizgili</b> yazar ve lirayi <c>tl</c> olarak
    /// gosterir (<c>btc_tl</c>). BtcTurk ve CoinTR <c>BTCTRY</c>, Binance TR <c>BTC_TRY</c>
    /// kullanir.
    /// </remarks>
    /// <param name="baseAsset">Base varlik, ornegin <c>BTC</c>.</param>
    /// <param name="quoteAsset">Quote varlik, ornegin <c>TRY</c>.</param>
    /// <param name="tradingMode">Islem turu. Paribu yalnizca spot destekler.</param>
    /// <param name="deliverTime">Vadeli islemler icin teslim tarihi; kullanilmaz.</param>
    /// <returns>Native sembol adi, ornegin <c>btc_tl</c>.</returns>
    public static string FormatSymbol(
        string baseAsset,
        string quoteAsset,
        TradingMode tradingMode,
        DateTime? deliverTime = null)
        => $"{ToNativeAsset(baseAsset)}_{ToNativeAsset(quoteAsset)}";
}

/// <summary>
/// Paribu API'sinin istek limiti yapilandirmasi.
/// </summary>
/// <remarks>
/// Borsa her <c>GET</c> ucuna bir agirlik verir ve dakikada 100.000 agirliga izin verir;
/// pencere her dakikanin basinda sifirlanir. Belge limiti "kullanici basina" tanimlar ve
/// anahtarsiz istekler icin ayri bir deger vermez. Ayni tavan burada adres basina
/// uygulanir; borsa daha erken sinirlarsa <c>429</c> dondurur.
/// </remarks>
public class ParibuRateLimiters
{
    internal IRateLimitGate Rest { get; private set; }

    internal IRateLimitGate Socket { get; private set; }

    /// <summary>Bir istek limitine takildiginda tetiklenir.</summary>
    public event Action<RateLimitEvent>? RateLimitTriggered;

    /// <summary>Istek limiti kullanimi guncellendiginde tetiklenir.</summary>
    public event Action<RateLimitUpdateEvent>? RateLimitUpdated;

#pragma warning disable CS8618
    /// <summary>Yeni bir yapilandirma olusturur.</summary>
    public ParibuRateLimiters()
#pragma warning restore CS8618
    {
        Initialize();
    }

    private void Initialize()
    {
        Rest = new RateLimitGate("Rest")
            .AddGuard(new RateLimitGuard(
                RateLimitGuard.PerHost,
                Array.Empty<IGuardFilter>(),
                100_000,
                TimeSpan.FromMinutes(1),
                RateLimitWindowType.Fixed));

        // Belgelenen anonim sinirlar: 5 dakikada 24 baglanti denemesi, baglanti basina
        // saniyede 5 abonelik istegi. Asilirsa el sikisma 429 ile reddedilir.
        Socket = new RateLimitGate("Socket")
            .AddGuard(new RateLimitGuard(
                RateLimitGuard.PerHost,
                new IGuardFilter[] { new LimitItemTypeFilter(RateLimitItemType.Connection) },
                24,
                TimeSpan.FromMinutes(5),
                RateLimitWindowType.Sliding))
            .AddGuard(new RateLimitGuard(
                RateLimitGuard.PerConnection,
                new IGuardFilter[] { new LimitItemTypeFilter(RateLimitItemType.Request) },
                5,
                TimeSpan.FromSeconds(1),
                RateLimitWindowType.Sliding));

        Socket.RateLimitTriggered += x => RateLimitTriggered?.Invoke(x);
        Socket.RateLimitUpdated += x => RateLimitUpdated?.Invoke(x);
        Rest.RateLimitTriggered += x => RateLimitTriggered?.Invoke(x);
        Rest.RateLimitUpdated += x => RateLimitUpdated?.Invoke(x);
    }
}
