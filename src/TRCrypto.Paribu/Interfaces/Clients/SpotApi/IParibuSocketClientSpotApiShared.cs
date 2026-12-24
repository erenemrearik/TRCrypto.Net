using CryptoExchange.Net.SharedApis;

namespace TRCrypto.Paribu.Interfaces.Clients.SpotApi;

/// <summary>
/// Paribu spot WebSocket API'sinin borsadan bagimsiz (shared) yuzeyi.
/// </summary>
/// <remarks>
/// Bu yuzeyde yalnizca herkese acik akislar bulunur. Kullaniciya ozel akislar borsanin
/// ozel WebSocket adresini ve imzali bir oturum acmayi gerektirir; bu surumde
/// uygulanmamistir. Ticker arayuzu yoktur: borsa 24 saatlik ozeti akis olarak vermez.
/// </remarks>
public interface IParibuSocketClientSpotApiShared :
    ISharedClient,
    IBookTickerSocketClient,
    ITradeSocketClient,
    IOrderBookSocketClient
{
}
