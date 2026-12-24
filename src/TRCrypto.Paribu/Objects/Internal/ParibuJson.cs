using System.Text.Json;

namespace TRCrypto.Paribu.Objects.Internal;

/// <summary><c>/initials/config</c> yanitinin zarfi.</summary>
/// <remarks>
/// Yalnizca bu uc zarf kullanir; ticker, emir defteri ve islemler veriyi dogrudan dondurur.
/// </remarks>
[SerializationModel]
internal record ParibuConfigResponse
{
    /// <summary>["<c>payload</c>"] Istenen kapsamlar.</summary>
    [JsonPropertyName("payload")]
    public ParibuConfigPayload? Payload { get; init; }
}

/// <summary>Yapilandirma kapsamlari.</summary>
[SerializationModel]
internal record ParibuConfigPayload
{
    /// <summary>["<c>markets</c>"] Parite adina gore islem kurallari.</summary>
    [JsonPropertyName("markets")]
    public Dictionary<string, Models.ParibuMarketConfig>? Markets { get; init; }
}

/// <summary>Paribu yanitlarini ayristirirken kullanilan ortak serilestirme ayarlari.</summary>
/// <remarks>
/// Alan eslesmesi harf buyuklugune duyarlidir: V2 akislarinda <c>e</c> ile <c>E</c> ve
/// <c>s</c> ile <c>S</c> farkli alanlardir. Sayisal degerler metin olarak gelir.
/// </remarks>
internal static class ParibuJsonOptions
{
    /// <summary>Varsayilan ayarlar.</summary>
    public static JsonSerializerOptions Default { get; } = new()
    {
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };
}
