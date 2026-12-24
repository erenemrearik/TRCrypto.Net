using CryptoExchange.Net.SharedApis;
using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;

namespace TRCrypto.Bitlo.Clients.SpotApi;

/// <summary>
/// Bitlo spot REST API'sinin borsadan bagimsiz yuzeyi.
/// </summary>
/// <remarks>
/// Cagiran taraf <see cref="SharedSymbol"/> kullanir; native sembol bicimi burada uretilir.
/// </remarks>
internal partial class BitloRestClientSpotApi : IBitloRestClientSpotApiShared
{
    private const string _topicId = "BitloSpot";

    /// <inheritdoc />
    public TradingMode[] SupportedTradingModes { get; } = [TradingMode.Spot];

    /// <inheritdoc />
    SharedTransport ISharedApi.Transport => SharedTransport.Rest;

    /// <summary>Bu istemcinin bildirdigi yetenekler.</summary>
    /// <remarks>
    /// Liste, asagida uygulanan her paylasilan arayuzun secenek nesnesini tam olarak icerir.
    /// Eksik bir giris <c>Discover()</c> ciktisindan o yetenegi dusurur; fazla bir giris
    /// dogrulanmamis bir yetenegi ilan eder. Ikisini de <c>SharedApiTests</c> yakalar.
    /// </remarks>
    IReadOnlyCollection<CapabilityOptions> ISharedApi.Capabilities => _capabilities;

    private CapabilityOptions[] _capabilities = [];

    /// <summary>Yetenekleri olusturur ve CryptoExchange.Net'e kaydeder.</summary>
    /// <remarks>
    /// Kurucudan cagrilir. Dogrulama ilk istekten once hazir olmalidir; liste tembel
    /// olusturulsaydi, hic okunmadan yapilan bir cagrida secenekler kaydedilmemis kalirdi.
    /// </remarks>
    private void RegisterCapabilities()
    {
        _capabilities =
        [
            ((ISpotSymbolRestClient)this).GetSpotSymbolsOptions,
            ((ISpotTickerRestClient)this).GetSpotTickerOptions,
            ((ISpotTickerRestClient)this).GetSpotTickersOptions,
            ((IOrderBookRestClient)this).GetOrderBookOptions,
            ((IRecentTradeRestClient)this).GetRecentTradesOptions,
            ((IKlineRestClient)this).GetKlinesOptions,
        ];

        CapabilityRegistration.Register(this, this, _capabilities);
    }

    /// <inheritdoc />
    public void SetDefaultExchangeParameter(string key, object value)
        => ExchangeParameters.SetStaticParameter(Exchange, key, value);

    /// <inheritdoc />
    public void ResetDefaultExchangeParameters() => ExchangeParameters.ResetStaticParameters();

    /// <inheritdoc />
    public SharedClientInfo Discover() => SharedUtils.GetClientInfo(BitloExchange.Metadata, this);

    #region Spot Symbol client

    SharedSymbolCatalog? ISpotSymbolRestClient.SpotSymbolCatalog
        => ExchangeSymbolCache.GetSymbolCatalog(BitloExchange.ExchangeName, _topicId, EnvironmentName, null);

    GetSpotSymbolsOptions ISpotSymbolRestClient.GetSpotSymbolsOptions { get; }
        = new(BitloExchange.ExchangeName, false);

