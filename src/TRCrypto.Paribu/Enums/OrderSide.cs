namespace TRCrypto.Paribu.Enums;

/// <summary>Bir islemin ya da emrin yonu.</summary>
/// <remarks>
/// REST kucuk harf (<c>buy</c>), V2 akislari buyuk harf (<c>BUY</c>) gonderir; ikisi de
/// eslenir.
/// </remarks>
[JsonConverter(typeof(EnumConverter<OrderSide>))]
public enum OrderSide
{
    /// <summary>["<c>buy</c>"] Alis.</summary>
    [Map("buy", "BUY", "Buy")]
    Buy,

    /// <summary>["<c>sell</c>"] Satis.</summary>
    [Map("sell", "SELL", "Sell")]
    Sell
}
