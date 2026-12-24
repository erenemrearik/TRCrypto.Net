using CryptoExchange.Net.Objects.Options;

namespace TRCrypto.Bitlo.Objects.Options;

/// <summary><see cref="Clients.BitloRestClient"/> icin secenekler.</summary>
public class BitloRestOptions : RestExchangeOptions<BitloEnvironment, BitloCredentials>
{
    /// <summary>Yeni istemciler icin varsayilan secenekler.</summary>
    internal static BitloRestOptions Default { get; set; } = new()
    {
        Environment = BitloEnvironment.Live,

        // Kutuphanenin varsayilani aciktir ve Debug gunlugune anahtari, imzayi ve dinleme
        // tokenini yazar. Sorun ararken kullanici acikca acabilir.
        LogSensitiveData = false
    };

    /// <summary>Yeni bir secenek nesnesi olusturur.</summary>
    public BitloRestOptions()
    {
        Default?.Set(this);
    }

    /// <summary>Spot API secenekleri.</summary>
    public RestApiOptions SpotOptions { get; private set; } = new();

    internal BitloRestOptions Set(BitloRestOptions targetOptions)
    {
        targetOptions = base.Set(targetOptions);
        targetOptions.SpotOptions = SpotOptions.Set(targetOptions.SpotOptions);
        return targetOptions;
    }
}
