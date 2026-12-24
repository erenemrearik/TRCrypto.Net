using CryptoExchange.Net.Sockets;
using CryptoExchange.Net.Sockets.Default.Routing;

namespace TRCrypto.Bitlo.Objects.Sockets;

/// <summary>STOMP oturumunu acar.</summary>
internal class BitloConnectQuery : Query<StompFrame>
{
    public BitloConnectQuery(string host)
        : base(Stomp.ConnectFrame(host), authenticated: false)
    {
        MessageRouter = MessageRouter.CreateForQuery<StompFrame>(
            [Stomp.Connected, Stomp.Error],
            (_, _, originalData, frame) => frame.Command == Stomp.Connected
                ? CallResult.Ok(frame, originalData)
                : CallResult.Fail<StompFrame>(
                    new ServerError(new ErrorInfo(ErrorType.SystemError, frame.Message ?? "STOMP oturumu acilamadi")),
                    originalData));
    }
}

/// <summary>Abone olma ya da abonelikten cikma cercevesi.</summary>
/// <remarks>
/// Borsa bu cerceveleri onaylamaz; <c>receipt</c> basligini da yok sayar (D-63). Yanit beklemek
/// her aboneligi zaman asimina dusururdu.
/// </remarks>
internal class BitloCommandQuery : Query<object>
{
    public BitloCommandQuery(string frame)
        : base(frame, authenticated: false)
    {
        ExpectsResponse = false;
        MessageRouter = MessageRouter.Create();
    }
}
