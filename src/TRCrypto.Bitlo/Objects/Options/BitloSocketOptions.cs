using CryptoExchange.Net.Objects.Options;

namespace TRCrypto.Bitlo.Objects.Options;

/// <summary><see cref="Clients.BitloSocketClient"/> icin secenekler.</summary>
public class BitloSocketOptions : SocketExchangeOptions<BitloEnvironment, BitloCredentials>
{
    /// <summary>Yeni istemciler icin varsayilan secenekler.</summary>
    internal static BitloSocketOptions Default { get; set; } = new()
    {
        Environment = BitloEnvironment.Live,

        // Kutuphanenin varsayilani aciktir ve Debug gunlugune kimlik bilgisi yazabilir.
        LogSensitiveData = false,

        // Sakin bir paritede dakikalarca mesaj gelmemesi olagandir ve borsa canlilik mesaji
        // gondermez. Sessizligi kopma saymak surekli yeniden baglanmaya yol acardi; kopmayi
        // WebSocket ping yaniti ele verir.
        SocketNoDataTimeout = TimeSpan.Zero,

        SocketSubscriptionsCombineTarget = 20
    };

    /// <summary>Yeni bir secenek nesnesi olusturur.</summary>
    public BitloSocketOptions()
    {
        Default?.Set(this);
    }

    /// <summary>Spot API secenekleri.</summary>
    public SocketApiOptions SpotOptions { get; private set; } = new();

    internal BitloSocketOptions Set(BitloSocketOptions targetOptions)
    {
        targetOptions = base.Set(targetOptions);
        targetOptions.SpotOptions = SpotOptions.Set(targetOptions.SpotOptions);
        return targetOptions;
    }
}
