using System.Globalization;
using System.IO;
using System.Net.Http.Headers;
using System.Text.Json;
using CryptoExchange.Net.Converters.SystemTextJson.MessageHandlers;
using TRCrypto.Bitlo.Objects.Internal;

namespace TRCrypto.Bitlo.Clients.MessageHandlers;

/// <summary>Bitlo hata yanitlarini kutuphane hata tiplerine cevirir.</summary>
/// <remarks>
/// Hata govdesi uc bicimde gelir: belgelenen <c>{"code", "message"}</c>, sunucu catisinin
/// <c>{"status", "error"}</c> nesnesi ve guvenlik duvarinin HTML sayfasi. Belgelenen bicimde
/// kod <c>0</c> ve mesaj bos olabilir; boyle bir kod hicbir sey anlatmadigi icin yerine HTTP
/// durum kodu kullanilir.
/// </remarks>
internal class BitloRestMessageHandler : JsonRestMessageHandler
{
    // Bu uclar taninmayan pariteye hata degil, HTTP 200 ile sifir baytlik govde dondurur.
    private static readonly string[] _emptyWhenUnknown = ["/market/market-ticker", "/market/orderbook"];

    private readonly ErrorMapping _errorMapping;

    public override JsonSerializerOptions Options { get; } = BitloJsonOptions.Default;

    public BitloRestMessageHandler(ErrorMapping errorMapping)
    {
        _errorMapping = errorMapping;
    }

    /// <remarks>Govdenin bos olup olmadigi ancak uzunlugu bilinen bir akista gorulur.</remarks>
    public override bool RequiresSeekableStream => true;

    /// <summary>Bos govdeyi anlamli bir hataya cevirir.</summary>
    /// <remarks>Cevrilmezse cagiran, yanlis yazdigi parite icin "gecersiz JSON" hatasi gorur.</remarks>
    public override ValueTask<Error?> CheckForErrorResponse(
        RequestDefinition request,
        HttpResponseHeaders responseHeaders,
        Stream responseStream)
    {
        if (responseStream.Length > 0)
            return new ValueTask<Error?>((Error?)null);

        return new ValueTask<Error?>(new ServerError(_emptyWhenUnknown.Contains(request.Path)
            ? new ErrorInfo(ErrorType.UnknownSymbol, false, "Borsa bos yanit dondurdu; parite taninmiyor")
            : new ErrorInfo(ErrorType.SystemError, true, "Borsa bos yanit dondurdu")));
    }

    /// <inheritdoc />
    public override async ValueTask<Error> ParseErrorResponse(
        int httpStatusCode,
        HttpResponseHeaders responseHeaders,
        Stream responseStream)
    {
        var code = httpStatusCode.ToString(CultureInfo.InvariantCulture);
        var (parseError, document) = await GetJsonDocument(responseStream).ConfigureAwait(false);

        // "Gecersiz JSON" dondurmek 403 gibi gercek bir nedeni gizlerdi.
        if (parseError != null)
            return new ServerError(code, _errorMapping.GetErrorInfo(code, "Borsa JSON olmayan bir yanit dondurdu"));

        string? message = null;
        var root = document!.RootElement;
        if (root.ValueKind == JsonValueKind.Object)
        {
            if (root.TryGetProperty("code", out var value)
                && value.ValueKind == JsonValueKind.Number
                && value.GetRawText() != "0")
            {
                code = value.GetRawText();
            }

            message = Text(root, "message") ?? Text(root, "error");
        }

        return new ServerError(code, _errorMapping.GetErrorInfo(code, message));
    }

    private static string? Text(JsonElement root, string name)
        => root.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.String
            && !string.IsNullOrEmpty(value.GetString())
                ? value.GetString()
                : null;
}
