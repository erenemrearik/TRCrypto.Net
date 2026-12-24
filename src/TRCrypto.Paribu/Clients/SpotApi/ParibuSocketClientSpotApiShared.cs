using CryptoExchange.Net.Interfaces;
using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Paribu.Interfaces.Clients.SpotApi;

namespace TRCrypto.Paribu.Clients.SpotApi;

/// <summary>
/// Paribu spot WebSocket API'sinin borsadan bagimsiz yuzeyi.
/// </summary>
/// <remarks>
/// En iyi fiyat, islem ve emir defteri akislari anahtarsiz calisir. Ticker arayuzu yoktur;
/// borsa 24 saatlik ozeti akis olarak vermez.
/// </remarks>
internal partial class ParibuSocketClientSpotApi : IParibuSocketClientSpotApiShared
{
    /// <inheritdoc />
    public TradingMode[] SupportedTradingModes { get; } = [TradingMode.Spot];

    /// <inheritdoc />
    SharedTransport ISharedApi.Transport => SharedTransport.Socket;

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
            ((IBookTickerSocketClient)this).SubscribeBookTickerOptions,
            ((ITradeSocketClient)this).SubscribeTradeOptions,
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
    public SharedClientInfo Discover() => SharedUtils.GetClientInfo(ParibuExchange.Metadata, this);

    #region Book ticker

    SubscribeBookTickerOptions IBookTickerSocketClient.SubscribeBookTickerOptions { get; }
        = new(ParibuExchange.ExchangeName, false);

    async Task<WebSocketResult<UpdateSubscription>> IBookTickerSocketClient.SubscribeToBookTickerUpdatesAsync(
        SubscribeBookTickerRequest request,
        Action<DataEvent<SharedBookTicker>> handler,
        CancellationToken ct)
    {
        var validationError = ((IBookTickerSocketClient)this).SubscribeBookTickerOptions.ValidateRequest(request, this);
        if (validationError != null)
            return WebSocketResult.Fail<UpdateSubscription>(Exchange, validationError);

        var symbol = request.Symbol!.GetSymbol(FormatSymbol);

        return await SubscribeToBookTickerUpdatesAsync(symbol, update =>
        {
            // Ortak model iki tarafi da zorunlu tutar. Bos tarafi sifir fiyatla bildirmek
            // gercek bir teklif gibi okunurdu; boyle bir mesaj iletilmez.
            if (update.Data is not
                {
                    BestAskPrice: { } askPrice, BestAskQuantity: { } askQuantity,
                    BestBidPrice: { } bidPrice, BestBidQuantity: { } bidQuantity
                })
            {
                return;
            }

            handler(Convert(update, new SharedBookTicker(
                request.Symbol,
                symbol,
                askPrice,
                new SharedOrderQuantity(askQuantity),
                bidPrice,
                new SharedOrderQuantity(bidQuantity))));
        }, ct).ConfigureAwait(false);
    }

    #endregion

    #region Trade

    SubscribeTradeOptions ITradeSocketClient.SubscribeTradeOptions { get; }
        = new(ParibuExchange.ExchangeName, false);

    async Task<WebSocketResult<UpdateSubscription>> ITradeSocketClient.SubscribeToTradeUpdatesAsync(
        SubscribeTradeRequest request,
        Action<DataEvent<SharedTrade[]>> handler,
        CancellationToken ct)
    {
        var validationError = ((ITradeSocketClient)this).SubscribeTradeOptions.ValidateRequest(request, this);
        if (validationError != null)
            return WebSocketResult.Fail<UpdateSubscription>(Exchange, validationError);

        var symbol = request.Symbol!.GetSymbol(FormatSymbol);

        // Akis islemleri tek tek gonderir; shared sozlesmesi dizi bekledigi icin her
        // guncelleme tek ogeli bir dizi olarak aktarilir.
        return await SubscribeToTradeUpdatesAsync(symbol, update => handler(Convert(update,
            new[]
            {
                new SharedTrade(
                    request.Symbol,
                    symbol,
                    new SharedOrderQuantity(update.Data.Quantity),
                    update.Data.Price,
                    update.Data.Timestamp)
                {
                    Side = update.Data.Side == Enums.OrderSide.Buy
                        ? SharedOrderSide.Buy
                        : SharedOrderSide.Sell
                }
            })), ct).ConfigureAwait(false);
    }

    #endregion

    #region Order book

    // Defter kutuphanede birlestirildigi icin istenen derinlige burada kesilir.
    SubscribeOrderBookOptions IOrderBookSocketClient.SubscribeOrderBookOptions { get; }
        = new(ParibuExchange.ExchangeName, false, [5, 10, 20, 50, 100], fullDepthSupported: false);

    async Task<WebSocketResult<UpdateSubscription>> IOrderBookSocketClient.SubscribeToOrderBookUpdatesAsync(
        SubscribeOrderBookRequest request,
        Action<DataEvent<SharedOrderBook>> handler,
        CancellationToken ct)
    {
        var validationError = ((IOrderBookSocketClient)this).SubscribeOrderBookOptions.ValidateRequest(request, this);
        if (validationError != null)
            return WebSocketResult.Fail<UpdateSubscription>(Exchange, validationError);

        var symbol = request.Symbol!.GetSymbol(FormatSymbol);
        var levels = request.Limit ?? 100;

        return await SubscribeToOrderBookUpdatesAsync(symbol, update => handler(Convert(update,
            new SharedOrderBook(
                SharedQuantityType.BaseAsset,
                update.Data.Sequence,
                update.Data.Asks.Take(levels).Cast<ISymbolOrderBookEntry>().ToArray(),
                update.Data.Bids.Take(levels).Cast<ISymbolOrderBookEntry>().ToArray()))), ct).ConfigureAwait(false);
    }

    #endregion

    /// <summary>
    /// Native bir guncellemeyi, zaman ve kaynak bilgisini koruyarak borsadan bagimsiz
    /// karsiligina cevirir.
    /// </summary>
    private static DataEvent<TShared> Convert<TNative, TShared>(
        DataEvent<TNative> update,
        TShared data)
        => new DataEvent<TShared>(
            update.Exchange,
            data,
            update.ReceiveTime,
            update.OriginalData)
        {
            Symbol = update.Symbol,
            StreamId = update.StreamId,
            UpdateType = update.UpdateType,
            DataTime = update.DataTime,
            SequenceNumber = update.SequenceNumber
        };
}
