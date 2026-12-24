using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;
using TRCrypto.Bitlo.Objects.Models;

namespace TRCrypto.Bitlo.Clients.SpotApi;

/// <summary>Bitlo spot WebSocket API'sinin borsadan bagimsiz yuzeyi.</summary>
internal partial class BitloSocketClientSpotApi : IBitloSocketClientSpotApiShared
{
    /// <inheritdoc />
    public TradingMode[] SupportedTradingModes { get; } = [TradingMode.Spot];

    /// <inheritdoc />
    SharedTransport ISharedApi.Transport => SharedTransport.Socket;

    /// <summary>Bu istemcinin bildirdigi yetenekler.</summary>
    /// <remarks>Uygulanan her paylasilan arayuzun secenek nesnesini tam olarak icerir.</remarks>
    IReadOnlyCollection<CapabilityOptions> ISharedApi.Capabilities => _capabilities;

    private CapabilityOptions[] _capabilities = [];

    /// <summary>Yetenekleri olusturur ve CryptoExchange.Net'e kaydeder; kurucudan cagrilir.</summary>
    private void RegisterCapabilities()
    {
        _capabilities =
        [
            ((ITickerSocketClient)this).SubscribeTickerOptions,
            ((ITickersSocketClient)this).SubscribeAllTickersOptions,
            ((IOrderBookSocketClient)this).SubscribeOrderBookOptions,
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

    #region Ticker

    SubscribeTickerOptions ITickerSocketClient.SubscribeTickerOptions { get; }
        = new(BitloExchange.ExchangeName, SharedTickerType.Day24H);

    async Task<WebSocketResult<UpdateSubscription>> ITickerSocketClient.SubscribeToTickerUpdatesAsync(
        SubscribeTickerRequest request,
        Action<DataEvent<SharedSpotTicker>> handler,
        CancellationToken ct)
    {
        var validationError = ((ITickerSocketClient)this).SubscribeTickerOptions.ValidateRequest(request, this);
        if (validationError != null)
            return WebSocketResult.Fail<UpdateSubscription>(Exchange, validationError);

        return await SubscribeToTickerUpdatesAsync(
            request.Symbol!.GetSymbol(FormatSymbol),
            update => handler(update.ToType(ToSharedTicker(update.Data, request.Symbol))),
            ct).ConfigureAwait(false);
    }

    SubscribeTickersOptions ITickersSocketClient.SubscribeAllTickersOptions { get; }
        = new(BitloExchange.ExchangeName, SharedTickerType.Day24H);

    async Task<WebSocketResult<UpdateSubscription>> ITickersSocketClient.SubscribeToAllTickersUpdatesAsync(
        SubscribeAllTickersRequest request,
        Action<DataEvent<SharedSpotTicker[]>> handler,
        CancellationToken ct)
    {
        var validationError = ((ITickersSocketClient)this).SubscribeAllTickersOptions.ValidateRequest(request, this);
        if (validationError != null)
            return WebSocketResult.Fail<UpdateSubscription>(Exchange, validationError);

        return await SubscribeToTickerUpdatesAsync(
            update => handler(update.ToType(update.Data.Select(x => ToSharedTicker(x, null)).ToArray())),
            ct).ConfigureAwait(false);
    }

    private static SharedSpotTicker ToSharedTicker(BitloTicker ticker, SharedSymbol? requested)
        => new(
            requested ?? ParseSymbol(ticker.Symbol),
            ticker.Symbol,
            ticker.LastPrice,
            ticker.HighPrice,
            ticker.LowPrice,
            new SharedOrderQuantity(ticker.Volume, ticker.QuoteVolume),
            ticker.ChangePercentage);

    /// <summary>Native adi varliklarina ayirir; ayrac tek bir tiredir.</summary>
    private static SharedSymbol ParseSymbol(string symbol)
    {
        var separator = symbol.LastIndexOf('-');
        return separator < 0
            ? new SharedSymbol(TradingMode.Spot, symbol, string.Empty)
            : new SharedSymbol(TradingMode.Spot, symbol.Substring(0, separator), symbol.Substring(separator + 1));
    }

    #endregion

    #region Order book

    SubscribeOrderBookOptions IOrderBookSocketClient.SubscribeOrderBookOptions { get; }
        = new(BitloExchange.ExchangeName, false, [5, 10, 20, 50], fullDepthSupported: false);

    async Task<WebSocketResult<UpdateSubscription>> IOrderBookSocketClient.SubscribeToOrderBookUpdatesAsync(
        SubscribeOrderBookRequest request,
        Action<DataEvent<SharedOrderBook>> handler,
        CancellationToken ct)
    {
        var validationError = ((IOrderBookSocketClient)this).SubscribeOrderBookOptions.ValidateRequest(request, this);
        if (validationError != null)
            return WebSocketResult.Fail<UpdateSubscription>(Exchange, validationError);

        // Defter kutuphanede birlestirildigi icin istenen derinlige burada kesilir.
        var levels = request.Limit ?? 50;

        return await SubscribeToOrderBookUpdatesAsync(
            request.Symbol!.GetSymbol(FormatSymbol),
            update => handler(update.ToType(new SharedOrderBook(
                SharedQuantityType.BaseAsset,
                update.Data.Sequence,
                update.Data.Asks.Take(levels).Cast<ISymbolOrderBookEntry>().ToArray(),
                update.Data.Bids.Take(levels).Cast<ISymbolOrderBookEntry>().ToArray()))),
            ct).ConfigureAwait(false);
    }

    #endregion
}
