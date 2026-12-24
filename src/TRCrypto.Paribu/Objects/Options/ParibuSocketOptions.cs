using CryptoExchange.Net.Objects.Options;

namespace TRCrypto.Paribu.Objects.Options;

/// <summary><see cref="Clients.ParibuSocketClient"/> icin secenekler.</summary>
public class ParibuSocketOptions : SocketExchangeOptions<ParibuEnvironment, ParibuCredentials>
{
    /// <summary>Yeni istemciler icin varsayilan secenekler.</summary>
    internal static ParibuSocketOptions Default { get; set; } = new()
    {
        Environment = ParibuEnvironment.Live,

        // Kutuphanenin varsayilani aciktir ve Debug gunlugune anahtari, imzayi ve dinleme
        // tokenini yazar. Sorun ararken kullanici acikca acabilir.
        LogSensitiveData = false,

        // Borsa adres basina en fazla 8 acik baglantiya, baglanti basina 128 kanala izin
        // verir. Dusuk bir deger, cok pariteli bir uygulamada baglanti hakkini tuketir.
        SocketSubscriptionsCombineTarget = 50
    };

    /// <summary>Yeni bir secenek nesnesi olusturur.</summary>
    public ParibuSocketOptions()
    {
        Default?.Set(this);
    }

    /// <summary>Spot API secenekleri.</summary>
    public SocketApiOptions SpotOptions { get; private set; } = new();


    internal ParibuSocketOptions Set(ParibuSocketOptions targetOptions)
    {
        targetOptions = base.Set(targetOptions);
        targetOptions.SpotOptions = SpotOptions.Set(targetOptions.SpotOptions);
        return targetOptions;
    }
}
