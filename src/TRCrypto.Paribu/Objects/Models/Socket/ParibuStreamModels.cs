using TRCrypto.Paribu.Objects.Internal;

namespace TRCrypto.Paribu.Objects.Models.Socket;

/// <summary>Her akis mesajinin ortak zarfi.</summary>
/// <remarks>
/// Mesajin turunu <c>e</c> degil <c>r.t</c> belirler: emir defteri, en iyi fiyat ve son
/// fiyat mesajlarinin hepsi <c>e = "orderbook"</c> tasir. <c>e</c> ile <c>E</c> ayri
/// alanlardir; eslesme harf buyuklugune duyarli olmak zorundadir.
/// </remarks>
/// <typeparam name="T">Govde tipi.</typeparam>
[SerializationModel]
internal record ParibuStreamFrame<T>
{
    /// <summary>["<c>E</c>"] Sunucunun gonderim zamani.</summary>
    [JsonPropertyName("E")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime EventTime { get; init; }

    /// <summary>["<c>s</c>"] Native parite adi; denetim mesajlarinda yoktur.</summary>
    [JsonPropertyName("s")]
    public string? Symbol { get; init; }

    /// <summary>["<c>r</c>"] Govde.</summary>
    [JsonPropertyName("r")]
    public T Data { get; init; } = default!;
}

/// <summary>Abonelik onayi ya da hatasi.</summary>
[SerializationModel]
internal record ParibuStreamStatus
{
    [JsonPropertyName("t")]
    public string Type { get; init; } = string.Empty;

    /// <summary>Istegin kimligi. Yalnizca istekten kaynaklanan mesajlarda bulunur.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("code")]
    public int? Code { get; init; }

    [JsonPropertyName("msg")]
    public string? Message { get; init; }
}

/// <summary>Emir defteri goruntusu, farki ya da canlilik mesaji.</summary>
[SerializationModel]
internal record ParibuStreamBookFrame
{
    [JsonPropertyName("t")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("sq")]
    public long Sequence { get; init; }

    [JsonPropertyName("b")]
    public ParibuOrderBookEntry[] Bids { get; init; } = [];

    [JsonPropertyName("a")]
    public ParibuOrderBookEntry[] Asks { get; init; } = [];
}

/// <summary>Emir defterinin guncel hali.</summary>
/// <remarks>
/// Borsa bir goruntu, ardindan farklar gonderir; kutuphane bunlari birlestirir ve her
/// guncellemede defterin tamamini verir. Her yonde en fazla 100 kademe bulunur.
/// </remarks>
public record ParibuStreamOrderBook
{
    /// <summary>Son uygulanan mesajin sira numarasi.</summary>
    public long Sequence { get; init; }

    /// <summary>Alis kademeleri, en yuksek fiyat basta.</summary>
    public ParibuOrderBookEntry[] Bids { get; init; } = [];

    /// <summary>Satis kademeleri, en dusuk fiyat basta.</summary>
    public ParibuOrderBookEntry[] Asks { get; init; } = [];
}

/// <summary>En iyi alis ve satis fiyati.</summary>
/// <remarks>
/// Fiyat degistiginde, parite basina en fazla saniyede bir gelir. Degisiklik yoksa son
/// deger yaklasik 5 saniyede bir yinelenir; yineleme hata degil, akisin canli oldugunun
/// isaretidir.
/// </remarks>
[SerializationModel]
public record ParibuStreamBookTicker
{
    /// <summary>["<c>b</c>"] En iyi alis fiyati; alis tarafi bossa <c>null</c>.</summary>
    [JsonPropertyName("b")]
    [JsonConverter(typeof(EmptyDecimalConverter))]
    public decimal? BestBidPrice { get; init; }

    /// <summary>["<c>bq</c>"] En iyi alistaki miktar.</summary>
    [JsonPropertyName("bq")]
    [JsonConverter(typeof(EmptyDecimalConverter))]
    public decimal? BestBidQuantity { get; init; }

    /// <summary>["<c>a</c>"] En iyi satis fiyati; satis tarafi bossa <c>null</c>.</summary>
    [JsonPropertyName("a")]
    [JsonConverter(typeof(EmptyDecimalConverter))]
    public decimal? BestAskPrice { get; init; }

    /// <summary>["<c>aq</c>"] En iyi satistaki miktar.</summary>
    [JsonPropertyName("aq")]
    [JsonConverter(typeof(EmptyDecimalConverter))]
    public decimal? BestAskQuantity { get; init; }

    /// <summary>["<c>u</c>"] Defter durumunun artan kimligi.</summary>
    [JsonPropertyName("u")]
    public long UpdateId { get; init; }
}

/// <summary>Son islem fiyati.</summary>
[SerializationModel]
public record ParibuStreamLastPrice
{
    /// <summary>["<c>p</c>"] Fiyat.</summary>
    [JsonPropertyName("p")]
    public decimal Price { get; init; }

    /// <summary>["<c>T</c>"] Islem zamani.</summary>
    [JsonPropertyName("T")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime Timestamp { get; init; }
}

/// <summary>Gerceklesen bir islem.</summary>
[SerializationModel]
public record ParibuStreamTrade
{
    /// <summary>["<c>i</c>"] Islem kimligi. REST yaniti bu alani tasimaz.</summary>
    [JsonPropertyName("i")]
    public string Id { get; init; } = string.Empty;

    /// <summary>["<c>p</c>"] Fiyat.</summary>
    [JsonPropertyName("p")]
    public decimal Price { get; init; }

    /// <summary>["<c>q</c>"] Miktar.</summary>
    [JsonPropertyName("q")]
    public decimal Quantity { get; init; }

    /// <summary>["<c>S</c>"] Islemi baslatan tarafin yonu.</summary>
    [JsonPropertyName("S")]
    public OrderSide Side { get; init; }

    /// <summary>["<c>T</c>"] Islem zamani.</summary>
    [JsonPropertyName("T")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime Timestamp { get; init; }
}
