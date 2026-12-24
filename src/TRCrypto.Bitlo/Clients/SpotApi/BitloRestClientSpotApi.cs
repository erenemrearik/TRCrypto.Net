using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Converters.MessageParsing;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Bitlo.Clients.MessageHandlers;
using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;
using TRCrypto.Bitlo.Objects.Internal;
using TRCrypto.Bitlo.Objects.Options;

namespace TRCrypto.Bitlo.Clients.SpotApi;

/// <inheritdoc cref="IBitloRestClientSpotApi" />
internal partial class BitloRestClientSpotApi
    : RestApiClient<BitloEnvironment, BitloAuthenticationProvider, BitloCredentials>,
      IBitloRestClientSpotApi
{
    private static readonly string _userAgent =
        $"TRCrypto.Bitlo/{typeof(BitloRestClientSpotApi).Assembly.GetName().Version?.ToString(3)}";

    /// <inheritdoc />
    public new BitloRestOptions ClientOptions => (BitloRestOptions)base.ClientOptions;

    protected override ErrorMapping ErrorMapping => BitloErrors.Mapping;

    protected override IRestMessageHandler MessageHandler { get; } =
        new BitloRestMessageHandler(BitloErrors.Mapping);

    /// <summary>Mumlarin sunuldugu adres.</summary>
    internal string KlineBaseAddress => ClientOptions.Environment.KlineBaseAddress;

    /// <inheritdoc />
    public IBitloRestClientSpotApiExchangeData ExchangeData { get; }

    internal BitloRestClientSpotApi(
        ILoggerFactory? loggerFactory, HttpClient? httpClient, BitloRestOptions options)
        : base(
            loggerFactory,
            BitloExchange.ExchangeName,
            httpClient,
            options.Environment.RestBaseAddress,
            options,
            options.SpotOptions)
    {
        // API bir guvenlik duvarinin arkasindadir ve bazi istemci adlarini 403 ile engeller.
        // CryptoExchange.Net bu basligi gondermez; kutuphane kendini acikca tanitir.
        StandardRequestHeaders = new Dictionary<string, string>
        {
            ["User-Agent"] = _userAgent
        };

        ExchangeData = new BitloRestClientSpotApiExchangeData(this);

        RegisterCapabilities();
    }

    /// <inheritdoc />
    public IBitloRestClientSpotApiShared SharedClient => this;

    /// <inheritdoc />
    public IBitloRestClientSpotSharedApi SharedApi => this;

    /// <inheritdoc />
    public override string FormatSymbol(
        string baseAsset, string quoteAsset, TradingMode tradingMode, DateTime? deliverTime = null)
        => BitloExchange.FormatSymbol(baseAsset, quoteAsset, tradingMode, deliverTime);

    /// <inheritdoc />
    protected override BitloAuthenticationProvider CreateAuthenticationProvider(
        BitloCredentials credentials)
        => new(credentials);

    protected override IMessageSerializer CreateSerializer()
        => new SystemTextJsonMessageSerializer(BitloJsonOptions.Default);

    internal Task<HttpResult<T>> SendAsync<T>(
        RequestDefinition definition,
        Parameters? parameters,
        CancellationToken cancellationToken)
        => base.SendAsync<T>(definition, parameters, cancellationToken);
}
