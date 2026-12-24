namespace TRCrypto.Bitlo.Objects.Models;

/// <summary>Borsanin parite ve varlik tanimlari.</summary>
[SerializationModel]
public record BitloExchangeInfo
{
    /// <summary>["<c>markets</c>"] Pariteler ve islem kurallari.</summary>
    [JsonPropertyName("markets")]
    public BitloSymbol[] Symbols { get; init; } = [];

    /// <summary>["<c>assets</c>"] Varliklar.</summary>
    [JsonPropertyName("assets")]
    public BitloAsset[] Assets { get; init; } = [];
}

/// <summary>Bir paritenin islem kurallari.</summary>
[SerializationModel]
public record BitloSymbol
{
    /// <summary>["<c>code</c>"] Native parite adi, ornegin <c>BTC-TRY</c>.</summary>
    [JsonPropertyName("code")]
    public string Name { get; init; } = string.Empty;

    /// <summary>["<c>baseAssetCode</c>"] Base varlik.</summary>
    [JsonPropertyName("baseAssetCode")]
    public string BaseAsset { get; init; } = string.Empty;

    /// <summary>["<c>quoteAssetCode</c>"] Quote varlik: <c>TRY</c> ya da <c>USDT</c>.</summary>
    [JsonPropertyName("quoteAssetCode")]
    public string QuoteAsset { get; init; } = string.Empty;

    /// <summary>["<c>tradingEnabled</c>"] Parite isleme acik mi. Liste kapali pariteleri de icerir.</summary>
    [JsonPropertyName("tradingEnabled")]
    public bool IsTrading { get; init; }

    /// <summary>["<c>tradeDisabledReason</c>"] Islemin kapatilma nedeni; acik paritede <c>null</c>.</summary>
    [JsonPropertyName("tradeDisabledReason")]
    public string? DisabledReason { get; init; }

    /// <summary>["<c>minimumPrice</c>"] En dusuk emir fiyati.</summary>
    [JsonPropertyName("minimumPrice")]
    public decimal MinPrice { get; init; }

    /// <summary>["<c>maximumPrice</c>"] En yuksek emir fiyati.</summary>
    [JsonPropertyName("maximumPrice")]
    public decimal MaxPrice { get; init; }

    /// <summary>["<c>priceStep</c>"] En kucuk fiyat adimi.</summary>
    [JsonPropertyName("priceStep")]
    public decimal PriceStep { get; init; }

    /// <summary>["<c>priceStepCount</c>"] Fiyattaki ondalik basamak sayisi.</summary>
    [JsonPropertyName("priceStepCount")]
    public int PriceDecimals { get; init; }

    /// <summary>["<c>minimumQuantity</c>"] En kucuk emir miktari.</summary>
    [JsonPropertyName("minimumQuantity")]
    public decimal MinQuantity { get; init; }

    /// <summary>["<c>maximumQuantity</c>"] En buyuk emir miktari.</summary>
    [JsonPropertyName("maximumQuantity")]
    public decimal MaxQuantity { get; init; }

    /// <summary>["<c>quantityStep</c>"] En kucuk miktar adimi.</summary>
    [JsonPropertyName("quantityStep")]
    public decimal QuantityStep { get; init; }

    /// <summary>["<c>quantityStepCount</c>"] Miktardaki ondalik basamak sayisi.</summary>
    [JsonPropertyName("quantityStepCount")]
    public int QuantityDecimals { get; init; }

    /// <summary>["<c>minimumNotionalValue</c>"] Quote varlik cinsinden en kucuk emir tutari.</summary>
    [JsonPropertyName("minimumNotionalValue")]
    public decimal MinNotionalValue { get; init; }
}

/// <summary>Borsada tanimli bir varlik.</summary>
[SerializationModel]
public record BitloAsset
{
    /// <summary>["<c>code</c>"] Varlik kodu, ornegin <c>BTC</c>.</summary>
    [JsonPropertyName("code")]
    public string Name { get; init; } = string.Empty;

    /// <summary>["<c>name</c>"] Varligin tam adi.</summary>
    [JsonPropertyName("name")]
    public string FullName { get; init; } = string.Empty;

    /// <summary>["<c>type</c>"] Kripto varlik mi, itibari para mi.</summary>
    [JsonPropertyName("type")]
    public AssetType Type { get; init; }

    /// <summary>["<c>scale</c>"] Bakiyedeki ondalik basamak sayisi.</summary>
    [JsonPropertyName("scale")]
    public int Decimals { get; init; }

    /// <summary>["<c>depositEnabled</c>"] Yatirma acik mi.</summary>
    [JsonPropertyName("depositEnabled")]
    public bool DepositEnabled { get; init; }

    /// <summary>["<c>withdrawEnabled</c>"] Cekme acik mi.</summary>
    [JsonPropertyName("withdrawEnabled")]
    public bool WithdrawEnabled { get; init; }
}

/// <summary>Bir paritenin son 24 saatlik ozeti.</summary>
/// <remarks>Yanit bir zaman damgasi tasimaz.</remarks>
[SerializationModel]
public record BitloTicker
{
    /// <summary>["<c>marketCode</c>"] Native parite adi.</summary>
    [JsonPropertyName("marketCode")]
    public string Symbol { get; init; } = string.Empty;

    /// <summary>["<c>currentQuote</c>"] Son islem fiyati.</summary>
    [JsonPropertyName("currentQuote")]
    public decimal LastPrice { get; init; }

