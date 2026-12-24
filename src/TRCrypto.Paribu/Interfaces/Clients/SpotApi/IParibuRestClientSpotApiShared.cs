using CryptoExchange.Net.SharedApis;

namespace TRCrypto.Paribu.Interfaces.Clients.SpotApi;

/// <summary>
/// Paribu spot REST API'sinin borsadan bagimsiz (shared) yuzeyi.
/// </summary>
/// <remarks>
/// Bu surumde yalnizca herkese acik veri sunulur; bakiye ve emir arayuzleri kimlik
/// dogrulama canli olarak dogrulandiginda eklenecektir. Uygulanmamis bir arayuzu
/// bildirmek <c>Discover()</c> ciktisini yaniltici hale getirirdi. Mum arayuzu de yoktur;
/// borsa boyle bir uc sunmaz.
/// </remarks>
public interface IParibuRestClientSpotApiShared :
    ISharedClient,
    ISpotSymbolRestClient,
    ISpotTickerRestClient,
    IOrderBookRestClient,
    IRecentTradeRestClient
{
}
