using CryptoExchange.Net.Objects.Sockets;
using TRCrypto.Bitlo.Objects.Models;
using TRCrypto.Bitlo.Objects.Models.Socket;

namespace TRCrypto.Bitlo.Interfaces.Clients.SpotApi;

/// <summary>Bitlo spot WebSocket API'si.</summary>
/// <remarks>
/// Akislar anahtarsizdir. Borsa islem ve mum akisi sunmaz. Abonelikler onaylanmadigi icin
/// buradaki metotlar, calistigini gosteren ilk veri gelince tamamlanir.
/// </remarks>
public interface IBitloSocketClientSpotApi : ISocketApiClient<BitloCredentials>, IDisposable
{
    /// <summary>Borsadan bagimsiz (shared) yuzey.</summary>
    IBitloSocketClientSpotApiShared SharedClient { get; }

    /// <summary>Borsadan bagimsiz yuzeyin ince taneli (V2) gorunumu.</summary>
    /// <remarks><see cref="SharedClient"/> ile ayni nesnedir; yeni kod icin tercih edilir.</remarks>
    IBitloSocketClientSpotSharedApi SharedApi { get; }

    /// <summary>Tum paritelerin 24 saatlik ozetini dinler; borsa saniyede bir gonderir.</summary>
    /// <remarks>Her mesaj butun pariteleri tasir ve yaklasik 100 KB'tir.</remarks>
    /// <param name="onMessage">Her guncellemede cagrilir.</param>
    /// <param name="ct">Abonelik iptal belirteci.</param>
    Task<WebSocketResult<UpdateSubscription>> SubscribeToTickerUpdatesAsync(
        Action<DataEvent<BitloTicker[]>> onMessage, CancellationToken ct = default);

    /// <summary>Tek paritenin 24 saatlik ozetini dinler.</summary>
    /// <remarks>
    /// Butun pariteleri tasiyan kanaldan suzulur, bant genisligi azalmaz. Borsanin parite bazli
    /// kanali belgelenmemistir ve REST'ten farkli bir hacim bildirir.
    /// </remarks>
    /// <param name="symbol">Native parite adi, ornegin <c>BTC-TRY</c>.</param>
    /// <param name="onMessage">Her guncellemede cagrilir; degerler degismemis olabilir.</param>
    /// <param name="ct">Abonelik iptal belirteci.</param>
    Task<WebSocketResult<UpdateSubscription>> SubscribeToTickerUpdatesAsync(
        string symbol, Action<DataEvent<BitloTicker>> onMessage, CancellationToken ct = default);

    /// <summary>Emir defterini dinler.</summary>
    /// <remarks>
    /// Her guncelleme defterin tamamini tasir, her yonde en fazla 50 kademe. Akis yalnizca
    /// farklari gonderdigi icin ilk goruntu REST'ten alinir ve farklar kutuphanede siralanip
    /// birlestirilir. Fiyat hizla ilerlerse yeni goruntu gelene kadar kademe sayisi 25'in altina
    /// inebilir.
    /// </remarks>
    /// <param name="symbol">Native parite adi, ornegin <c>BTC-TRY</c>.</param>
    /// <param name="onMessage">Her guncellemede cagrilir.</param>
    /// <param name="ct">Abonelik iptal belirteci.</param>
    Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookUpdatesAsync(
        string symbol, Action<DataEvent<BitloStreamOrderBook>> onMessage, CancellationToken ct = default);
}
