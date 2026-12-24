using CryptoExchange.Net.SharedApis;

namespace TRCrypto.Bitlo.Interfaces.Clients.SpotApi;

/// <summary>WebSocket paylasilan yuzeyinin ince taneli (V2) gorunumu.</summary>
/// <remarks>
/// <see cref="IBitloSocketClientSpotApiShared"/> ile ayni nesnedir ama ondan ayri tutulur: V1 ve
/// V2 ayni adli uyeler tasir, birlestirmek kullanici kodunda belirsizlik hatasina yol acar.
/// </remarks>
public interface IBitloSocketClientSpotSharedApi :
    ISharedApi,
    ISubscribeTickerSocket,
    ISubscribeAllTickersSocket,
    ISubscribeOrderBookSocket
{
}
