namespace TRCrypto.Bitlo;

/// <summary>Bitlo API adresleri.</summary>
public class BitloApiAddresses
{
    /// <summary>Piyasa verisi REST adresi.</summary>
    public string RestClientAddress { get; set; } = string.Empty;

    /// <summary>Mum verisinin sunuldugu ayri REST adresi.</summary>
    public string KlineClientAddress { get; set; } = string.Empty;

    /// <summary>WebSocket akis adresi.</summary>
    /// <remarks>
    /// Belgedeki <c>/ws</c> yolu bir SockJS ucudur ve dogrudan WebSocket baglantisini 400 ile
    /// reddeder. Ham WebSocket, SockJS'in <c>/websocket</c> alt yolundadir (D-63).
    /// </remarks>
    public string SocketClientAddress { get; set; } = string.Empty;

    /// <summary>Bitlo'nun canli ortam adresleri.</summary>
    /// <remarks>
    /// Mumlar piyasa verisinden ayri bir sunucudadir. Hesap ve emir uclari ucuncu bir adreste
    /// (<c>api.bitlo.com</c>) durur ve bu surumde kullanilmaz.
    /// </remarks>
    public static BitloApiAddresses Default { get; } = new()
    {
        RestClientAddress = "https://api4.bitlo.com",
        KlineClientAddress = "https://api3.bitlo.com",
        SocketClientAddress = "wss://api4.bitlo.com/ws/websocket"
    };
}
