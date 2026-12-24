using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;

namespace TRCrypto.Bitlo.Interfaces.Clients;

/// <summary>Bitlo WebSocket istemcisi.</summary>
/// <remarks>Borsa yalnizca herkese acik akis sunar.</remarks>
public interface IBitloSocketClient : ISocketClient<BitloCredentials>
{
    /// <summary>Spot piyasa akislari.</summary>
    IBitloSocketClientSpotApi SpotApi { get; }
}
