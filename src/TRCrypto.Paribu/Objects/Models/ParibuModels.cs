using System.Globalization;
using System.Text.Json;

namespace TRCrypto.Paribu.Objects.Models;

/// <summary>Bir paritenin islem kurallari.</summary>
/// <remarks>
/// Borsa parite adini nesnenin icinde degil anahtar olarak gonderir; <see cref="Name"/>
/// istemci tarafindan doldurulur.
/// </remarks>
public record ParibuSymbol
{
    /// <summary>Native parite adi, ornegin <c>btc_tl</c>.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Native base varlik, ornegin <c>btc</c>.</summary>
    public string BaseAsset { get; init; } = string.Empty;

    /// <summary>Native quote varlik: <c>tl</c> ya da <c>usdt</c>.</summary>
    public string QuoteAsset { get; init; } = string.Empty;

    /// <summary>Fiyattaki ondalik basamak sayisi.</summary>
    public int PriceDecimals { get; init; }

    /// <summary>Miktardaki ondalik basamak sayisi.</summary>
    public int QuantityDecimals { get; init; }

    /// <summary>En kucuk fiyat adimi.</summary>
    public decimal PriceStep { get; init; }

    /// <summary>En kucuk miktar adimi.</summary>
    public decimal QuantityStep { get; init; }

    /// <summary>
    /// Islemin durdurulma nedeni; islem goren paritede <c>null</c>.
    /// </summary>
    /// <remarks>
    /// Mantiksal bir deger degil metindir (<c>system_messages.market_suspended</c>,
    /// <c>pre-launch</c>) ve normal paritelerde hic gonderilmez.
    /// </remarks>
    public string? SuspendedReason { get; init; }

    /// <summary>Parite listeden kaldirilmis mi.</summary>
    public bool Unlisted { get; init; }

    /// <summary>Listelenme zamani; borsa her paritede bildirmez.</summary>
    public DateTime? ListingTime { get; init; }

    /// <summary>
    /// Parite islem goruyor mu: ne durdurulmus ne listeden kaldirilmis.
    /// </summary>
    /// <remarks>
    /// Yapilandirma, kaldirilmis pariteleri de listeler. 24 Aralik 2026'da 475 pariteden
    /// 16'si boyleydi ve hicbirinin ticker'i yoktu.
    /// </remarks>
    public bool IsTrading => string.IsNullOrEmpty(SuspendedReason) && !Unlisted;
}

/// <summary>Borsanin gonderdigi haliyle parite yapilandirmasi.</summary>
[SerializationModel]
internal record ParibuMarketConfig
{
    [JsonPropertyName("pairs")]
    public ParibuMarketPairs Pairs { get; init; } = new();

    [JsonPropertyName("precisions")]
    public ParibuMarketPrecisions Precisions { get; init; } = new();

    [JsonPropertyName("steps")]
    public ParibuMarketSteps Steps { get; init; } = new();

    [JsonPropertyName("suspended")]
    public string? Suspended { get; init; }

    [JsonPropertyName("unlisted")]
    public bool Unlisted { get; init; }

    [JsonPropertyName("listing_date")]
    public DateTime? ListingDate { get; init; }

    public ParibuSymbol ToSymbol(string name) => new()
    {
        Name = name,
        BaseAsset = Pairs.Market,
        QuoteAsset = Pairs.Payment,
        PriceDecimals = Precisions.Price,
        QuantityDecimals = Precisions.Amount,
        PriceStep = Steps.Price,
        QuantityStep = Steps.Amount,
        SuspendedReason = Suspended,
        Unlisted = Unlisted,
        ListingTime = ListingDate
    };
}

[SerializationModel]
internal record ParibuMarketPairs
{
    [JsonPropertyName("market")]
    public string Market { get; init; } = string.Empty;

    [JsonPropertyName("payment")]
    public string Payment { get; init; } = string.Empty;
}

[SerializationModel]
internal record ParibuMarketPrecisions
{
    [JsonPropertyName("price")]
    public int Price { get; init; }

    [JsonPropertyName("amount")]
    public int Amount { get; init; }
}

[SerializationModel]
internal record ParibuMarketSteps
{
    [JsonPropertyName("price")]
    public decimal Price { get; init; }

    [JsonPropertyName("amount")]
    public decimal Amount { get; init; }
}

/// <summary>Bir paritenin son 24 saatlik ozeti.</summary>
[SerializationModel]
public record ParibuTicker
{
    /// <summary>["<c>market</c>"] Native parite adi.</summary>
    [JsonPropertyName("market")]
    public string Symbol { get; init; } = string.Empty;

    /// <summary>["<c>first</c>"] 24 saat onceki fiyat.</summary>
    [JsonPropertyName("first")]
    public decimal OpenPrice { get; init; }

    /// <summary>["<c>last</c>"] Son islem fiyati.</summary>
    [JsonPropertyName("last")]
    public decimal LastPrice { get; init; }

    /// <summary>["<c>high</c>"] En yuksek fiyat.</summary>
    [JsonPropertyName("high")]
    public decimal HighPrice { get; init; }

