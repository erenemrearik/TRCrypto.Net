using CryptoExchange.Net.SharedApis;
using TRCrypto.Paribu.Interfaces.Clients.SpotApi;

namespace TRCrypto.Paribu.Clients.SpotApi;

/// <summary>
/// Paribu spot REST API'sinin borsadan bagimsiz yuzeyi.
/// </summary>
/// <remarks>
/// Cagiran taraf <see cref="SharedSymbol"/> kullanir; native sembol bicimi burada uretilir.
/// </remarks>
internal partial class ParibuRestClientSpotApi : IParibuRestClientSpotApiShared
{
    private const string _topicId = "ParibuSpot";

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
        ];

        CapabilityRegistration.Register(this, this, _capabilities);
    }

    /// <inheritdoc />
    public void SetDefaultExchangeParameter(string key, object value)
        => ExchangeParameters.SetStaticParameter(Exchange, key, value);

    /// <inheritdoc />
    public void ResetDefaultExchangeParameters() => ExchangeParameters.ResetStaticParameters();

    /// <inheritdoc />
    public SharedClientInfo Discover() => SharedUtils.GetClientInfo(ParibuExchange.Metadata, this);

    #region Spot Symbol client

    SharedSymbolCatalog? ISpotSymbolRestClient.SpotSymbolCatalog
        => ExchangeSymbolCache.GetSymbolCatalog(ParibuExchange.ExchangeName, _topicId, EnvironmentName, null);

    GetSpotSymbolsOptions ISpotSymbolRestClient.GetSpotSymbolsOptions { get; }
        = new(ParibuExchange.ExchangeName, false);

    async Task<HttpResult<SharedSpotSymbol[]>> ISpotSymbolRestClient.GetSpotSymbolsAsync(
        GetSymbolsRequest request,
        CancellationToken ct)
    {
        var validationError = ((ISpotSymbolRestClient)this).GetSpotSymbolsOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedSpotSymbol[]>(Exchange, validationError);

        var result = await ExchangeData.GetSymbolsAsync(ct).ConfigureAwait(false);
        if (!result.Success)
            return HttpResult.Fail<SharedSpotSymbol[]>(result);

        // Base ve quote ayri alanlardan okunur; sembol adi ayristirilmaz. Varlik adlari
        // kanonik bicime cevrilir (tl -> TRY); native ad ayrica tasinir.
        var symbols = result.Data
            .Select(x => new SharedSpotSymbol(
                ParibuExchange.NormalizeAsset(x.BaseAsset),
                ParibuExchange.NormalizeAsset(x.QuoteAsset),
                x.Name,
                x.IsTrading)
            {
                PriceDecimals = x.PriceDecimals,
                QuantityDecimals = x.QuantityDecimals,
                PriceStep = x.PriceStep,
                QuantityStep = x.QuantityStep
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
                _topicId, EnvironmentName, null, ParibuExchange.NormalizeAsset(baseAsset)));
    }

    async Task<ExchangeCallResult<bool>> ISpotSymbolRestClient.SupportsSpotSymbolAsync(SharedSymbol symbol)
    {
        if (symbol.TradingMode != TradingMode.Spot)
            throw new ArgumentException("Paribu yalnizca spot islemleri destekler.", nameof(symbol));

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
                    ParibuExchange.NormalizeAsset(symbol.BaseAsset),
                    ParibuExchange.NormalizeAsset(symbol.QuoteAsset))));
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
        = new(ParibuExchange.ExchangeName, SharedTickerType.Day24H);

    async Task<HttpResult<SharedSpotTicker>> ISpotTickerRestClient.GetSpotTickerAsync(
        GetTickerRequest request,
        CancellationToken ct)
    {
        var validationError = ((ISpotTickerRestClient)this).GetSpotTickerOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedSpotTicker>(Exchange, validationError);

        var symbol = request.Symbol!.GetSymbol(FormatSymbol);
        var result = await ExchangeData.GetTickersAsync(symbol, ct).ConfigureAwait(false);
        if (!result.Success)
            return HttpResult.Fail<SharedSpotTicker>(result);

        // Uc, tek parite istendiginde bile dizi dondurur.
        var ticker = result.Data.FirstOrDefault();
        if (ticker == null)
        {
            return HttpResult.Fail<SharedSpotTicker>(
                Exchange, new ServerError(new ErrorInfo(ErrorType.UnknownSymbol, false, "Parite bulunamadi")));
        }

        return HttpResult.Ok(result, ToSharedTicker(ticker, request.Symbol));
    }

    GetAllTickersOptions ISpotTickerRestClient.GetSpotTickersOptions { get; }
        = new(ParibuExchange.ExchangeName, SharedTickerType.Day24H);

    async Task<HttpResult<SharedSpotTicker[]>> ISpotTickerRestClient.GetSpotTickersAsync(
        GetTickersRequest request,
        CancellationToken ct)
    {
        var validationError = ((ISpotTickerRestClient)this).GetSpotTickersOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedSpotTicker[]>(Exchange, validationError);

        var result = await ExchangeData.GetTickersAsync(ct: ct).ConfigureAwait(false);
        if (!result.Success)
            return HttpResult.Fail<SharedSpotTicker[]>(result);

        return HttpResult.Ok(result, result.Data.Select(x => ToSharedTicker(x, null)).ToArray());
    }

    /// <summary>Native ticker'i borsadan bagimsiz karsiligina cevirir.</summary>
    /// <remarks>Degisim orani borsada zaten yuzdedir; CoinTR'deki gibi carpilmaz.</remarks>
    private SharedSpotTicker ToSharedTicker(Objects.Models.ParibuTicker ticker, SharedSymbol? requested)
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
        = new(ParibuExchange.ExchangeName, 1, ParibuRestClientSpotApiExchangeData.MaxOrderBookLimit, false);

    async Task<HttpResult<SharedOrderBook>> IOrderBookRestClient.GetOrderBookAsync(
        GetOrderBookRequest request,
        CancellationToken ct)
    {
        var validationError = ((IOrderBookRestClient)this).GetOrderBookOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedOrderBook>(Exchange, validationError);

        var result = await ExchangeData
            .GetOrderBookAsync(request.Symbol!.GetSymbol(FormatSymbol), request.Limit, ct)
            .ConfigureAwait(false);

        if (!result.Success)
            return HttpResult.Fail<SharedOrderBook>(result);

        return HttpResult.Ok(result, new SharedOrderBook(
            SharedQuantityType.BaseAsset,
            result.Data.Sequence,
            result.Data.Asks.Cast<ISymbolOrderBookEntry>().ToArray(),
            result.Data.Bids.Cast<ISymbolOrderBookEntry>().ToArray()));
    }

    #endregion

    #region Recent Trade client

    GetRecentTradesOptions IRecentTradeRestClient.GetRecentTradesOptions { get; }
        = new(ParibuExchange.ExchangeName, ParibuRestClientSpotApiExchangeData.MaxTradeLimit, false);

    async Task<HttpResult<SharedTrade[]>> IRecentTradeRestClient.GetRecentTradesAsync(
        GetRecentTradesRequest request,
        CancellationToken ct)
    {
        var validationError = ((IRecentTradeRestClient)this).GetRecentTradesOptions.ValidateRequest(request, this);
        if (validationError != null)
            return HttpResult.Fail<SharedTrade[]>(Exchange, validationError);

        var symbol = request.Symbol!.GetSymbol(FormatSymbol);
        var result = await ExchangeData
            .GetTradesAsync(symbol, request.Limit ?? ParibuRestClientSpotApiExchangeData.MaxTradeLimit, ct)
            .ConfigureAwait(false);
        if (!result.Success)
            return HttpResult.Fail<SharedTrade[]>(result);

        return HttpResult.Ok(result, result.Data
            .Select(x => new SharedTrade(
                request.Symbol,
                symbol,
                new SharedOrderQuantity(x.Quantity),
                x.Price,
                x.Timestamp)
            {
                Side = x.Side == Enums.OrderSide.Buy ? SharedOrderSide.Buy : SharedOrderSide.Sell
            })
            .ToArray());
    }

    #endregion
}
