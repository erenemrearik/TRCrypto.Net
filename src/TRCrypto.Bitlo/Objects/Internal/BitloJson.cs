using System.Text.Json;
using TRCrypto.Bitlo.Objects.Models;

namespace TRCrypto.Bitlo.Objects.Internal;

/// <summary><c>/market/orderbook/fills</c> yanitinin zarfi.</summary>
[SerializationModel]
internal record BitloTradesResponse
{
    [JsonPropertyName("fills")]
    public BitloTrade[] Trades { get; init; } = [];
}

/// <summary>Mum yaniti; her alan ayri bir dizidir ve ayni sira ayni muma aittir.</summary>
[SerializationModel]
internal record BitloKlineResponse
{
    /// <summary><c>ok</c>, <c>no_data</c> ya da taninmayan paritede <c>null</c>.</summary>
    [JsonPropertyName("s")]
    public string? Status { get; init; }

    [JsonPropertyName("t")]
    public long[]? Times { get; init; }

    [JsonPropertyName("o")]
    public decimal[]? Opens { get; init; }

    [JsonPropertyName("h")]
    public decimal[]? Highs { get; init; }

    [JsonPropertyName("l")]
    public decimal[]? Lows { get; init; }

    [JsonPropertyName("c")]
    public decimal[]? Closes { get; init; }

    [JsonPropertyName("v")]
    public decimal[]? Volumes { get; init; }

    /// <summary>Dizileri mumlara cevirir; uzunluklar tutmuyorsa <c>null</c> dondurur.</summary>
    public BitloKline[]? ToKlines()
    {
        var count = Times?.Length ?? 0;
        if ((Opens?.Length ?? 0) != count || (Highs?.Length ?? 0) != count || (Lows?.Length ?? 0) != count
            || (Closes?.Length ?? 0) != count || (Volumes?.Length ?? 0) != count)
        {
            return null;
        }

        var klines = new BitloKline[count];
        for (var i = 0; i < count; i++)
        {
            klines[i] = new BitloKline
            {
                OpenTime = DateTimeOffset.FromUnixTimeSeconds(Times![i]).UtcDateTime,
                OpenPrice = Opens![i],
                HighPrice = Highs![i],
                LowPrice = Lows![i],
                ClosePrice = Closes![i],
                Volume = Volumes![i]
            };
        }

        return klines;
    }
}

/// <summary>Bitlo yanitlarini ayristirirken kullanilan ortak serilestirme ayarlari.</summary>
internal static class BitloJsonOptions
{
    /// <summary>Varsayilan ayarlar. Sayisal degerlerin cogu metin olarak gelir.</summary>
    public static JsonSerializerOptions Default { get; } = new()
    {
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };
}