    /// <summary>["<c>low</c>"] En dusuk fiyat.</summary>
    [JsonPropertyName("low")]
    public decimal LowPrice { get; init; }

    /// <summary>["<c>average</c>"] Ortalama fiyat.</summary>
    [JsonPropertyName("average")]
    public decimal AveragePrice { get; init; }

    /// <summary>["<c>volume</c>"] Base varlik cinsinden hacim.</summary>
    [JsonPropertyName("volume")]
    public decimal Volume { get; init; }

    /// <summary>["<c>pair_volume</c>"] Quote varlik cinsinden hacim.</summary>
    [JsonPropertyName("pair_volume")]
    public decimal QuoteVolume { get; init; }

    /// <summary>["<c>change</c>"] Mutlak fiyat degisimi.</summary>
    [JsonPropertyName("change")]
    public decimal PriceChange { get; init; }

    /// <summary>["<c>percentage</c>"] Yuzde degisim; <c>-1.19</c> yuzde eksi 1,19 demektir.</summary>
    [JsonPropertyName("percentage")]
    public decimal ChangePercentage { get; init; }
}

/// <summary>Emir defterinin anlik goruntusu.</summary>
[SerializationModel]
public record ParibuOrderBook
{
    /// <summary>["<c>timestamp</c>"] Goruntunun zamani. Borsa <b>saniye</b> gonderir.</summary>
    [JsonPropertyName("timestamp")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime Timestamp { get; init; }

    /// <summary>["<c>seq</c>"] Parite bazinda sira numarasi.</summary>
    [JsonPropertyName("seq")]
    public long Sequence { get; init; }

    /// <summary>["<c>bids</c>"] Alis kademeleri, en yuksek fiyat basta.</summary>
    [JsonPropertyName("bids")]
    public ParibuOrderBookEntry[] Bids { get; init; } = [];

    /// <summary>["<c>asks</c>"] Satis kademeleri, en dusuk fiyat basta.</summary>
    [JsonPropertyName("asks")]
    public ParibuOrderBookEntry[] Asks { get; init; } = [];
}

/// <summary>
/// Emir defterindeki tek bir kademe.
/// </summary>
/// <remarks>Borsa kademeleri <c>[fiyat, miktar]</c> dizisi olarak gonderir.</remarks>
[JsonConverter(typeof(ParibuOrderBookEntryConverter))]
public record ParibuOrderBookEntry : ISymbolOrderBookEntry
{
    /// <summary>Kademe fiyati.</summary>
    public decimal Price { get; init; }

    /// <summary>Kademedeki miktar.</summary>
    public decimal Quantity { get; init; }

    decimal ISymbolOrderBookEntry.Price
    {
        get => Price;
        set => throw new NotSupportedException("Emir defteri kademesi degistirilemez.");
    }

    decimal ISymbolOrderBookEntry.Quantity
    {
        get => Quantity;
        set => throw new NotSupportedException("Emir defteri kademesi degistirilemez.");
    }
}

/// <summary>Iki elemanli fiyat/miktar dizisini nesneye cevirir.</summary>
internal class ParibuOrderBookEntryConverter : JsonConverter<ParibuOrderBookEntry>
{
    /// <inheritdoc />
    public override ParibuOrderBookEntry Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
            throw new JsonException("Emir defteri kademesi bir dizi olmalidir.");

        reader.Read();
        var price = ReadDecimal(ref reader);

        reader.Read();
        var quantity = ReadDecimal(ref reader);

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
        }

        return new ParibuOrderBookEntry { Price = price, Quantity = quantity };
    }

    /// <inheritdoc />
    public override void Write(
        Utf8JsonWriter writer, ParibuOrderBookEntry value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        writer.WriteStringValue(value.Price.ToString(CultureInfo.InvariantCulture));
        writer.WriteStringValue(value.Quantity.ToString(CultureInfo.InvariantCulture));
        writer.WriteEndArray();
    }

    private static decimal ReadDecimal(ref Utf8JsonReader reader)
        => reader.TokenType switch
        {
            JsonTokenType.String => decimal.Parse(
                reader.GetString()!, NumberStyles.Any, CultureInfo.InvariantCulture),
            JsonTokenType.Number => reader.GetDecimal(),
            _ => throw new JsonException("Kademe degeri sayi ya da metin olmalidir.")
        };
}

/// <summary>Gerceklesmis bir islem.</summary>
/// <remarks>Borsa bu ucta islem kimligi vermez.</remarks>
[SerializationModel]
public record ParibuTrade
{
    /// <summary>["<c>price</c>"] Islem fiyati.</summary>
    [JsonPropertyName("price")]
    public decimal Price { get; init; }

    /// <summary>["<c>amount</c>"] Islem miktari.</summary>
    [JsonPropertyName("amount")]
    public decimal Quantity { get; init; }

    /// <summary>["<c>time</c>"] Islem zamani. Borsa nanosaniye hassasiyetinde gonderir.</summary>
    [JsonPropertyName("time")]
    public DateTime Timestamp { get; init; }

    /// <summary>["<c>trade</c>"] Islemin yonu.</summary>
    [JsonPropertyName("trade")]
    public OrderSide Side { get; init; }
}
