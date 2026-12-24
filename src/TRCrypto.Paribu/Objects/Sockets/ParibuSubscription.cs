using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.Sockets;
using CryptoExchange.Net.Sockets.Default;
using CryptoExchange.Net.Sockets.Default.Routing;
using TRCrypto.Paribu.Objects.Internal;
using TRCrypto.Paribu.Objects.Models.Socket;

namespace TRCrypto.Paribu.Objects.Sockets;

/// <summary>Bir kanal ve parite ciftine yapilan aboneligin ortak davranisi.</summary>
internal abstract class ParibuSubscriptionBase : Subscription
{
    private readonly string _channel;

    protected ParibuSubscriptionBase(ILogger logger, string channel, string symbol)
        : base(logger, authenticated: false)
    {
        _channel = channel + ":" + symbol;
        Topic = _channel;
    }

    /// <inheritdoc />
    protected override Query GetSubQuery(SocketConnection connection)
        => new ParibuSubscribeQuery(_channel, subscribe: true);

    /// <inheritdoc />
    protected override Query GetUnsubQuery(SocketConnection connection)
        => new ParibuSubscribeQuery(_channel, subscribe: false);

    protected static DataEvent<T> CreateEvent<T>(
        T data, string symbol, DateTime eventTime, DateTime receiveTime, string? originalData)
        => new DataEvent<T>(ParibuExchange.ExchangeName, data, receiveTime, originalData!)
            .WithSymbol(symbol)
            .WithDataTimestamp(eventTime, null);

    /// <summary>Kanali kapatip yeniden acar; borsa yeni goruntuyu yalnizca boyle gonderir.</summary>
    protected async Task<bool> RefreshChannelAsync(SocketConnection connection)
    {
        await connection.SendAndWaitQueryAsync(GetUnsubQuery(connection)).ConfigureAwait(false);
        var result = await connection.SendAndWaitQueryAsync(GetSubQuery(connection)).ConfigureAwait(false);
        return result.Success;
    }
}

/// <summary>Her mesaji oldugu gibi ileten abonelik.</summary>
/// <typeparam name="T">Gelen guncellemenin govde tipi.</typeparam>
internal class ParibuSubscription<T> : ParibuSubscriptionBase
{
    private readonly Action<DataEvent<T>> _handler;
    private readonly string _symbol;

    /// <param name="logger">Gunluk.</param>
    /// <param name="channel">Kanal adi, ornegin <c>matches</c>.</param>
    /// <param name="messageType">Mesajdaki <c>r.t</c> degeri; kanal adindan farkli olabilir.</param>
    /// <param name="symbol">Native parite adi.</param>
    /// <param name="handler">Guncelleme geldiginde cagrilacak islev.</param>
    public ParibuSubscription(
        ILogger logger, string channel, string messageType, string symbol, Action<DataEvent<T>> handler)
        : base(logger, channel, symbol)
    {
        _symbol = symbol;
        _handler = handler;
        MessageRouter = MessageRouter.CreateForEvent<ParibuStreamFrame<T>>(messageType, symbol, HandleUpdate);
    }

    private CallResult HandleUpdate(
        SocketConnection connection, DateTime receiveTime, string? originalData, ParibuStreamFrame<T> message)
    {
        _handler(CreateEvent(message.Data, _symbol, message.EventTime, receiveTime, originalData));
        return CallResult.Ok();
    }
}

/// <summary>Goruntu ve farklari birlestirip guncel defteri ileten abonelik.</summary>
/// <remarks>
/// <para>
/// Goruntu yalnizca kanal ilk acildiginda gelir. Ayni baglantida ayni pariteye ikinci bir
/// abonelik acildiginda kutuphane istegi hic gondermez, borsa da acik bir kanal icin yeni
/// goruntu vermez; ikinci abone yalnizca farklari gorurdu ve hic guncelleme uretemezdi.
/// </para>
/// <para>
/// Goruntusuz kalan ya da sira atlayan abonelik bu yuzden kanali kapatip yeniden acar.
/// Yeni goruntu ayni kanali dinleyen herkese ulasir ve onlarin defterini de yeniler.
/// </para>
/// </remarks>
internal class ParibuOrderBookSubscription : ParibuSubscriptionBase
{
    private static readonly Action<ILogger, string, Exception?> _logOutOfSync = LoggerMessage.Define<string>(
        LogLevel.Warning, new EventId(1, "OrderBookOutOfSync"),
        "Paribu {Symbol} emir defteri senkron degil, yeni goruntu isteniyor");

    private static readonly Action<ILogger, string, Exception?> _logRefreshFailed = LoggerMessage.Define<string>(
        LogLevel.Error, new EventId(2, "OrderBookRefreshFailed"),
        "Paribu {Symbol} emir defteri yenilenemedi");

    private static readonly TimeSpan _refreshInterval = TimeSpan.FromSeconds(10);

    private readonly Action<DataEvent<ParibuStreamOrderBook>> _handler;
    private readonly string _symbol;
    private readonly OrderBookMerger _merger = new();
    private DateTime _lastRefresh = DateTime.MinValue;

    public ParibuOrderBookSubscription(
        ILogger logger, string symbol, Action<DataEvent<ParibuStreamOrderBook>> handler)
        : base(logger, "orderbook", symbol)
    {
        _symbol = symbol;
        _handler = handler;
        MessageRouter = MessageRouter.CreateForEvent<ParibuStreamFrame<ParibuStreamBookFrame>>(
            ["snapshot", "diff", "heartbeat"], [symbol], HandleUpdate);
    }

    /// <inheritdoc />
    public override void DoHandleReset()
    {
        // Baglanti yenilendi; eski defterin ustune yeni farklar uygulanmamalidir.
        _merger.Reset();
        _lastRefresh = DateTime.MinValue;
    }

    private CallResult HandleUpdate(
        SocketConnection connection,
        DateTime receiveTime,
        string? originalData,
        ParibuStreamFrame<ParibuStreamBookFrame> message)
    {
        switch (_merger.Apply(message.Data))
        {
            case MergeResult.Updated:
                var book = _merger.ToOrderBook();
                _handler(CreateEvent(book, _symbol, message.EventTime, receiveTime, originalData)
                    .WithSequenceNumber(book.Sequence)
                    .WithUpdateType(SocketUpdateType.Snapshot));
                break;

            case MergeResult.OutOfSync:
                RequestSnapshot(connection, receiveTime);
                break;
        }

        return CallResult.Ok();
    }

    private void RequestSnapshot(SocketConnection connection, DateTime now)
    {
        // Istek yoldayken gelen her fark yeni bir istek dogurmamali; yanit hic gelmezse de
        // abonelik sonsuza kadar sessiz kalmamalidir.
        if (now - _lastRefresh < _refreshInterval)
            return;

        _lastRefresh = now;
        _logOutOfSync(_logger, _symbol, null);

        // Yaniti bu mesaji isleyen dongu okuyacagi icin burada beklenemez.
        _ = Task.Run(async () =>
        {
            try
            {
                if (!await RefreshChannelAsync(connection).ConfigureAwait(false))
                    await connection.TriggerReconnectAsync().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _logRefreshFailed(_logger, _symbol, exception);
                InvokeExceptionHandler(exception);
            }
        });
    }
}
