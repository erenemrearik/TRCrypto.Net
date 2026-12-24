using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Paribu.Interfaces.Clients.SpotApi;

namespace TRCrypto.Paribu.Clients.SpotApi;

/// <summary>
/// CryptoExchange.Net 13 ile gelen ince taneli (V2) paylasilan API arayuzleri.
/// </summary>
/// <remarks>
/// <para>
/// Her V2 uyesi ayni sinifin V1 uygulamasina delege eder; davranis tek yerde durur.
/// Secenek ozellikleri V1 ile ayni nesneyi dondurur, bu yuzden dogrulama kurallari
/// ve yetenek listesi tek bir yapilandirmayi paylasir.
/// </para>
/// <para>
/// V2 arayuzleri istege bagli degildir: 13 surumunde istek dogrulamasi
/// (<c>ValidateRequest</c>) yalnizca V2 yetenek arayuzunu kabul eder. Bunlar
/// uygulanmadan borsaya ozgu sinirlar (kademe sayisi, aralik gibi) denetlenemezdi.
/// </para>
/// </remarks>
internal partial class ParibuSocketClientSpotApi : IParibuSocketClientSpotSharedApi
{
    #region ISubscribeBookTickerSocket

    SubscribeBookTickerOptions ISubscribeBookTickerSocket.SubscribeBookTickerOptions => ((IBookTickerSocketClient)this).SubscribeBookTickerOptions;

    Task<WebSocketResult<UpdateSubscription>> ISubscribeBookTickerSocket.SubscribeToBookTickerUpdatesAsync(
        SubscribeBookTickerRequest request,
        Action<DataEvent<SharedBookTicker>> handler,
        CancellationToken ct)
        => ((IBookTickerSocketClient)this).SubscribeToBookTickerUpdatesAsync(request, handler, ct);

    #endregion

    #region ISubscribeTradesSocket

    SubscribeTradeOptions ISubscribeTradesSocket.SubscribeTradeOptions => ((ITradeSocketClient)this).SubscribeTradeOptions;

    Task<WebSocketResult<UpdateSubscription>> ISubscribeTradesSocket.SubscribeToTradeUpdatesAsync(
        SubscribeTradeRequest request,
        Action<DataEvent<SharedTrade[]>> handler,
        CancellationToken ct)
        => ((ITradeSocketClient)this).SubscribeToTradeUpdatesAsync(request, handler, ct);

    #endregion

    #region ISubscribeOrderBookSocket

    SubscribeOrderBookOptions ISubscribeOrderBookSocket.SubscribeOrderBookOptions => ((IOrderBookSocketClient)this).SubscribeOrderBookOptions;

    Task<WebSocketResult<UpdateSubscription>> ISubscribeOrderBookSocket.SubscribeToOrderBookUpdatesAsync(
        SubscribeOrderBookRequest request,
        Action<DataEvent<SharedOrderBook>> handler,
        CancellationToken ct)
        => ((IOrderBookSocketClient)this).SubscribeToOrderBookUpdatesAsync(request, handler, ct);

    #endregion
}
