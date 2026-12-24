using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;

namespace TRCrypto.Bitlo.Interfaces.Clients;

/// <summary>
/// Bitlo REST API istemcisi.
/// </summary>
/// <remarks>Istemci uzun omurludur; her istek icin yeni bir ornek olusturmayin.</remarks>
public interface IBitloRestClient : IRestClient
{
    /// <summary>Spot API.</summary>
    IBitloRestClientSpotApi SpotApi { get; }
}
