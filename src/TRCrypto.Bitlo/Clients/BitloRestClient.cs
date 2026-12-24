using CryptoExchange.Net.Clients;
using Microsoft.Extensions.Options;
using TRCrypto.Bitlo.Clients.SpotApi;
using TRCrypto.Bitlo.Interfaces.Clients;
using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;
using TRCrypto.Bitlo.Objects.Options;

namespace TRCrypto.Bitlo.Clients;

/// <inheritdoc cref="IBitloRestClient" />
public class BitloRestClient
    : BaseRestClient<BitloEnvironment, BitloCredentials>, IBitloRestClient
{
    /// <inheritdoc />
    public IBitloRestClientSpotApi SpotApi { get; }

    /// <summary>Verilen seceneklerle yeni bir istemci olusturur.</summary>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    public BitloRestClient(Action<BitloRestOptions>? optionsDelegate = null)
        : this(null, null, Options.Create(ApplyOptionsDelegate(optionsDelegate)))
    {
    }

    /// <summary>Yeni bir istemci olusturur.</summary>
    /// <param name="httpClient">Kullanilacak HTTP istemcisi.</param>
    /// <param name="loggerFactory">Gunluk fabrikasi.</param>
    /// <param name="options">Secenekler.</param>
    public BitloRestClient(
        HttpClient? httpClient, ILoggerFactory? loggerFactory, IOptions<BitloRestOptions> options)
        : base(loggerFactory, BitloExchange.ExchangeName)
    {
        Initialize(options.Value);

        SpotApi = AddApiClient(new BitloRestClientSpotApi(loggerFactory, httpClient, options.Value));
    }

    /// <summary>Yeni istemciler icin varsayilan secenekleri belirler.</summary>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    public static void SetDefaultOptions(Action<BitloRestOptions> optionsDelegate)
    {
        BitloRestOptions.Default = ApplyOptionsDelegate(optionsDelegate);
    }

    /// <inheritdoc />
    public override void SetApiCredentials(BitloCredentials credentials)
    {
        SpotApi.SetApiCredentials(credentials);
    }
}
