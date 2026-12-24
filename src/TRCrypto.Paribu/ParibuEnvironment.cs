namespace TRCrypto.Paribu;

/// <summary>Paribu calisma ortamlari.</summary>
/// <remarks>Paribu bir test/sandbox ortami sunmaz; yalnizca canli ortam tanimlidir.</remarks>
public class ParibuEnvironment : TradeEnvironment
{
    /// <summary>REST API taban adresi.</summary>
    public string RestBaseAddress { get; }

    /// <summary>WebSocket adresi.</summary>
    public string SocketBaseAddress { get; }

    internal ParibuEnvironment(string name, string restBaseAddress, string socketBaseAddress)
        : base(name)
    {
        RestBaseAddress = restBaseAddress;
        SocketBaseAddress = socketBaseAddress;
    }

    /// <summary>Bagimlilik enjeksiyonu icin kurucu.</summary>
#pragma warning disable CS8618
    public ParibuEnvironment() : base(TradeEnvironmentNames.Live)
#pragma warning restore CS8618
    {
    }

    /// <summary>Canli ortam.</summary>
    public static ParibuEnvironment Live { get; } = new(
        TradeEnvironmentNames.Live,
        ParibuApiAddresses.Default.RestClientAddress,
        ParibuApiAddresses.Default.SocketClientAddress);

    /// <summary>Tanimli ortam adlari.</summary>
    public static string[] All => [Live.Name];

    /// <summary>Adina gore ortam dondurur.</summary>
    /// <param name="name">Ortam adi.</param>
    /// <returns>Bulunan ortam; bulunamazsa <c>null</c>.</returns>
    public static ParibuEnvironment? GetEnvironmentByName(string? name)
        => name switch
        {
            TradeEnvironmentNames.Live => Live,
            "" => Live,
            null => Live,
            _ => default
        };

    /// <summary>Ozel bir ortam olusturur.</summary>
    /// <param name="name">Ortam adi.</param>
    /// <param name="restAddress">REST taban adresi.</param>
    /// <param name="socketAddress">WebSocket adresi.</param>
    /// <returns>Olusturulan ortam.</returns>
    public static ParibuEnvironment CreateCustom(string name, string restAddress, string socketAddress)
        => new(name, restAddress, socketAddress);
}
