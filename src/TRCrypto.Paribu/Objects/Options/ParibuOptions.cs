namespace TRCrypto.Paribu.Objects.Options;

/// <summary>
/// <see cref="ParibuServiceCollectionExtensions.AddTRCryptoParibu"/> icin secenekler.
/// </summary>
public class ParibuOptions
{
    /// <summary>REST istemcisi secenekleri.</summary>
    public ParibuRestOptions Rest { get; } = new();

    /// <summary>WebSocket istemcisi secenekleri.</summary>
    public ParibuSocketOptions Socket { get; } = new();

    /// <summary>Tum istemcilere uygulanacak kimlik bilgisi.</summary>
    public ParibuCredentials? ApiCredentials { get; set; }
}
