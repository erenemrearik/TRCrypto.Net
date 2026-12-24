namespace TRCrypto.Bitlo.Objects.Models.Socket;

/// <summary>Akistan uretilen guncel emir defteri.</summary>
public record BitloStreamOrderBook
{
    /// <summary>Native parite adi.</summary>
    public string Symbol { get; init; } = string.Empty;

    /// <summary>Defterin sira numarasi; REST defterindekiyle ayni sayactir.</summary>
    public long Sequence { get; init; }

    /// <summary>Alis kademeleri, en yuksek fiyat basta.</summary>
    public BitloOrderBookEntry[] Bids { get; init; } = [];

    /// <summary>Satis kademeleri, en dusuk fiyat basta.</summary>
    public BitloOrderBookEntry[] Asks { get; init; } = [];
}

/// <summary>Emir defterindeki degisiklik.</summary>
[SerializationModel]
internal record BitloStreamBookDiff
{
    [JsonPropertyName("timestamp")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? Timestamp { get; init; }

    [JsonPropertyName("beginSequenceId")]
    public long BeginSequence { get; init; }

    [JsonPropertyName("endSequenceId")]
    public long EndSequence { get; init; }

    /// <summary>Fiyat ve yeni miktar ciftleri; miktar <c>0</c> ise kademe silinmistir.</summary>
    [JsonPropertyName("bids")]
    public decimal[][] Bids { get; init; } = [];

    [JsonPropertyName("asks")]
    public decimal[][] Asks { get; init; } = [];
}
