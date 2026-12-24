using TRCrypto.Paribu.Interfaces.Clients.SpotApi;

namespace TRCrypto.Paribu.Interfaces.Clients;

/// <summary>
/// Paribu REST API istemcisi.
/// </summary>
/// <remarks>Istemci uzun omurludur; her istek icin yeni bir ornek olusturmayin.</remarks>
public interface IParibuRestClient : IRestClient
{
    /// <summary>Spot API.</summary>
    IParibuRestClientSpotApi SpotApi { get; }
}
