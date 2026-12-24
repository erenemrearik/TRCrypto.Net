using CryptoExchange.Net.Clients;
using Microsoft.Extensions.Options;
using TRCrypto.Bitlo.Clients.SpotApi;
using TRCrypto.Bitlo.Interfaces.Clients;
using TRCrypto.Bitlo.Interfaces.Clients.SpotApi;
using TRCrypto.Bitlo.Objects.Options;

namespace TRCrypto.Bitlo.Clients;

/// <inheritdoc cref="IBitloSocketClient" />
public class BitloSocketClient : BaseSocketClient<BitloEnvironment, BitloCredentials>, IBitloSocketClient
{
    /// <inheritdoc />
    public IBitloSocketClientSpotApi SpotApi { get; }

    /// <summary>Verilen seceneklerle yeni bir istemci olusturur.</summary>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    public BitloSocketClient(Action<BitloSocketOptions>? optionsDelegate = null)
        : this(Options.Create(ApplyOptionsDelegate(optionsDelegate)), null)
    {
    }

    /// <summary>Yeni bir istemci olusturur.</summary>
    /// <param name="options">Secenekler.</param>
    /// <param name="loggerFactory">Gunluk fabrikasi.</param>
    public BitloSocketClient(IOptions<BitloSocketOptions> options, ILoggerFactory? loggerFactory = null)
        : base(loggerFactory, BitloExchange.ExchangeName)
    {
        Initialize(options.Value);

        SpotApi = AddApiClient(new BitloSocketClientSpotApi(loggerFactory, options.Value));
    }

    /// <summary>Yeni istemciler icin varsayilan secenekleri belirler.</summary>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    public static void SetDefaultOptions(Action<BitloSocketOptions> optionsDelegate)
    {
        BitloSocketOptions.Default = ApplyOptionsDelegate(optionsDelegate);
    }

    /// <inheritdoc />
    public override void SetApiCredentials(BitloCredentials credentials)
    {
        SpotApi.SetApiCredentials(credentials);
    }
}
