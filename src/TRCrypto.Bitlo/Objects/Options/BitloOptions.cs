namespace TRCrypto.Bitlo.Objects.Options;

/// <summary>
/// <see cref="BitloServiceCollectionExtensions.AddTRCryptoBitlo"/> icin secenekler.
/// </summary>
public class BitloOptions
{
    /// <summary>REST istemcisi secenekleri.</summary>
    public BitloRestOptions Rest { get; } = new();

    /// <summary>WebSocket istemcisi secenekleri.</summary>
    public BitloSocketOptions Socket { get; } = new();

    /// <summary>Tum istemcilere uygulanacak kimlik bilgisi.</summary>
    public BitloCredentials? ApiCredentials { get; set; }
}
