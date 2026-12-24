using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.Sockets;
using CryptoExchange.Net.Sockets.Default;
using CryptoExchange.Net.Sockets.Default.Routing;

using TRCrypto.Bitlo.Objects.Models;
using TRCrypto.Bitlo.Objects.Models.Socket;

namespace TRCrypto.Bitlo.Objects.Sockets;

/// <summary>Bir STOMP kanalina yapilan abonelik.</summary>
/// <typeparam name="T">Mesaj govdesinin tipi.</typeparam>
internal abstract class BitloSubscription<T> : Subscription
{
    private readonly string _destination;

    protected BitloSubscription(ILogger logger, string destination)
        : base(logger, authenticated: false)
    {
        _destination = destination;
        Topic = destination;

        // Mesajin turu kanal adidir (Stomp.GetIdentifier); ayri bir konu suzgeci gerekmez.
        MessageRouter = MessageRouter.CreateForEvent<T>(destination, (_, receiveTime, originalData, message) =>
        {
            HandleUpdate(receiveTime, originalData, message);
            return CallResult.Ok();
        });
    }

    protected abstract void HandleUpdate(DateTime receiveTime, string? originalData, T message);

    /// <inheritdoc />
    protected override Query GetSubQuery(SocketConnection connection)
        => new BitloCommandQuery(Stomp.SubscribeFrame(_destination));

    /// <inheritdoc />
    protected override Query GetUnsubQuery(SocketConnection connection)
        => new BitloCommandQuery(Stomp.UnsubscribeFrame(_destination));
}

/// <summary>Tum paritelerin ozetini dinleyen abonelik.</summary>
internal class BitloTickerSubscription(ILogger logger, Action<DataEvent<BitloTicker[]>> handler)
    : BitloSubscription<BitloTicker[]>(logger, "/topic/ticker/all")
{
    protected override void HandleUpdate(DateTime receiveTime, string? originalData, BitloTicker[] message)
        => handler(new DataEvent<BitloTicker[]>(BitloExchange.ExchangeName, message, receiveTime, originalData!)
            .WithUpdateType(SocketUpdateType.Snapshot));
}
