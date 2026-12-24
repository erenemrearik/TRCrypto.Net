namespace TRCrypto.Bitlo.Enums;

/// <summary>Bir islemin ya da emrin yonu.</summary>
[JsonConverter(typeof(EnumConverter<OrderSide>))]
public enum OrderSide
{
    /// <summary>["<c>BUY</c>"] Alis.</summary>
    [Map("BUY")]
    Buy,

    /// <summary>["<c>SELL</c>"] Satis.</summary>
    [Map("SELL")]
    Sell
}
