namespace TRCrypto.Paribu;

/// <summary>Paribu API adresleri.</summary>
public class ParibuApiAddresses
{
    /// <summary>REST API taban adresi.</summary>
    public string RestClientAddress { get; set; } = string.Empty;

    /// <summary>Piyasa verisi WebSocket (V2) adresi.</summary>
    public string SocketClientAddress { get; set; } = string.Empty;

    /// <summary>Paribu'nun canli ortam adresleri.</summary>
    /// <remarks>
    /// Yollar tabana dogrudan eklenir, <c>/api</c> oneki yoktur. <c>www.paribu.com</c>
    /// kullanilmaz: tanimsiz yollara HTTP 200 ile HTML dondurur.
    /// </remarks>
    public static ParibuApiAddresses Default { get; } = new()
    {
        RestClientAddress = "https://api.paribu.com",
        SocketClientAddress = "wss://api.paribu.com/v1/wapi/stream"
    };
}
