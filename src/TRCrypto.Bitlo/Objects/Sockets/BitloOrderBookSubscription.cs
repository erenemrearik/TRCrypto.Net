using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.Sockets.Default;

using TRCrypto.Bitlo.Objects.Models;
using TRCrypto.Bitlo.Objects.Models.Socket;

namespace TRCrypto.Bitlo.Objects.Sockets;

/// <summary>REST goruntusu ve akis farklarindan guncel defteri uretip ileten abonelik.</summary>
/// <remarks>
/// Akis goruntu gondermez, yalnizca farklari tasir. Goruntu REST'ten, her abone olunusta ve her
/// yeniden baglanista alinir; defterin sirasi bozulursa ya da derinligi azalirsa yenilenir.
/// </remarks>
internal class BitloOrderBookSubscription : BitloSubscription<BitloStreamBookDiff>
{
    private static readonly Action<ILogger, string, string, Exception?> _logSnapshotFailed =
        LoggerMessage.Define<string, string>(
            LogLevel.Warning, new EventId(1, "OrderBookSnapshotFailed"),
            "Bitlo {Symbol} emir defteri goruntusu alinamadi, yeniden denenecek: {Error}");

    private static readonly TimeSpan _gapTolerance = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan _retryDelay = TimeSpan.FromSeconds(2);

#if NET9_0_OR_GREATER
    private readonly Lock _lock = new();
#else
    private readonly object _lock = new();
#endif
    private readonly OrderBookMerger _merger = new();
    private readonly TaskCompletionSource<Error?> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Func<string, CancellationToken, Task<HttpResult<BitloOrderBook>>> _getSnapshot;
    private readonly Action<DataEvent<BitloStreamOrderBook>> _handler;
    private readonly string _symbol;

    // Baglanti her koptugunda artar; onceki baglantidan kalan isler sonucunu uygulamaz.
    private int _epoch;
    private bool _loading;
    private bool _checkingGap;

    public BitloOrderBookSubscription(
        ILogger logger,
        string symbol,
        Func<string, CancellationToken, Task<HttpResult<BitloOrderBook>>> getSnapshot,
        Action<DataEvent<BitloStreamOrderBook>> handler)
        : base(logger, "/topic/market/" + symbol)
    {
        _symbol = symbol;
        _getSnapshot = getSnapshot;
        _handler = handler;
    }

    /// <summary>Ilk goruntu alindiginda <c>null</c>, alinamadiysa hatayla tamamlanir.</summary>
    public Task<Error?> Ready => _ready.Task;

    /// <inheritdoc />
    public override void HandleSubQueryResponse(SocketConnection connection, object? message)
    {
        lock (_lock)
            RequestSnapshot();
    }

    /// <inheritdoc />
    public override void DoHandleReset()
    {
        lock (_lock)
        {
            _epoch++;
            _loading = false;
            _checkingGap = false;
            _merger.Reset();
        }
    }

    protected override void HandleUpdate(DateTime receiveTime, string? originalData, BitloStreamBookDiff message)
    {
        lock (_lock)
        {
            if (_merger.Apply(message))
                Publish(receiveTime, message.Timestamp, originalData);

            if (_merger.Sequence == null)
                return;

            if (_merger.IsShallow)
                RequestSnapshot();

            if (_merger.HasGap)
                CheckGapLater();
        }
    }

    private void Publish(DateTime receiveTime, DateTime? eventTime, string? originalData)
    {
        var book = _merger.ToOrderBook(_symbol);
        var update = new DataEvent<BitloStreamOrderBook>(
                BitloExchange.ExchangeName, book, receiveTime, originalData!)
            .WithSymbol(_symbol)
            .WithSequenceNumber(book.Sequence)
            .WithUpdateType(SocketUpdateType.Snapshot);

        _handler(eventTime is { } time ? update.WithDataTimestamp(time, null) : update);
    }

    /// <summary>Eksik fark cogunlukla hemen arkadan gelir; gelmezse yeni goruntu istenir.</summary>
    private void CheckGapLater()
    {
        if (_checkingGap)
            return;

        _checkingGap = true;
        var epoch = _epoch;
        _ = Task.Run(async () =>
        {
            await Task.Delay(_gapTolerance).ConfigureAwait(false);
            lock (_lock)
            {
                if (epoch != _epoch)
                    return;

                _checkingGap = false;
                if (_merger.HasGap)
                    RequestSnapshot();
            }
        });
    }

    private void RequestSnapshot()
    {
        if (_loading || !Active)
            return;

        _loading = true;
        var epoch = _epoch;
        _ = Task.Run(() => LoadSnapshotAsync(epoch));
    }

    private async Task LoadSnapshotAsync(int epoch)
    {
        while (true)
        {
            Error? error;
            try
            {
                var result = await _getSnapshot(_symbol, CancellationToken.None).ConfigureAwait(false);
                if (Finish(epoch, result))
                    return;

                error = result.Error;
            }
            catch (Exception exception)
            {
                // Kullanicinin isleyicisi de buradan cagrilir; hatasi defteri durdurmamalidir.
                error = new WebError(exception.Message, exception);
                InvokeExceptionHandler(exception);
            }

            if (error != null)
                _logSnapshotFailed(_logger, _symbol, error.ToString(), null);

            await Task.Delay(_retryDelay).ConfigureAwait(false);

            lock (_lock)
            {
                if (epoch != _epoch || !Active)
                    return;
            }
        }
    }

    /// <returns>Yeniden denemek gerekmiyorsa <c>true</c>.</returns>
    private bool Finish(int epoch, HttpResult<BitloOrderBook> result)
    {
        lock (_lock)
        {
            if (epoch != _epoch)
                return true;

            if (!Active)
            {
                _ready.TrySetResult(new WebError("Abonelik kapatildi"));
                return true;
            }

            if (!result.Success)
            {
                // Ilk goruntunun hatasi cagirana doner (ornegin taninmayan parite).
                if (!_ready.TrySetResult(result.Error))
                    return false;

                _loading = false;
                return true;
            }

            _merger.ApplySnapshot(result.Data);
            _ready.TrySetResult(null);

            // Aralik kaldiysa goruntu akistan geridedir; bir sonraki deneme yetisir.
            var done = !_merger.HasGap;
            if (done)
                _loading = false;

            Publish(DateTime.UtcNow, null, null);
            return done;
        }
    }
}
