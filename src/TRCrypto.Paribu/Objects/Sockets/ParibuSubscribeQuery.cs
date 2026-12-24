using System.Globalization;
using CryptoExchange.Net.Sockets;
using CryptoExchange.Net.Sockets.Default;
using CryptoExchange.Net.Sockets.Default.Routing;
using TRCrypto.Paribu.Objects.Models.Socket;

namespace TRCrypto.Paribu.Objects.Sockets;

/// <summary>Tek bir kanali acma ya da kapama istegi.</summary>
/// <remarks>
/// Borsa bir istekte birden cok kanal kabul eder ama onayi ayni <c>id</c> ile parcalar
/// (D-56); ilk parca istegin tamami icin yanit sayilamaz. Bu yuzden her istek tek kanal
/// tasir.
/// </remarks>
internal class ParibuSubscribeQuery : Query<ParibuStreamFrame<ParibuStreamStatus>>
{
    public ParibuSubscribeQuery(string channel, bool subscribe)
        : this(channel, subscribe, ExchangeHelpers.NextId().ToString(CultureInfo.InvariantCulture))
    {
    }

    private ParibuSubscribeQuery(string channel, bool subscribe, string id)
        : base(
            new ParibuStreamRequest
            {
                Method = subscribe ? "subscribe" : "unsubscribe",
                Channels = [channel],
                Id = id
            },
            authenticated: false)
    {
        MessageRouter = MessageRouter.Create(
            MessageRoute.CreateForQuery<ParibuStreamFrame<ParibuStreamStatus>>(
                subscribe ? "subscribed" : "unsubscribed", id, HandleResponse),
            MessageRoute.CreateForQuery<ParibuStreamFrame<ParibuStreamStatus>>(
                "error", id, HandleResponse));
    }

    private static CallResult<ParibuStreamFrame<ParibuStreamStatus>> HandleResponse(
        SocketConnection connection,
        DateTime receiveTime,
        string? originalData,
        ParibuStreamFrame<ParibuStreamStatus> message)
    {
        if (message.Data.Type != "error")
            return CallResult.Ok(message, originalData);

        var code = (message.Data.Code ?? 0).ToString(CultureInfo.InvariantCulture);
        return CallResult.Fail<ParibuStreamFrame<ParibuStreamStatus>>(
            new ServerError(code, ParibuErrors.Mapping.GetErrorInfo(code, message.Data.Message)),
            originalData);
    }
}

/// <summary>Abonelik istegi govdesi.</summary>
internal record ParibuStreamRequest
{
    [JsonPropertyName("method")]
    public string Method { get; init; } = string.Empty;

    [JsonPropertyName("channels")]
    public string[] Channels { get; init; } = [];

    /// <summary>
    /// Istek kimligi. Metin olmak zorundadir: sayi gonderilirse borsa hatayi <c>id</c>
    /// olmadan dondurur ve istek yanitsiz kalmis gorunur.
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;
}
