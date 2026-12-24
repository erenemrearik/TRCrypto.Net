using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;

namespace TRCrypto.Bitlo.Clients.SpotApi;

/// <summary>Ince taneli (V2) paylasilan API arayuzleri.</summary>
/// <remarks>Her uye V1 uygulamasina delege eder; secenek nesneleri de ortaktir.</remarks>
internal partial class BitloSocketClientSpotApi : IBitloSocketClientSpotSharedApi
{
    #region ISubscribeTickerSocket

    SubscribeTickerOptions ISubscribeTickerSocket.SubscribeTickerOptions
        => ((ITickerSocketClient)this).SubscribeTickerOptions;

    Task<WebSocketResult<UpdateSubscription>> ISubscribeTickerSocket.SubscribeToTickerUpdatesAsync(
        SubscribeTickerRequest request, Action<DataEvent<SharedTicker>> handler, CancellationToken ct)
        => ((ITickerSocketClient)this).SubscribeToTickerUpdatesAsync(
            request, update => handler(update.ToType<SharedTicker>(update.Data)), ct);

    #endregion

    #region ISubscribeAllTickersSocket

    SubscribeTickersOptions ISubscribeAllTickersSocket.SubscribeAllTickersOptions
        => ((ITickersSocketClient)this).SubscribeAllTickersOptions;

    Task<WebSocketResult<UpdateSubscription>> ISubscribeAllTickersSocket.SubscribeToAllTickersUpdatesAsync(
        SubscribeAllTickersRequest request, Action<DataEvent<SharedTicker[]>> handler, CancellationToken ct)
        => ((ITickersSocketClient)this).SubscribeToAllTickersUpdatesAsync(
            request, update => handler(update.ToType(update.Data.Cast<SharedTicker>().ToArray())), ct);

    #endregion

    #region ISubscribeOrderBookSocket

    SubscribeOrderBookOptions ISubscribeOrderBookSocket.SubscribeOrderBookOptions
        => ((IOrderBookSocketClient)this).SubscribeOrderBookOptions;

    Task<WebSocketResult<UpdateSubscription>> ISubscribeOrderBookSocket.SubscribeToOrderBookUpdatesAsync(
        SubscribeOrderBookRequest request, Action<DataEvent<SharedOrderBook>> handler, CancellationToken ct)
        => ((IOrderBookSocketClient)this).SubscribeToOrderBookUpdatesAsync(request, handler, ct);

    #endregion
}
