using CryptoExchange.Net.Clients;
using Microsoft.Extensions.Options;
using TRCrypto.Paribu.Clients.SpotApi;
using TRCrypto.Paribu.Interfaces.Clients;
using TRCrypto.Paribu.Interfaces.Clients.SpotApi;
using TRCrypto.Paribu.Objects.Options;

namespace TRCrypto.Paribu.Clients;

/// <inheritdoc cref="IParibuRestClient" />
public class ParibuRestClient
    : BaseRestClient<ParibuEnvironment, ParibuCredentials>, IParibuRestClient
{
    /// <inheritdoc />
    public IParibuRestClientSpotApi SpotApi { get; }

    /// <summary>Verilen seceneklerle yeni bir istemci olusturur.</summary>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    public ParibuRestClient(Action<ParibuRestOptions>? optionsDelegate = null)
        : this(null, null, Options.Create(ApplyOptionsDelegate(optionsDelegate)))
    {
    }

    /// <summary>Yeni bir istemci olusturur.</summary>
    /// <param name="httpClient">Kullanilacak HTTP istemcisi.</param>
    /// <param name="loggerFactory">Gunluk fabrikasi.</param>
    /// <param name="options">Secenekler.</param>
    public ParibuRestClient(
        HttpClient? httpClient, ILoggerFactory? loggerFactory, IOptions<ParibuRestOptions> options)
        : base(loggerFactory, ParibuExchange.ExchangeName)
    {
        Initialize(options.Value);

        SpotApi = AddApiClient(new ParibuRestClientSpotApi(loggerFactory, httpClient, options.Value));
    }

    /// <summary>Yeni istemciler icin varsayilan secenekleri belirler.</summary>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    public static void SetDefaultOptions(Action<ParibuRestOptions> optionsDelegate)
    {
        ParibuRestOptions.Default = ApplyOptionsDelegate(optionsDelegate);
    }

    /// <inheritdoc />
    public override void SetApiCredentials(ParibuCredentials credentials)
    {
        SpotApi.SetApiCredentials(credentials);
    }
}
