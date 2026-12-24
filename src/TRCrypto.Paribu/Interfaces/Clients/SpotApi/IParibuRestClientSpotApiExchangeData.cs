using TRCrypto.Paribu.Objects.Models;

namespace TRCrypto.Paribu.Interfaces.Clients.SpotApi;

/// <summary>
/// Paribu piyasa verisi uclari. Hicbiri API anahtari istemez.
/// </summary>
/// <remarks>
/// Semboller kucuk harf ve alt cizgilidir, lira <c>tl</c> yazilir: <c>btc_tl</c>. Buyuk
/// harfli bir sembol gonderilmeden once kucuk harfe cevrilir.
/// </remarks>
public interface IParibuRestClientSpotApiExchangeData
{
    /// <summary>Pariteleri ve islem kurallarini getirir.</summary>
    /// <remarks>
    /// <para>
    /// <c>GET /initials/config?scope=markets</c>. Liste, islemi durdurulmus ve kaldirilmis
    /// pariteleri de icerir; <see cref="ParibuSymbol.IsTrading"/> ile ayirin.
    /// </para>
    /// <para>Borsa bu ucun dakikada birden sik sorgulanmamasini onerir.</para>
    /// </remarks>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<ParibuSymbol[]>> GetSymbolsAsync(CancellationToken ct = default);

    /// <summary>24 saatlik ozetleri getirir.</summary>
    /// <remarks>
    /// <c>GET /market/ticker</c>. Taninmayan parite "bilinmeyen parite" degil, genel sunucu
    /// hatasi (<c>5001</c>) dondurur.
    /// </remarks>
    /// <param name="symbol">Native parite adi; verilmezse tum pariteler doner.</param>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<ParibuTicker[]>> GetTickersAsync(string? symbol = null, CancellationToken ct = default);

    /// <summary>Emir defterini getirir.</summary>
    /// <remarks>
    /// <c>GET /orderbook</c>. Borsa taninmayan parite icin HTTP 200 ile <c>null</c>
    /// dondurur; bu metot onu hataya cevirir.
    /// </remarks>
    /// <param name="symbol">Native parite adi, ornegin <c>btc_tl</c>.</param>
    /// <param name="limit">Her yondeki kademe sayisi, 1-100. Verilmezse borsa 20 dondurur.</param>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<ParibuOrderBook>> GetOrderBookAsync(
        string symbol, int? limit = null, CancellationToken ct = default);

    /// <summary>Son islemleri getirir, en yenisi basta.</summary>
    /// <remarks>
    /// <c>GET /trades</c>. Taninmayan parite icin borsa <b>bos liste</b> dondurur; bu,
    /// islem gormemis bir pariteden ayirt edilemez.
    /// </remarks>
    /// <param name="symbol">Native parite adi, ornegin <c>btc_tl</c>.</param>
    /// <param name="limit">Islem sayisi, 1-20.</param>
    /// <param name="ct">Iptal belirteci.</param>
    Task<HttpResult<ParibuTrade[]>> GetTradesAsync(
        string symbol, int limit = 20, CancellationToken ct = default);
}
