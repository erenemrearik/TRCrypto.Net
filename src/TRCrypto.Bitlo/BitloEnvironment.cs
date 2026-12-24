namespace TRCrypto.Bitlo;

/// <summary>Bitlo calisma ortamlari.</summary>
/// <remarks>Bitlo bir test/sandbox ortami belgelemez; yalnizca canli ortam tanimlidir.</remarks>
public class BitloEnvironment : TradeEnvironment
{
    /// <summary>Piyasa verisi REST adresi.</summary>
    public string RestBaseAddress { get; }

    /// <summary>Mum verisi REST adresi.</summary>
    public string KlineBaseAddress { get; }

    /// <summary>WebSocket akis adresi.</summary>
    public string SocketBaseAddress { get; }

    internal BitloEnvironment(
        string name, string restBaseAddress, string klineBaseAddress, string socketBaseAddress)
        : base(name)
    {
        RestBaseAddress = restBaseAddress;
        KlineBaseAddress = klineBaseAddress;
        SocketBaseAddress = socketBaseAddress;
    }

    /// <summary>Bagimlilik enjeksiyonu icin kurucu.</summary>
#pragma warning disable CS8618
    public BitloEnvironment() : base(TradeEnvironmentNames.Live)
#pragma warning restore CS8618
    {
    }

    /// <summary>Canli ortam.</summary>
    public static BitloEnvironment Live { get; } = new(
        TradeEnvironmentNames.Live,
        BitloApiAddresses.Default.RestClientAddress,
        BitloApiAddresses.Default.KlineClientAddress,
        BitloApiAddresses.Default.SocketClientAddress);

    /// <summary>Tanimli ortam adlari.</summary>
    public static string[] All => [Live.Name];

    /// <summary>Adina gore ortam dondurur.</summary>
    /// <param name="name">Ortam adi.</param>
    /// <returns>Bulunan ortam; bulunamazsa <c>null</c>.</returns>
    public static BitloEnvironment? GetEnvironmentByName(string? name)
        => name switch
        {
            TradeEnvironmentNames.Live => Live,
            "" => Live,
            null => Live,
            _ => default
        };

    /// <summary>Ozel bir ortam olusturur.</summary>
    /// <param name="name">Ortam adi.</param>
    /// <param name="restAddress">Piyasa verisi REST adresi.</param>
    /// <param name="klineAddress">Mum verisi REST adresi.</param>
    /// <param name="socketAddress">WebSocket akis adresi.</param>
    /// <returns>Olusturulan ortam.</returns>
    public static BitloEnvironment CreateCustom(
        string name, string restAddress, string klineAddress, string socketAddress)
        => new(name, restAddress, klineAddress, socketAddress);
}
