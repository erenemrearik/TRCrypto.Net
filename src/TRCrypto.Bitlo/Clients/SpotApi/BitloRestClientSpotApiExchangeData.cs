using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;
using TRCrypto.Bitlo.Objects.Internal;
using TRCrypto.Bitlo.Objects.Models;

namespace TRCrypto.Bitlo.Clients.SpotApi;

/// <inheritdoc />
internal class BitloRestClientSpotApiExchangeData : IBitloRestClientSpotApiExchangeData
{
    /// <summary>Borsanin her yonde dondurdugu en fazla kademe. Belge 20 der, canli yanit 50 tasir.</summary>
    internal const int MaxOrderBookDepth = 50;

    /// <summary>Borsanin dondurdugu islem sayisi.</summary>
    internal const int MaxTrades = 12;

    private static readonly RequestDefinitionCache _definitions = new();
    private readonly BitloRestClientSpotApi _baseClient;

    internal BitloRestClientSpotApiExchangeData(BitloRestClientSpotApi baseClient)
    {
        _baseClient = baseClient;
    }

    /// <inheritdoc />
    public Task<HttpResult<BitloExchangeInfo>> GetExchangeInfoAsync(CancellationToken ct = default)
    {
        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.BaseAddress, "/config", BitloExchange.RateLimiter.Rest, 1, false);

        return _baseClient.SendAsync<BitloExchangeInfo>(request, null, ct);
    }

    /// <inheritdoc />
    public Task<HttpResult<BitloTicker[]>> GetTickersAsync(CancellationToken ct = default)
    {
        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.BaseAddress, "/market/ticker/all", BitloExchange.RateLimiter.Rest, 1, false);

        return _baseClient.SendAsync<BitloTicker[]>(request, null, ct);
    }

    /// <inheritdoc />
    public async Task<HttpResult<BitloTicker>> GetTickerAsync(string symbol, CancellationToken ct = default)
    {
        var parameters = MarketParameter(symbol);
        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.BaseAddress, "/market/market-ticker", BitloExchange.RateLimiter.Rest, 1, false);

        return await _baseClient.SendAsync<BitloTicker>(request, parameters, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<HttpResult<BitloOrderBook>> GetOrderBookAsync(string symbol, CancellationToken ct = default)
    {
        var parameters = MarketParameter(symbol);
        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.BaseAddress, "/market/orderbook", BitloExchange.RateLimiter.Rest, 1, false);

        return await _baseClient.SendAsync<BitloOrderBook>(request, parameters, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<HttpResult<BitloTrade[]>> GetTradesAsync(string symbol, CancellationToken ct = default)
    {
        var parameters = MarketParameter(symbol);
        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.BaseAddress, "/market/orderbook/fills", BitloExchange.RateLimiter.Rest, 1, false);

        var result = await _baseClient
            .SendAsync<BitloTradesResponse>(request, parameters, ct)
            .ConfigureAwait(false);

        return result.Success
            ? HttpResult.Ok(result, result.Data.Trades)
            : HttpResult.Fail<BitloTrade[]>(result);
    }

    /// <inheritdoc />
    public async Task<HttpResult<BitloKline[]>> GetKlinesAsync(
        string symbol,
        KlineInterval interval,
        DateTime startTime,
        DateTime? endTime = null,
        CancellationToken ct = default)
    {
        var market = BitloExchange.NormalizeSymbol(symbol);
        var resolution = ToResolution(interval);
        var start = ToUtc(startTime);
        var end = ToUtc(endTime ?? DateTime.UtcNow);

        // Borsa ters araliga hata vermez, veri yokmus gibi yanitlar.
        if (start > end)
            throw new ArgumentException("Baslangic zamani bitis zamanindan sonra olamaz.", nameof(startTime));

        var parameters = new Parameters(BitloExchange.ParameterSettings)
        {
            { "symbol", market },
            { "resolution", resolution }
        };
        parameters.Add("from", start, DateTimeSerialization.SecondsNumber);

        // Borsa iki siniri da saat basina ceker. Bitis oldugu gibi gonderilirse saatin icindeki en
        // yeni 15 dakikalik mumlar hata olmadan eksik kalir; fazlasi asagida ayiklanir.
        parameters.Add("to", CeilingToHour(end), DateTimeSerialization.SecondsNumber);

        var request = _definitions.GetOrCreate(
            HttpMethod.Get, _baseClient.KlineBaseAddress, "/api/v3/klines/history",
            BitloExchange.RateLimiter.Rest, 1, false);

        var result = await _baseClient
            .SendAsync<BitloKlineResponse>(request, parameters, ct)
            .ConfigureAwait(false);

        if (!result.Success)
            return HttpResult.Fail<BitloKline[]>(result);

        // Durum alani bos ise parite taninmiyordur. "no_data" ise gecerli bir paritede o aralikta
        // mum olmadigini soyler; ikisi karistirilirsa yanlis yazilmis bir parite bos veri gorunur.
        if (result.Data.Status == null)
        {
            return HttpResult.Fail<BitloKline[]>(result, new ServerError(
                new ErrorInfo(ErrorType.UnknownSymbol, false, "Parite taninmiyor")));
        }

        var klines = result.Data.Status switch
        {
            "ok" => result.Data.ToKlines(),
            "no_data" => [],
            _ => null
        };

        return klines == null
            ? HttpResult.Fail<BitloKline[]>(result, new ServerError(
                new ErrorInfo(ErrorType.SystemError, false, $"Beklenmeyen mum yaniti: {result.Data.Status}")))
            : HttpResult.Ok(result, klines.Where(x => x.OpenTime >= start && x.OpenTime <= end).ToArray());
    }

    /// <summary>Yerel zamani UTC'ye cevirir; turu belirtilmemis deger UTC sayilir.</summary>
    private static DateTime ToUtc(DateTime time)
        => time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : DateTime.SpecifyKind(time, DateTimeKind.Utc);

    private static DateTime CeilingToHour(DateTime time)
    {
        var excess = time.Ticks % TimeSpan.TicksPerHour;
        return excess == 0 ? time : time.AddTicks(TimeSpan.TicksPerHour - excess);
    }

    private static Parameters MarketParameter(string symbol)
        => new(BitloExchange.ParameterSettings) { { "market", BitloExchange.NormalizeSymbol(symbol) } };

    /// <summary>Araligi borsanin bekledigi degere cevirir; desteklenmeyeni reddeder.</summary>
    private static string ToResolution(KlineInterval interval)
        => interval switch
        {
            KlineInterval.FifteenMinutes => "15",
            KlineInterval.OneHour => "60",
            KlineInterval.FourHours => "240",
            KlineInterval.OneDay => "1D",
            KlineInterval.OneWeek => "1W",
            _ => throw new ArgumentOutOfRangeException(nameof(interval), interval, "Borsa bu araligi sunmaz.")
        };
}
