using System.Net.WebSockets;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Converters.MessageParsing;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Paribu.Clients.MessageHandlers;
using TRCrypto.Paribu.Interfaces.Clients.SpotApi;
using TRCrypto.Paribu.Objects.Internal;
using TRCrypto.Paribu.Objects.Models.Socket;
using TRCrypto.Paribu.Objects.Options;
using TRCrypto.Paribu.Objects.Sockets;

namespace TRCrypto.Paribu.Clients.SpotApi;

/// <inheritdoc cref="IParibuSocketClientSpotApi" />
internal partial class ParibuSocketClientSpotApi
    : SocketApiClient<ParibuEnvironment, ParibuAuthenticationProvider, ParibuCredentials>,
      IParibuSocketClientSpotApi
{
    /// <inheritdoc />
    public new ParibuSocketOptions ClientOptions => (ParibuSocketOptions)base.ClientOptions;

    protected override ErrorMapping ErrorMapping => ParibuErrors.Mapping;

    internal ParibuSocketClientSpotApi(ILoggerFactory? loggerFactory, ParibuSocketOptions options)
        : base(
            loggerFactory,
            ParibuExchange.ExchangeName,
            options.Environment.SocketBaseAddress,
            options,
            options.SpotOptions)
    {
        RateLimiter = ParibuExchange.RateLimiter.Socket;

        RegisterCapabilities();
    }

    /// <inheritdoc />
    public IParibuSocketClientSpotApiShared SharedClient => this;

    /// <inheritdoc />
    public IParibuSocketClientSpotSharedApi SharedApi => this;

    /// <inheritdoc />
    protected override IMessageSerializer CreateSerializer()
        => new SystemTextJsonMessageSerializer(ParibuJsonOptions.Default);

    /// <inheritdoc />
    public override ISocketMessageHandler CreateMessageConverter(WebSocketMessageType messageType)
        => new ParibuSocketMessageHandler();

    /// <inheritdoc />
    public override string FormatSymbol(
        string baseAsset, string quoteAsset, TradingMode tradingMode, DateTime? deliverTime = null)
        => ParibuExchange.FormatSymbol(baseAsset, quoteAsset, tradingMode, deliverTime);

    /// <inheritdoc />
    protected override ParibuAuthenticationProvider CreateAuthenticationProvider(
        ParibuCredentials credentials)
        => new(credentials);

    /// <inheritdoc />
    public Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookUpdatesAsync(
        string symbol, Action<DataEvent<ParibuStreamOrderBook>> onMessage, CancellationToken ct = default)
        => SubscribeAsync(
            new ParibuOrderBookSubscription(_logger, ParibuExchange.NormalizeSymbol(symbol), onMessage), ct);

    /// <inheritdoc />
    public Task<WebSocketResult<UpdateSubscription>> SubscribeToBookTickerUpdatesAsync(
        string symbol, Action<DataEvent<ParibuStreamBookTicker>> onMessage, CancellationToken ct = default)
        => SubscribeAsync("book-ticker", "book-ticker", symbol, onMessage, ct);

    /// <inheritdoc />
    public Task<WebSocketResult<UpdateSubscription>> SubscribeToLastPriceUpdatesAsync(
        string symbol, Action<DataEvent<ParibuStreamLastPrice>> onMessage, CancellationToken ct = default)
        => SubscribeAsync("match-price", "match-price", symbol, onMessage, ct);

    /// <inheritdoc />
    public Task<WebSocketResult<UpdateSubscription>> SubscribeToTradeUpdatesAsync(
        string symbol, Action<DataEvent<ParibuStreamTrade>> onMessage, CancellationToken ct = default)
        // Kanal "matches", mesaj turu "match". Ayni sanilirsa onay gelir, islem gelmez.
        => SubscribeAsync("matches", "match", symbol, onMessage, ct);

    private Task<WebSocketResult<UpdateSubscription>> SubscribeAsync<T>(
        string channel, string messageType, string symbol, Action<DataEvent<T>> onMessage, CancellationToken ct)
        => SubscribeAsync(
            new ParibuSubscription<T>(
                _logger, channel, messageType, ParibuExchange.NormalizeSymbol(symbol), onMessage), ct);
}
