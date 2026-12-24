namespace TRCrypto.Bitlo.Enums;

/// <summary>Varlik turu.</summary>
[JsonConverter(typeof(EnumConverter<AssetType>))]
public enum AssetType
{
    /// <summary>["<c>CRYPTO</c>"] Kripto varlik.</summary>
    [Map("CRYPTO")]
    Crypto,

    /// <summary>["<c>FIAT</c>"] Itibari para.</summary>
    [Map("FIAT")]
    Fiat
}
