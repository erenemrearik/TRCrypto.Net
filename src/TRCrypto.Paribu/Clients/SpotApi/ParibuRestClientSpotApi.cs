using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Converters.MessageParsing;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Paribu.Clients.MessageHandlers;
using TRCrypto.Paribu.Interfaces.Clients.SpotApi;
using TRCrypto.Paribu.Objects.Internal;
using TRCrypto.Paribu.Objects.Options;

namespace TRCrypto.Paribu.Clients.SpotApi;

/// <inheritdoc cref="IParibuRestClientSpotApi" />
internal partial class ParibuRestClientSpotApi
    : RestApiClient<ParibuEnvironment, ParibuAuthenticationProvider, ParibuCredentials>,
      IParibuRestClientSpotApi
{
    private static readonly string _userAgent =
        $"TRCrypto.Paribu/{typeof(ParibuRestClientSpotApi).Assembly.GetName().Version?.ToString(3)}";

    /// <inheritdoc />
    public new ParibuRestOptions ClientOptions => (ParibuRestOptions)base.ClientOptions;

    protected override ErrorMapping ErrorMapping => ParibuErrors.Mapping;

    protected override IRestMessageHandler MessageHandler { get; } =
        new ParibuRestMessageHandler(ParibuErrors.Mapping);

    /// <inheritdoc />
    public IParibuRestClientSpotApiExchangeData ExchangeData { get; }

    internal ParibuRestClientSpotApi(
        ILoggerFactory? loggerFactory, HttpClient? httpClient, ParibuRestOptions options)
        : base(
            loggerFactory,
            ParibuExchange.ExchangeName,
            httpClient,
            options.Environment.RestBaseAddress,
            options,
            options.SpotOptions)
    {
        // /initials/config, User-Agent tasimayan istegi bos govdeli 403 ile reddeder.
        // CryptoExchange.Net bu basligi gondermez; kutuphane kendini acikca tanitir.
        StandardRequestHeaders = new Dictionary<string, string>
        {
            ["User-Agent"] = _userAgent
        };

        ExchangeData = new ParibuRestClientSpotApiExchangeData(this);

        RegisterCapabilities();
    }

    /// <inheritdoc />
    public IParibuRestClientSpotApiShared SharedClient => this;

    /// <inheritdoc />
    public IParibuRestClientSpotSharedApi SharedApi => this;

    /// <inheritdoc />
    public override string FormatSymbol(
        string baseAsset, string quoteAsset, TradingMode tradingMode, DateTime? deliverTime = null)
        => ParibuExchange.FormatSymbol(baseAsset, quoteAsset, tradingMode, deliverTime);

    /// <inheritdoc />
    protected override ParibuAuthenticationProvider CreateAuthenticationProvider(
        ParibuCredentials credentials)
        => new(credentials);

    protected override IMessageSerializer CreateSerializer()
        => new SystemTextJsonMessageSerializer(ParibuJsonOptions.Default);

    /// <summary>Istegi gonderir ve bos (<c>null</c>) govdeyi hataya cevirir.</summary>
    /// <remarks>
    /// <c>/orderbook</c> tanimadigi parite icin hata degil, HTTP 200 ile <c>null</c>
    /// dondurur. Oldugu gibi iletilirse cagiran taraf basarili bir sonucun icinde
    /// <c>null</c> veri bulur.
    /// </remarks>
    internal async Task<HttpResult<T>> SendAsync<T>(
        RequestDefinition definition,
        Parameters? parameters,
        CancellationToken cancellationToken) where T : class
    {
        var result = await base
            .SendAsync<T>(definition, parameters, cancellationToken)
            .ConfigureAwait(false);

        if (result.Success && result.Data is null)
        {
            return HttpResult.Fail<T>(result, new ServerError(
                new ErrorInfo(ErrorType.UnknownSymbol, false, "Borsa bos yanit dondurdu; parite taninmiyor")));
        }

        return result;
    }
}
