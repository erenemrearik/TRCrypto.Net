using CryptoExchange.Net.SharedApis;

namespace TRCrypto.Bitlo.Interfaces.Clients.SpotApi;

/// <summary>Bitlo spot WebSocket API'sinin borsadan bagimsiz (shared) yuzeyi.</summary>
/// <remarks>Islem ve en iyi fiyat arayuzleri yoktur; borsa bunlari akis olarak vermez.</remarks>
public interface IBitloSocketClientSpotApiShared :
    ISharedClient,
    ITickerSocketClient,
    ITickersSocketClient,
    IOrderBookSocketClient
{
}
