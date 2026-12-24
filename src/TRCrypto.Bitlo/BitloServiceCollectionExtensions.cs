using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TRCrypto.Bitlo.Clients;
using TRCrypto.Bitlo.Interfaces.Clients;
using TRCrypto.Bitlo.Objects.Options;

namespace TRCrypto.Bitlo;

/// <summary>Bitlo istemcilerini bagimlilik enjeksiyonuna kaydeder.</summary>
public static class BitloServiceCollectionExtensions
{
    /// <summary><see cref="IBitloRestClient"/> ve <see cref="IBitloSocketClient"/> kaydini yapar.</summary>
    /// <param name="services">Servis koleksiyonu.</param>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    /// <returns>Zincirleme icin servis koleksiyonu.</returns>
    public static IServiceCollection AddTRCryptoBitlo(
        this IServiceCollection services,
        Action<BitloOptions>? optionsDelegate = null)
    {
        var options = new BitloOptions();
        optionsDelegate?.Invoke(options);

        options.Rest.ApiCredentials ??= options.ApiCredentials;
        options.Socket.ApiCredentials ??= options.ApiCredentials;
        options.Rest.Environment ??= BitloEnvironment.Live;
        options.Socket.Environment ??= BitloEnvironment.Live;

        services.Configure<BitloRestOptions>(o => options.Rest.Set(o));
        services.Configure<BitloSocketOptions>(o => options.Socket.Set(o));

        services.AddHttpClient<IBitloRestClient, BitloRestClient>(httpClient =>
        {
            httpClient.Timeout = options.Rest.RequestTimeout;
        });

        // Tek ornek: istemci baglantilarini paylastirir, her cozumlemede yenisi acilmamalidir.
        services.AddSingleton<IBitloSocketClient>(provider => new BitloSocketClient(
            provider.GetRequiredService<IOptions<BitloSocketOptions>>(),
            provider.GetService<ILoggerFactory>()));

        return services;
    }
}