    /// <summary>["<c>ask</c>"] En iyi satis fiyati; o yonde emir yoksa <c>0</c>.</summary>
    [JsonPropertyName("ask")]
    public decimal BestAskPrice { get; init; }

    /// <summary>["<c>bid</c>"] En iyi alis fiyati; o yonde emir yoksa <c>0</c>.</summary>
    [JsonPropertyName("bid")]
    public decimal BestBidPrice { get; init; }

    /// <summary>["<c>highestQuote24h</c>"] En yuksek fiyat.</summary>
    [JsonPropertyName("highestQuote24h")]
    public decimal HighPrice { get; init; }

    /// <summary>["<c>lowestQuote24h</c>"] En dusuk fiyat.</summary>
    [JsonPropertyName("lowestQuote24h")]
    public decimal LowPrice { get; init; }

    /// <summary>["<c>weightedAverage24h</c>"] Hacim agirlikli ortalama fiyat.</summary>
    [JsonPropertyName("weightedAverage24h")]
    public decimal WeightedAveragePrice { get; init; }

    /// <summary>["<c>volume24h</c>"] Base varlik cinsinden hacim.</summary>
    [JsonPropertyName("volume24h")]
    public decimal Volume { get; init; }

    /// <summary>["<c>notionalVolume24h</c>"] Quote varlik cinsinden hacim.</summary>
    [JsonPropertyName("notionalVolume24h")]
    public decimal QuoteVolume { get; init; }

    /// <summary>["<c>change24h</c>"] Mutlak fiyat degisimi.</summary>
    [JsonPropertyName("change24h")]
    public decimal PriceChange { get; init; }

    /// <summary>["<c>change24hPercent</c>"] Yuzde degisim; <c>2.66</c> yuzde 2,66 demektir.</summary>
    [JsonPropertyName("change24hPercent")]
    public decimal ChangePercentage { get; init; }
}

/// <summary>Emir defterinin anlik goruntusu.</summary>
[SerializationModel]
public record BitloOrderBook
{
    /// <summary>["<c>sequenceId</c>"] Defterin sira numarasi.</summary>
    [JsonPropertyName("sequenceId")]
    public long Sequence { get; init; }

    /// <summary>["<c>bids</c>"] Alis kademeleri, en yuksek fiyat basta.</summary>
    [JsonPropertyName("bids")]
    public BitloOrderBookEntry[] Bids { get; init; } = [];

    /// <summary>["<c>asks</c>"] Satis kademeleri, en dusuk fiyat basta.</summary>
    [JsonPropertyName("asks")]
    public BitloOrderBookEntry[] Asks { get; init; } = [];
}

/// <summary>Emir defterindeki tek bir kademe.</summary>
/// <remarks>
/// Borsa kademeyi dizi degil, anahtarlari <c>"0"</c> (fiyat) ve <c>"1"</c> (miktar) olan bir
/// nesne olarak gonderir. Anahtarlarin sirasi degisir; siraya gore okumak fiyatla miktarin yerini
/// degistirirdi.
/// </remarks>
[SerializationModel]
public record BitloOrderBookEntry : ISymbolOrderBookEntry
{
    /// <summary>["<c>0</c>"] Kademe fiyati.</summary>
    [JsonPropertyName("0")]
    public decimal Price { get; set; }

    /// <summary>["<c>1</c>"] Kademedeki miktar.</summary>
    [JsonPropertyName("1")]
    public decimal Quantity { get; set; }
}

/// <summary>Gerceklesmis bir islem.</summary>
/// <remarks>
/// Borsa islem kimligi vermez; emir ve musteri alanlarini <c>del</c> metniyle maskeler, bu yuzden
/// modele alinmadilar.
/// </remarks>
[SerializationModel]
public record BitloTrade
{
    /// <summary>["<c>marketCode</c>"] Native parite adi.</summary>
    [JsonPropertyName("marketCode")]
    public string Symbol { get; init; } = string.Empty;

    /// <summary>["<c>price</c>"] Islem fiyati.</summary>
    [JsonPropertyName("price")]
    public decimal Price { get; init; }

    /// <summary>["<c>quantity</c>"] Base varlik cinsinden miktar.</summary>
    [JsonPropertyName("quantity")]
    public decimal Quantity { get; init; }

    /// <summary>["<c>value</c>"] Quote varlik cinsinden tutar.</summary>
    [JsonPropertyName("value")]
    public decimal QuoteQuantity { get; init; }

    /// <summary>["<c>side</c>"] Islemin yonu.</summary>
    [JsonPropertyName("side")]
    public OrderSide Side { get; init; }

    /// <summary>["<c>timestamp</c>"] Islem zamani (UTC).</summary>
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; init; }
}

/// <summary>Bir mum.</summary>
/// <remarks>Islem olmayan aralik da gelir: dort fiyat son fiyata esit, hacim sifirdir.</remarks>
public record BitloKline
{
    /// <summary>Acilis zamani (UTC).</summary>
    public DateTime OpenTime { get; init; }

    /// <summary>Acilis fiyati.</summary>
    public decimal OpenPrice { get; init; }

    /// <summary>En yuksek fiyat.</summary>
    public decimal HighPrice { get; init; }

    /// <summary>En dusuk fiyat.</summary>
    public decimal LowPrice { get; init; }

    /// <summary>Kapanis fiyati.</summary>
    public decimal ClosePrice { get; init; }

    /// <summary>Base varlik cinsinden hacim.</summary>
    public decimal Volume { get; init; }
}
