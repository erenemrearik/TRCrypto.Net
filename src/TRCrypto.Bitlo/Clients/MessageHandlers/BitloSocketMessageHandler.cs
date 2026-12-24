using System.Net.WebSockets;
using System.Text.Json;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using TRCrypto.Bitlo.Objects.Internal;
using TRCrypto.Bitlo.Objects.Sockets;

namespace TRCrypto.Bitlo.Clients.MessageHandlers;

/// <summary>Gelen STOMP cercevelerini ilgili abonelige yonlendirir.</summary>
/// <remarks>
/// Veri mesajlari kanal adiyla eslenir; kanal adi pariteyi de icerdigi icin
/// <c>AddTopicMapping</c> kaydi gerekmez.
/// </remarks>
internal class BitloSocketMessageHandler : ISocketMessageHandler
{
    /// <inheritdoc />
    public string? GetTypeIdentifier(ReadOnlySpan<byte> data, WebSocketMessageType? webSocketMessageType)
        => Stomp.GetIdentifier(data);

    /// <inheritdoc />
    public string? GetTopicFilter(object deserializedObject) => null;

    /// <inheritdoc />
    public object Deserialize(ReadOnlySpan<byte> data, Type type)
        => type == typeof(StompFrame)
            ? Stomp.Read(data)
            : JsonSerializer.Deserialize(Stomp.GetBody(data), type, BitloJsonOptions.Default)!;
}
