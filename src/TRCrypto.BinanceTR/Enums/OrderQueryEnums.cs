namespace TRCrypto.BinanceTR.Enums;

/// <summary>Emir listesinin kapsami.</summary>
/// <remarks>
/// Borsa bunu <c>type</c> parametresiyle alir. Ayni adli yanit alani emir turunu
/// (<see cref="OrderType"/>) tasir; ikisi farkli seylerdir.
/// </remarks>
[JsonConverter(typeof(EnumConverter<OrderQueryScope>))]
public enum OrderQueryScope
{
    /// <summary>["<c>-1</c>"] Acik ve gecmis emirlerin tumu.</summary>
    [Map("-1")]
    All = -1,

    /// <summary>["<c>1</c>"] Yalnizca acik emirler.</summary>
    [Map("1")]
    Open = 1,

    /// <summary>["<c>2</c>"] Yalnizca gecmis emirler.</summary>
    [Map("2")]
    History = 2
}

/// <summary>Bir kimlikten baslayan aramanin yonu.</summary>
[JsonConverter(typeof(EnumConverter<QueryDirection>))]
public enum QueryDirection
{
    /// <summary>["<c>prev</c>"] Verilen kimlikten baslayarak artan sirada.</summary>
    [Map("prev")]
    Ascending,

    /// <summary>["<c>next</c>"] Verilen kimlikten baslayarak azalan sirada.</summary>
    [Map("next")]
    Descending
}
