using TRCrypto.Paribu.Interfaces.Clients.SpotApi;

namespace TRCrypto.Paribu.Interfaces.Clients;

/// <summary>Paribu WebSocket istemcisi.</summary>
/// <remarks>Bu surumde yalnizca herkese acik akislar sunulur.</remarks>
public interface IParibuSocketClient : ISocketClient<ParibuCredentials>
{
    /// <summary>Spot piyasa akislari.</summary>
    IParibuSocketClientSpotApi SpotApi { get; }
}
