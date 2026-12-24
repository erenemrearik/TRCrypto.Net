using System.Net.WebSockets;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using CryptoExchange.Net.Sockets;
using CryptoExchange.Net.Sockets.Default;
using CryptoExchange.Net.Sockets.Interfaces;
using Microsoft.Extensions.Options;
using TRCrypto.Bitlo.Clients.MessageHandlers;
using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;
using TRCrypto.Bitlo.Objects.Models;
using TRCrypto.Bitlo.Objects.Models.Socket;
using TRCrypto.Bitlo.Objects.Options;
using TRCrypto.Bitlo.Objects.Sockets;

namespace TRCrypto.Bitlo.Clients.SpotApi;

/// <inheritdoc cref="IBitloSocketClientSpotApi" />
internal partial class BitloSocketClientSpotApi
    : SocketApiClient<BitloEnvironment, BitloAuthenticationProvider, BitloCredentials>,
      IBitloSocketClientSpotApi
{
    private static readonly TimeSpan _firstDataTimeout = TimeSpan.FromSeconds(15);

    private readonly SemaphoreSlim _sessionLock = new(1, 1);
    private readonly BitloRestClient _restClient;

    /// <inheritdoc />
    public new BitloSocketOptions ClientOptions => (BitloSocketOptions)base.ClientOptions;

    protected override ErrorMapping ErrorMapping => BitloErrors.Mapping;

    internal BitloSocketClientSpotApi(ILoggerFactory? loggerFactory, BitloSocketOptions options)
        : base(
            loggerFactory,
            BitloExchange.ExchangeName,
            options.Environment.SocketBaseAddress,
            options,
            options.SpotOptions)
    {
        // Akis emir defterinin goruntusunu gondermez; goruntu REST'ten alinir.
        _restClient = new BitloRestClient(null, loggerFactory, Options.Create(new BitloRestOptions
        {
            Environment = options.Environment,
            Proxy = options.Proxy,
            RateLimiterEnabled = options.RateLimiterEnabled,
            LogSensitiveData = options.LogSensitiveData
        }));

        RegisterCapabilities();
    }

    /// <inheritdoc />
    public IBitloSocketClientSpotApiShared SharedClient => this;

    /// <inheritdoc />
    public IBitloSocketClientSpotSharedApi SharedApi => this;

    /// <inheritdoc />
    protected override IMessageSerializer CreateSerializer() => new StompSerializer();

    /// <inheritdoc />
    public override ISocketMessageHandler CreateMessageConverter(WebSocketMessageType messageType)
        => new BitloSocketMessageHandler();

    /// <inheritdoc />
    public override string FormatSymbol(
        string baseAsset, string quoteAsset, TradingMode tradingMode, DateTime? deliverTime = null)
        => BitloExchange.FormatSymbol(baseAsset, quoteAsset, tradingMode, deliverTime);

    /// <inheritdoc />
    protected override BitloAuthenticationProvider CreateAuthenticationProvider(BitloCredentials credentials)
        => new(credentials);

    /// <inheritdoc />
    protected override async Task<CallResult> ConnectSocketAsync(
        ISocketConnection socketConnection, CancellationToken ct)
    {
        var result = await base.ConnectSocketAsync(socketConnection, ct).ConfigureAwait(false);
        if (!result.Success || socketConnection is not SocketConnection connection)
            return result;

        result = await OpenSessionAsync(connection).ConfigureAwait(false);
        if (!result.Success)
            await connection.CloseAsync().ConfigureAwait(false);

        return result;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Yeniden baglanista kutuphane yalnizca abonelikleri yeniler. STOMP oturumu acilmadan
    /// gonderilen abonelige borsa hata donmez ve hic veri gondermez (D-63).
    /// </remarks>
    protected override async Task<CallResult> RevitalizeRequestAsync(Subscription subscription)
    {
        var connection = _socketConnections.Values.FirstOrDefault(x => x.Subscriptions.Contains(subscription));

        return connection == null
            ? CallResult.Fail(new WebError("Aboneligin baglantisi bulunamadi"))
            : await OpenSessionAsync(connection).ConfigureAwait(false);
    }

    /// <summary>Baglantida STOMP oturumu yoksa acar.</summary>
    /// <remarks>
    /// Oturumun acik oldugu <see cref="SocketConnection.Authenticated"/> ile izlenir: kutuphane
    /// bu degeri baglanti koptugu anda kendisi sifirlar.
    /// </remarks>
    private async Task<CallResult> OpenSessionAsync(SocketConnection connection)
    {
        await _sessionLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (connection.Authenticated)
                return CallResult.Ok();

            var result = await connection.SendAndWaitQueryAsync(
                new BitloConnectQuery(connection.ConnectionUri.Host)).ConfigureAwait(false);
            if (!result.Success)
                return CallResult.Fail(result.Error);

            connection.Authenticated = true;
            return CallResult.Ok();
        }
        finally
        {
            _sessionLock.Release();
        }
    }

    /// <inheritdoc />
    protected override bool HandleUnhandledMessage(
        SocketConnection connection, string typeIdentifier, ReadOnlySpan<byte> data)
        => typeIdentifier == Stomp.Heartbeat;

    /// <inheritdoc />
    public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTickerUpdatesAsync(
        Action<DataEvent<BitloTicker[]>> onMessage, CancellationToken ct = default)
        => await SubscribeToTickersAsync(_ => null, onMessage, ct).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTickerUpdatesAsync(
        string symbol, Action<DataEvent<BitloTicker>> onMessage, CancellationToken ct = default)
    {
        symbol = BitloExchange.NormalizeSymbol(symbol);

        return await SubscribeToTickersAsync(
            tickers => tickers.Any(x => x.Symbol == symbol)
                ? null
                : new ServerError(new ErrorInfo(ErrorType.UnknownSymbol, $"Taninmayan parite: {symbol}")),
            update =>
            {
                var ticker = update.Data.FirstOrDefault(x => x.Symbol == symbol);
                if (ticker != null)
                    onMessage(update.ToType(ticker).WithSymbol(symbol));
            },
            ct).ConfigureAwait(false);
    }

    /// <summary>Ticker kanalina abone olur ve ilk mesaji gorene kadar bekler.</summary>
    /// <remarks>
    /// Borsa aboneligi onaylamaz. Bu kanal her saniye mesaj gonderdigi icin ilk mesaj onay yerine
    /// gecer; aksi halde calismayan bir abonelik basarili gorunurdu.
    /// </remarks>
    private async Task<WebSocketResult<UpdateSubscription>> SubscribeToTickersAsync(
        Func<BitloTicker[], Error?> validate, Action<DataEvent<BitloTicker[]>> onMessage, CancellationToken ct)
    {
        var first = new TaskCompletionSource<Error?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var subscription = new BitloTickerSubscription(_logger, update =>
        {
            if (!first.Task.IsCompleted)
                first.TrySetResult(validate(update.Data));

            onMessage(update);
        });

        var result = await SubscribeAsync(subscription, ct).ConfigureAwait(false);
        return await ConfirmAsync(result, first.Task, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookUpdatesAsync(
        string symbol, Action<DataEvent<BitloStreamOrderBook>> onMessage, CancellationToken ct = default)
    {
        var subscription = new BitloOrderBookSubscription(
            _logger,
            BitloExchange.NormalizeSymbol(symbol),
            _restClient.SpotApi.ExchangeData.GetOrderBookAsync,
            onMessage);

        var result = await SubscribeAsync(subscription, ct).ConfigureAwait(false);
        return await ConfirmAsync(result, subscription.Ready, ct).ConfigureAwait(false);
    }

    private async Task<WebSocketResult<UpdateSubscription>> ConfirmAsync(
        WebSocketResult<UpdateSubscription> result, Task<Error?> confirmation, CancellationToken ct)
    {
        if (!result.Success)
            return result;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var finished = await Task.WhenAny(confirmation, Task.Delay(_firstDataTimeout, timeout.Token))
            .ConfigureAwait(false);
        timeout.Cancel();

        Error? error;
        if (finished == confirmation)
            error = await confirmation.ConfigureAwait(false);
        else if (ct.IsCancellationRequested)
            error = new CancellationRequestedError();
        else
            error = new TimeoutError("Abonelik gonderildi ama borsadan veri gelmedi");

        if (error == null)
            return result;

        await result.Data.CloseAsync().ConfigureAwait(false);
        return WebSocketResult.Fail<UpdateSubscription>(Exchange, error);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _restClient.Dispose();

        base.Dispose(disposing);
    }
}