    async Task<HttpResult<SharedSpotSymbol[]>> ISpotSymbolRestClient.GetSpotSymbolsAsync(
        GetSymbolsRequest request,
        CancellationToken ct)
    {
        var validationError = ((ISpotSymbolRestClient)this).GetSpotSymbolsOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedSpotSymbol[]>(Exchange, validationError);

        var result = await ExchangeData.GetExchangeInfoAsync(ct).ConfigureAwait(false);
        if (!result.Success)
            return HttpResult.Fail<SharedSpotSymbol[]>(result);

        // Varlik turu borsanin bildirdigi alandan alinir, tahmin edilmez.
        var assetTypes = result.Data.Assets.ToLookup(x => x.Name, x => x.Type);
        SharedAssetType TypeOf(string asset)
        {
            foreach (var type in assetTypes[asset])
            {
                if (type == Enums.AssetType.Fiat)
                    return SharedAssetType.Fiat;
                if (type == Enums.AssetType.Crypto)
                    return SharedAssetType.Crypto;
            }

            return SharedAssetType.Unspecified;
        }

        // Base ve quote ayri alanlardan okunur; sembol adi ayristirilmaz.
        var symbols = result.Data.Symbols
            .Select(x => new SharedSpotSymbol(x.BaseAsset, x.QuoteAsset, x.Name, x.IsTrading)
            {
                PriceDecimals = x.PriceDecimals,
                QuantityDecimals = x.QuantityDecimals,
                PriceStep = x.PriceStep,
                QuantityStep = x.QuantityStep,
                MinTradeQuantity = x.MinQuantity,
                MaxTradeQuantity = x.MaxQuantity,
                MinNotionalValue = x.MinNotionalValue,
                BaseAssetType = TypeOf(x.BaseAsset),
                QuoteAssetType = TypeOf(x.QuoteAsset)
            })
            .ToArray();

        ExchangeSymbolCache.UpdateSymbolInfo(_topicId, EnvironmentName, null, symbols);

        return HttpResult.Ok(result, SharedUtils.ApplySymbolFilter(symbols, request));
    }

    async Task<ExchangeCallResult<SharedSymbol[]>> ISpotSymbolRestClient.GetSpotSymbolsForBaseAssetAsync(
        string baseAsset)
    {
        var error = await EnsureSymbolsCachedAsync().ConfigureAwait(false);
        if (error != null)
            return ExchangeCallResult<SharedSymbol[]>.Fail(Exchange, error);

        return ExchangeCallResult<SharedSymbol[]>.Ok(
            Exchange,
            ExchangeSymbolCache.GetSymbolsForBaseAsset(
                _topicId, EnvironmentName, null, BitloExchange.NormalizeAsset(baseAsset)));
    }

    async Task<ExchangeCallResult<bool>> ISpotSymbolRestClient.SupportsSpotSymbolAsync(SharedSymbol symbol)
    {
        if (symbol.TradingMode != TradingMode.Spot)
            throw new ArgumentException("Bitlo yalnizca spot islemleri destekler.", nameof(symbol));

        var error = await EnsureSymbolsCachedAsync().ConfigureAwait(false);
        if (error != null)
            return ExchangeCallResult<bool>.Fail(Exchange, error);

        return ExchangeCallResult<bool>.Ok(
            Exchange, ExchangeSymbolCache.SupportsSymbol(
                _topicId,
                EnvironmentName,
                null,
                new SharedSymbol(
                    TradingMode.Spot,
                    BitloExchange.NormalizeAsset(symbol.BaseAsset),
                    BitloExchange.NormalizeAsset(symbol.QuoteAsset))));
    }

    async Task<ExchangeCallResult<bool>> ISpotSymbolRestClient.SupportsSpotSymbolAsync(string symbolName)
    {
        var error = await EnsureSymbolsCachedAsync().ConfigureAwait(false);
        if (error != null)
            return ExchangeCallResult<bool>.Fail(Exchange, error);

        return ExchangeCallResult<bool>.Ok(
            Exchange, ExchangeSymbolCache.SupportsSymbol(_topicId, EnvironmentName, null, symbolName));
    }

    private async Task<Error?> EnsureSymbolsCachedAsync()
    {
        if (ExchangeSymbolCache.HasCached(_topicId, EnvironmentName, null))
            return null;

        var result = await ((ISpotSymbolRestClient)this)
            .GetSpotSymbolsAsync(new GetSymbolsRequest())
            .ConfigureAwait(false);

        return result.Success ? null : result.Error!;
    }

    #endregion

    #region Spot Ticker client

