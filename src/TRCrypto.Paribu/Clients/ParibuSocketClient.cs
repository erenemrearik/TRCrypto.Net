using CryptoExchange.Net.Clients;
using Microsoft.Extensions.Options;
using TRCrypto.Paribu.Clients.SpotApi;
using TRCrypto.Paribu.Interfaces.Clients;
using TRCrypto.Paribu.Interfaces.Clients.SpotApi;
using TRCrypto.Paribu.Objects.Options;

namespace TRCrypto.Paribu.Clients;

/// <inheritdoc cref="IParibuSocketClient" />
public class ParibuSocketClient
    : BaseSocketClient<ParibuEnvironment, ParibuCredentials>, IParibuSocketClient
{
    /// <inheritdoc />
    public IParibuSocketClientSpotApi SpotApi { get; }

    /// <summary>Verilen seceneklerle yeni bir istemci olusturur.</summary>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    public ParibuSocketClient(Action<ParibuSocketOptions>? optionsDelegate = null)
        : this(Options.Create(ApplyOptionsDelegate(optionsDelegate)), null)
    {
    }

    /// <summary>Yeni bir istemci olusturur.</summary>
    /// <param name="options">Secenekler.</param>
    /// <param name="loggerFactory">Gunluk fabrikasi.</param>
    public ParibuSocketClient(
        IOptions<ParibuSocketOptions> options, ILoggerFactory? loggerFactory = null)
        : base(loggerFactory, ParibuExchange.ExchangeName)
    {
        Initialize(options.Value);

        SpotApi = AddApiClient(new ParibuSocketClientSpotApi(loggerFactory, options.Value));
    }

    /// <summary>Yeni istemciler icin varsayilan secenekleri belirler.</summary>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    public static void SetDefaultOptions(Action<ParibuSocketOptions> optionsDelegate)
    {
        ParibuSocketOptions.Default = ApplyOptionsDelegate(optionsDelegate);
    }

    /// <inheritdoc />
    public override void SetApiCredentials(ParibuCredentials credentials)
    {
        SpotApi.SetApiCredentials(credentials);
    }
}
