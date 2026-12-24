using TRCrypto.Paribu.Interfaces.Clients.SpotApi;
using TRCrypto.Paribu.Objects.Internal;
using TRCrypto.Paribu.Objects.Models;

namespace TRCrypto.Paribu.Clients.SpotApi;

/// <inheritdoc />
internal class ParibuRestClientSpotApiExchangeData : IParibuRestClientSpotApiExchangeData
{
    /// <summary>Emir defterinde bir istekte alinabilecek en fazla kademe.</summary>
    internal const int MaxOrderBookLimit = 100;

    /// <summary>Bir istekte alinabilecek en fazla islem.</summary>
    internal const int MaxTradeLimit = 20;

    private static readonly RequestDefinitionCache _definitions = new();
    private readonly ParibuRestClientSpotApi _baseClient;

    internal ParibuRestClientSpotApiExchangeData(ParibuRestClientSpotApi baseClient)
    {
        _baseClient = baseClient;
    }

    /// <inheritdoc />
    public async Task<HttpResult<ParibuSymbol[]>> GetSymbolsAsync(CancellationToken ct = default)
    {
        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.BaseAddress, "/initials/config",
            ParibuExchange.RateLimiter.Rest, 1, false);

        // Kapsam verilmezse para birimleri, aglar ve komisyonlar da gelir.
        var parameters = new Parameters(ParibuExchange.ParameterSettings);
        parameters.Add("scope", "markets");

        var result = await _baseClient
            .SendAsync<ParibuConfigResponse>(request, parameters, ct)
            .ConfigureAwait(false);

        if (!result.Success)
            return HttpResult.Fail<ParibuSymbol[]>(result);

        if (result.Data.Payload?.Markets is not { } markets)
        {
            return HttpResult.Fail<ParibuSymbol[]>(result, new ServerError(
                new ErrorInfo(ErrorType.SystemError, false, "Yapilandirma yanitinda parite listesi yok")));
        }

        return HttpResult.Ok(result, markets.Select(x => x.Value.ToSymbol(x.Key)).ToArray());
    }

    /// <inheritdoc />
    public async Task<HttpResult<ParibuTicker[]>> GetTickersAsync(
        string? symbol = null,
        CancellationToken ct = default)
    {
        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.BaseAddress, "/market/ticker",
            ParibuExchange.RateLimiter.Rest, 1, false);

        var parameters = new Parameters(ParibuExchange.ParameterSettings);
        parameters.Add("market", symbol == null ? null : NormalizeSymbol(symbol));

        return await _baseClient.SendAsync<ParibuTicker[]>(request, parameters, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<HttpResult<ParibuOrderBook>> GetOrderBookAsync(
        string symbol,
        int? limit = null,
        CancellationToken ct = default)
    {
        var market = NormalizeSymbol(symbol);
        ValidateLimit(limit, MaxOrderBookLimit);

        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.BaseAddress, "/orderbook",
            ParibuExchange.RateLimiter.Rest, 2, false);

        var parameters = new Parameters(ParibuExchange.ParameterSettings);
        parameters.Add("market", market);
        parameters.Add("limit", limit);

        return await _baseClient.SendAsync<ParibuOrderBook>(request, parameters, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<HttpResult<ParibuTrade[]>> GetTradesAsync(
        string symbol,
        int limit = MaxTradeLimit,
        CancellationToken ct = default)
    {
        var market = NormalizeSymbol(symbol);
        ValidateLimit(limit, MaxTradeLimit);

        // Bu ucun agirligi belgede yok; emir defteriyle ayni sayilir.
        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.BaseAddress, "/trades",
            ParibuExchange.RateLimiter.Rest, 2, false);

        // limit bu ucta zorunludur; gonderilmezse borsa 4001 dondurur.
        var parameters = new Parameters(ParibuExchange.ParameterSettings);
        parameters.Add("market", market);
        parameters.Add("limit", limit);

        return await _baseClient.SendAsync<ParibuTrade[]>(request, parameters, ct).ConfigureAwait(false);
    }

    /// <summary>Sembolu denetler ve kucuk harfe cevirir.</summary>
    /// <remarks>
    /// Emir defteri ve islemler buyuk harfi kabul eder, ticker ayni sembol icin 500
    /// dondurur. Tutarsizlik cagirana birakilmaz.
    /// </remarks>
    private static string NormalizeSymbol(string symbol)
        => string.IsNullOrWhiteSpace(symbol)
            ? throw new ArgumentException("Sembol bos olamaz.", nameof(symbol))
            : symbol.ToLowerInvariant();

    /// <summary>
    /// Sinir disindaki degeri reddeder. Emir defteri ucu boyle bir degerde hata vermez:
    /// 100'un ustunu keser, sifiri 20 sayar.
    /// </summary>
    private static void ValidateLimit(int? limit, int max)
    {
        if (limit < 1 || limit > max)
            throw new ArgumentOutOfRangeException(nameof(limit), limit, $"Deger 1 ile {max} arasinda olmalidir.");
    }
}
