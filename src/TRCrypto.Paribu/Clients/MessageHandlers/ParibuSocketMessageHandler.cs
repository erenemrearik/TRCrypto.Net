using System.Text.Json;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using CryptoExchange.Net.Converters.SystemTextJson.MessageHandlers;
using TRCrypto.Paribu.Objects.Internal;
using TRCrypto.Paribu.Objects.Models.Socket;

namespace TRCrypto.Paribu.Clients.MessageHandlers;

/// <summary>Gelen akis mesajlarini ilgili abonelige yonlendirir.</summary>
/// <remarks>
/// Tur <c>r.t</c> alanindan okunur; ustteki <c>e</c> ayirt edici degildir. Veri mesajlari
/// parite adiyla, onay ve hatalar istegin <c>id</c> degeriyle eslenir.
/// </remarks>
internal class ParibuSocketMessageHandler : JsonSocketMessageHandler
{
    /// <inheritdoc />
    public override JsonSerializerOptions Options { get; } = ParibuJsonOptions.Default;

    public ParibuSocketMessageHandler()
    {
        // Esleme govde tipine gore kayitlidir. Yeni bir tip icin kayit unutulursa abonelik
        // basarili gorunur ama mesaj ulasmaz.
        AddTopicMapping<ParibuStreamFrame<ParibuStreamBookFrame>>(x => x.Symbol);
        AddTopicMapping<ParibuStreamFrame<ParibuStreamBookTicker>>(x => x.Symbol);
        AddTopicMapping<ParibuStreamFrame<ParibuStreamLastPrice>>(x => x.Symbol);
        AddTopicMapping<ParibuStreamFrame<ParibuStreamTrade>>(x => x.Symbol);
        AddTopicMapping<ParibuStreamFrame<ParibuStreamStatus>>(x => x.Data.Id);
    }

    /// <inheritdoc />
    protected override MessageTypeDefinition[] TypeEvaluators { get; } =
    [
        new MessageTypeDefinition
        {
            Fields = [new PropertyFieldReference("t") { Depth = 2 }],
            TypeIdentifierCallback = x => x.FieldValue("t")!
        }
    ];
}
