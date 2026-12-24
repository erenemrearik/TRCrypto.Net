using CryptoExchange.Net.Objects.Sockets;
using TRCrypto.Paribu.Objects.Models.Socket;

namespace TRCrypto.Paribu.Interfaces.Clients.SpotApi;

/// <summary>
/// Paribu spot WebSocket API'si (V2).
/// </summary>
/// <remarks>
/// Akislar anahtarsizdir. Borsa bu API'yi beta olarak yayinlar ve mesaj biciminin
/// degisebilecegini belirtir. 24 saatlik ozet kanali yoktur.
/// </remarks>
public interface IParibuSocketClientSpotApi : ISocketApiClient<ParibuCredentials>, IDisposable
{
    /// <summary>Borsadan bagimsiz (shared) yuzey.</summary>
    IParibuSocketClientSpotApiShared SharedClient { get; }

    /// <summary>Borsadan bagimsiz yuzeyin ince taneli (V2) gorunumu.</summary>
    /// <remarks><see cref="SharedClient"/> ile ayni nesnedir; yeni kod icin tercih edilir.</remarks>
    IParibuSocketClientSpotSharedApi SharedApi { get; }

    /// <summary>Emir defterini dinler.</summary>
    /// <remarks>
    /// Her guncelleme defterin tamamini tasir, her yonde en fazla 100 kademe. Farklar
    /// kutuphanede birlestirilir; sira atlanirsa yeni goruntu otomatik istenir ve o ana
    /// kadar guncelleme gelmez.
    /// </remarks>
    /// <param name="symbol">Native parite adi, ornegin <c>btc_tl</c>.</param>
    /// <param name="onMessage">Her guncellemede cagrilir.</param>
    /// <param name="ct">Abonelik iptal belirteci.</param>
    Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookUpdatesAsync(
        string symbol, Action<DataEvent<ParibuStreamOrderBook>> onMessage, CancellationToken ct = default);

    /// <summary>En iyi alis ve satis fiyatini dinler.</summary>
    /// <param name="symbol">Native parite adi.</param>
    /// <param name="onMessage">Her guncellemede cagrilir; ayni deger yinelenebilir.</param>
    /// <param name="ct">Abonelik iptal belirteci.</param>
    Task<WebSocketResult<UpdateSubscription>> SubscribeToBookTickerUpdatesAsync(
        string symbol, Action<DataEvent<ParibuStreamBookTicker>> onMessage, CancellationToken ct = default);

    /// <summary>Son islem fiyatini dinler.</summary>
    /// <param name="symbol">Native parite adi.</param>
    /// <param name="onMessage">Her islemden sonra cagrilir.</param>
    /// <param name="ct">Abonelik iptal belirteci.</param>
    Task<WebSocketResult<UpdateSubscription>> SubscribeToLastPriceUpdatesAsync(
        string symbol, Action<DataEvent<ParibuStreamLastPrice>> onMessage, CancellationToken ct = default);

    /// <summary>Gerceklesen islemleri dinler.</summary>
    /// <param name="symbol">Native parite adi.</param>
    /// <param name="onMessage">Her islemde cagrilir.</param>
    /// <param name="ct">Abonelik iptal belirteci.</param>
    Task<WebSocketResult<UpdateSubscription>> SubscribeToTradeUpdatesAsync(
        string symbol, Action<DataEvent<ParibuStreamTrade>> onMessage, CancellationToken ct = default);
}
