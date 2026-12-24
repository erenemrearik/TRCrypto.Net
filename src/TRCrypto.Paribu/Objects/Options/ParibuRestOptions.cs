using CryptoExchange.Net.Objects.Options;

namespace TRCrypto.Paribu.Objects.Options;

/// <summary><see cref="Clients.ParibuRestClient"/> icin secenekler.</summary>
public class ParibuRestOptions : RestExchangeOptions<ParibuEnvironment, ParibuCredentials>
{
    /// <summary>Yeni istemciler icin varsayilan secenekler.</summary>
    internal static ParibuRestOptions Default { get; set; } = new()
    {
        Environment = ParibuEnvironment.Live,

        // Kutuphanenin varsayilani aciktir ve Debug gunlugune anahtari, imzayi ve dinleme
        // tokenini yazar. Sorun ararken kullanici acikca acabilir.
        LogSensitiveData = false
    };

    /// <summary>Yeni bir secenek nesnesi olusturur.</summary>
    public ParibuRestOptions()
    {
        Default?.Set(this);
    }

    /// <summary>Spot API secenekleri.</summary>
    public RestApiOptions SpotOptions { get; private set; } = new();

    internal ParibuRestOptions Set(ParibuRestOptions targetOptions)
    {
        targetOptions = base.Set(targetOptions);
        targetOptions.SpotOptions = SpotOptions.Set(targetOptions.SpotOptions);
        return targetOptions;
    }
}