    GetTickerOptions ISpotTickerRestClient.GetSpotTickerOptions { get; }
        = new(BitloExchange.ExchangeName, SharedTickerType.Day24H);

    async Task<HttpResult<SharedSpotTicker>> ISpotTickerRestClient.GetSpotTickerAsync(
        GetTickerRequest request,
        CancellationToken ct)
    {
        var validationError = ((ISpotTickerRestClient)this).GetSpotTickerOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedSpotTicker>(Exchange, validationError);

        var symbol = request.Symbol!.GetSymbol(FormatSymbol);
        var result = await ExchangeData.GetTickerAsync(symbol, ct).ConfigureAwait(false);
        if (!result.Success)
            return HttpResult.Fail<SharedSpotTicker>(result);

        return HttpResult.Ok(result, ToSharedTicker(result.Data, request.Symbol));
    }

    GetAllTickersOptions ISpotTickerRestClient.GetSpotTickersOptions { get; }
        = new(BitloExchange.ExchangeName, SharedTickerType.Day24H);

    async Task<HttpResult<SharedSpotTicker[]>> ISpotTickerRestClient.GetSpotTickersAsync(
        GetTickersRequest request,
        CancellationToken ct)
    {
        var validationError = ((ISpotTickerRestClient)this).GetSpotTickersOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedSpotTicker[]>(Exchange, validationError);

        var result = await ExchangeData.GetTickersAsync(ct).ConfigureAwait(false);
        if (!result.Success)
            return HttpResult.Fail<SharedSpotTicker[]>(result);

        return HttpResult.Ok(result, result.Data.Select(x => ToSharedTicker(x, null)).ToArray());
    }

    /// <summary>Native ticker'i borsadan bagimsiz karsiligina cevirir.</summary>
    /// <remarks>Degisim orani borsada zaten yuzdedir; CoinTR'deki gibi carpilmaz.</remarks>
    private SharedSpotTicker ToSharedTicker(Objects.Models.BitloTicker ticker, SharedSymbol? requested)
    {
        var symbol = requested
            ?? ExchangeSymbolCache.ParseSymbol(_topicId, EnvironmentName, null, ticker.Symbol)
            ?? new SharedSymbol(TradingMode.Spot, ticker.Symbol, string.Empty);

        return new SharedSpotTicker(
            symbol,
            ticker.Symbol,
            ticker.LastPrice,
            ticker.HighPrice,
            ticker.LowPrice,
            new SharedOrderQuantity(ticker.Volume, ticker.QuoteVolume),
            ticker.ChangePercentage);
    }

    #endregion

    #region Order Book client

    GetOrderBookOptions IOrderBookRestClient.GetOrderBookOptions { get; }
        = new(BitloExchange.ExchangeName, 1, BitloRestClientSpotApiExchangeData.MaxOrderBookDepth, false);

    async Task<HttpResult<SharedOrderBook>> IOrderBookRestClient.GetOrderBookAsync(
        GetOrderBookRequest request,
        CancellationToken ct)
    {
        var validationError = ((IOrderBookRestClient)this).GetOrderBookOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedOrderBook>(Exchange, validationError);

        var result = await ExchangeData
            .GetOrderBookAsync(request.Symbol!.GetSymbol(FormatSymbol), ct)
            .ConfigureAwait(false);

        if (!result.Success)
            return HttpResult.Fail<SharedOrderBook>(result);

        // Borsa kademe sayisi secmeye izin vermez; istenen sayi burada uygulanir.
        var depth = request.Limit ?? BitloRestClientSpotApiExchangeData.MaxOrderBookDepth;

        return HttpResult.Ok(result, new SharedOrderBook(
            SharedQuantityType.BaseAsset,
            result.Data.Sequence,
            result.Data.Asks.Take(depth).Cast<ISymbolOrderBookEntry>().ToArray(),
            result.Data.Bids.Take(depth).Cast<ISymbolOrderBookEntry>().ToArray()));
    }

    #endregion

    #region Recent Trade client

