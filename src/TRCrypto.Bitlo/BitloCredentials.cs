namespace TRCrypto.Bitlo;

/// <summary>
/// Bitlo API kimlik bilgileri.
/// </summary>
/// <remarks>
/// <para>
/// Secret ham metin olarak HMAC anahtari yapilir; BtcTurk'teki gibi Base64 cozulmez.
/// </para>
/// <para>
/// <see cref="ToString"/> ciktisi hicbir zaman ham anahtar ya da secret icermez.
/// </para>
/// </remarks>
public class BitloCredentials : HMACCredential
{
    /// <summary>DI ve yapilandirma baglama icin parametresiz kurucu.</summary>
    public BitloCredentials()
    {
    }

    /// <summary>Yeni bir kimlik bilgisi olusturur.</summary>
    /// <param name="apiKey">API anahtari; <c>x-pubkey</c> basliginda gonderilir.</param>
    /// <param name="apiSecret">API secret; imzanin HMAC anahtaridir.</param>
    public BitloCredentials(string apiKey, string apiSecret)
        : base(apiKey, apiSecret)
    {
    }

    /// <inheritdoc />
    public override ApiCredentials Copy() => new BitloCredentials(Key, Secret);

    /// <summary>Teshis icin maskeli bir gosterim dondurur.</summary>
    public override string ToString() => $"BitloCredentials(key: {Mask(Key)})";

    private static string Mask(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "<bos>";

        if (value!.Length <= 8)
            return "...";

        var head = value.Substring(0, 4);
        var tail = value.Substring(value.Length - 2);
        return $"{head}...{tail}";
    }
}
