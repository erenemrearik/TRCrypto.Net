using TRCrypto.Bitlo.Objects.Models;

namespace TRCrypto.Bitlo.Interfaces.Clients.SpotApi;

/// <summary>Bitlo piyasa verisi uclari. Hicbiri API anahtari istemez.</summary>
/// <remarks>
/// Semboller buyuk harf ve tirelidir: <c>BTC-TRY</c>. Kucuk harfli bir sembol gonderilmeden once
/// buyuk harfe cevrilir.
/// </remarks>
public interface IBitloRestClientSpotApiExchangeData
{
    /// <summary>Pariteleri, islem kurallarini ve varliklari getirir.</summary>
    /// <remarks>
    /// <c>GET /config</c>. Liste isleme kapali pariteleri de icerir;
    /// <see cref="BitloSymbol.IsTrading"/> ile ayirin.
    /// </remarks>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<BitloExchangeInfo>> GetExchangeInfoAsync(CancellationToken ct = default);

    /// <summary>Butun paritelerin 24 saatlik ozetini getirir.</summary>
    /// <remarks>
    /// <c>GET /market/ticker/all</c>. Parite listesinde bulunmayan ve isleme kapali pariteler de
    /// gelebilir; bunlarin son fiyati eskidir.
    /// </remarks>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<BitloTicker[]>> GetTickersAsync(CancellationToken ct = default);

    /// <summary>Tek bir paritenin 24 saatlik ozetini getirir.</summary>
    /// <remarks><c>GET /market/market-ticker</c>.</remarks>
    /// <param name="symbol">Native parite adi, ornegin <c>BTC-TRY</c>.</param>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<BitloTicker>> GetTickerAsync(string symbol, CancellationToken ct = default);

    /// <summary>Emir defterini getirir.</summary>
    /// <remarks>
    /// <c>GET /market/orderbook</c>. Kademe sayisi secilemez: borsa her yonde en fazla 50 kademe
    /// dondurur. Isleme kapali paritede defter bostur.
    /// </remarks>
    /// <param name="symbol">Native parite adi, ornegin <c>BTC-TRY</c>.</param>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<BitloOrderBook>> GetOrderBookAsync(string symbol, CancellationToken ct = default);

    /// <summary>Son 12 islemi getirir, en yenisi basta.</summary>
    /// <remarks>
    /// <c>GET /market/orderbook/fills</c>. Sayi secilemez. Taninmayan parite "bilinmeyen parite"
    /// degil, genel sunucu hatasi (HTTP 500) dondurur.
    /// </remarks>
    /// <param name="symbol">Native parite adi, ornegin <c>BTC-TRY</c>.</param>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<BitloTrade[]>> GetTradesAsync(string symbol, CancellationToken ct = default);

    /// <summary>Mumlari getirir, en eskisi basta.</summary>
    /// <remarks>
    /// <c>GET /api/v3/klines/history</c>. Acilis zamani verilen araliga dusen mumlar doner.
    /// Borsa iki siniri da saat basina yuvarlar; kutuphane bunu telafi eder. Borsa bir ust sinir bildirmez; genis aralik buyuk yanit demektir.
    /// </remarks>
    /// <param name="symbol">Native parite adi, ornegin <c>BTC-TRY</c>.</param>
    /// <param name="interval">Mum araligi.</param>
    /// <param name="startTime">Baslangic zamani (UTC).</param>
    /// <param name="endTime">Bitis zamani (UTC), dahil. Verilmezse su an.</param>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<BitloKline[]>> GetKlinesAsync(
        string symbol,
        KlineInterval interval,
        DateTime startTime,
        DateTime? endTime = null,
        CancellationToken ct = default);
}