    GetRecentTradesOptions IRecentTradeRestClient.GetRecentTradesOptions { get; }
        = new(BitloExchange.ExchangeName, BitloRestClientSpotApiExchangeData.MaxTrades, false);

    async Task<HttpResult<SharedTrade[]>> IRecentTradeRestClient.GetRecentTradesAsync(
        GetRecentTradesRequest request,
        CancellationToken ct)
    {
        var validationError = ((IRecentTradeRestClient)this).GetRecentTradesOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedTrade[]>(Exchange, validationError);

        var symbol = request.Symbol!.GetSymbol(FormatSymbol);
        var result = await ExchangeData
            .GetTradesAsync(symbol, ct)
            .ConfigureAwait(false);
        if (!result.Success)
            return HttpResult.Fail<SharedTrade[]>(result);

        return HttpResult.Ok(result, result.Data
            .Take(request.Limit ?? BitloRestClientSpotApiExchangeData.MaxTrades)
            .Select(x => new SharedTrade(
                request.Symbol,
                symbol,
                new SharedOrderQuantity(x.Quantity, x.QuoteQuantity),
                x.Price,
                x.Timestamp)
            {
                Side = x.Side == Enums.OrderSide.Buy ? SharedOrderSide.Buy : SharedOrderSide.Sell
            })
            .ToArray());
    }

    #endregion

    #region Kline client

    /// <summary>Limit verilmezse ve baslangic belirtilmezse donen mum sayisi.</summary>
    private const int _maxKlines = 1000;

    GetKlinesOptions IKlineRestClient.GetKlinesOptions { get; } = new(
        BitloExchange.ExchangeName,
        supportsAscending: true,
        supportsDescending: false,
        timeFilterSupported: true,
        maxLimit: _maxKlines,
        needsAuthentication: false,
        SharedKlineInterval.FifteenMinutes,
        SharedKlineInterval.OneHour,
        SharedKlineInterval.FourHours,
        SharedKlineInterval.OneDay,
        SharedKlineInterval.OneWeek);

    /// <remarks>
    /// Borsa sayi siniri tanimaz, yalnizca zaman araligi alir. Baslangic verildiginde aralik
    /// eksiksiz doner; limit yalnizca acikca istendiginde uygulanir. Sessizce kesilen bir liste
    /// cagiran tarafta eksik veri demektir.
    /// </remarks>
    async Task<HttpResult<SharedKline[]>> IKlineRestClient.GetKlinesAsync(
        GetKlinesRequest request,
        PageRequest? pageRequest,
        CancellationToken ct)
    {
        var validationError = ((IKlineRestClient)this).GetKlinesOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedKline[]>(Exchange, validationError);

        var symbol = request.Symbol!.GetSymbol(FormatSymbol);
        var end = request.EndTime ?? DateTime.UtcNow;
        var start = request.StartTime ?? end.AddSeconds(-(double)(request.Limit ?? _maxKlines) * (int)request.Interval);

        if (start > end)
            return HttpResult.Fail<SharedKline[]>(Exchange, ArgumentError.Invalid("StartTime", "StartTime, EndTime'dan sonra olamaz"));

        var result = await ExchangeData
            .GetKlinesAsync(symbol, (Enums.KlineInterval)request.Interval, start, end, ct)
            .ConfigureAwait(false);

        if (!result.Success)
            return HttpResult.Fail<SharedKline[]>(result);

        var klines = result.Data;
        if (request.StartTime == null)
            klines = klines.Skip(klines.Length - (request.Limit ?? _maxKlines)).ToArray();
        else if (request.Limit is { } limit)
            klines = klines.Take(limit).ToArray();

        return HttpResult.Ok(result, klines
            .Select(x => new SharedKline(
                request.Symbol,
                symbol,
                x.OpenTime,
                x.ClosePrice,
                x.HighPrice,
                x.LowPrice,
                x.OpenPrice,
                new SharedOrderQuantity(x.Volume)))
            .ToArray());
    }

    #endregion
}
