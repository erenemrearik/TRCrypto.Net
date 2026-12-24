using System.Globalization;
using System.IO;
using System.Net.Http.Headers;
using System.Text.Json;
using CryptoExchange.Net.Converters.SystemTextJson.MessageHandlers;
using TRCrypto.Paribu.Objects.Internal;

namespace TRCrypto.Paribu.Clients.MessageHandlers;

/// <summary>Paribu hata yanitlarini kutuphane hata tiplerine cevirir.</summary>
/// <remarks>
/// Borsa hatalari HTTP durum koduyla bildirir ama govdesi iki bicimdedir. API hatalari
/// <c>{"message": "...", "code": 4001}</c>, tanimsiz yollar ise <c>message</c> alani
/// <b>nesne</b> olan baska bir zarf dondurur. Alan dogrudan metin okunursa ikincisi
/// istisna firlatir ve gercek neden kaybolur.
/// </remarks>
internal class ParibuRestMessageHandler : JsonRestMessageHandler
{
    private readonly ErrorMapping _errorMapping;

    public override JsonSerializerOptions Options { get; } = ParibuJsonOptions.Default;

    public ParibuRestMessageHandler(ErrorMapping errorMapping)
    {
        _errorMapping = errorMapping;
    }

    /// <inheritdoc />
    public override async ValueTask<Error> ParseErrorResponse(
        int httpStatusCode,
        HttpResponseHeaders responseHeaders,
        Stream responseStream)
    {
        var (parseError, document) = await GetJsonDocument(responseStream).ConfigureAwait(false);

        // Govde bos ya da JSON degilse elde kalan tek bilgi durum kodudur. "Gecersiz JSON"
        // dondurmek 403 gibi gercek bir nedeni gizlerdi.
        if (parseError != null)
        {
            var status = httpStatusCode.ToString(CultureInfo.InvariantCulture);
            return new ServerError(status, _errorMapping.GetErrorInfo(status, "Borsa JSON olmayan bir yanit dondurdu"));
        }

        var root = document!.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("code", out var codeProperty)
            || codeProperty.ValueKind != JsonValueKind.Number)
        {
            return new ServerError(httpStatusCode, ErrorInfo.Unknown);
        }

        var message = root.TryGetProperty("message", out var messageProperty)
            && messageProperty.ValueKind == JsonValueKind.String
                ? messageProperty.GetString()
                : null;

        var code = codeProperty.GetInt32().ToString(CultureInfo.InvariantCulture);
        return new ServerError(code, _errorMapping.GetErrorInfo(code, message));
    }
}
