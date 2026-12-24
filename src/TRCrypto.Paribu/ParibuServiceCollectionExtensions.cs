using Microsoft.Extensions.DependencyInjection;
using TRCrypto.Paribu.Clients;
using TRCrypto.Paribu.Interfaces.Clients;
using TRCrypto.Paribu.Objects.Options;

namespace TRCrypto.Paribu;

/// <summary>Paribu istemcilerini bagimlilik enjeksiyonuna kaydeder.</summary>
public static class ParibuServiceCollectionExtensions
{
    /// <summary><see cref="IParibuRestClient"/> kaydini yapar.</summary>
    /// <param name="services">Servis koleksiyonu.</param>
    /// <param name="optionsDelegate">Secenek yapilandirma temsilcisi.</param>
    /// <returns>Zincirleme icin servis koleksiyonu.</returns>
    public static IServiceCollection AddTRCryptoParibu(
        this IServiceCollection services,
        Action<ParibuOptions>? optionsDelegate = null)
    {
        var options = new ParibuOptions();
        optionsDelegate?.Invoke(options);

        if (options.ApiCredentials != null)
            options.Rest.ApiCredentials ??= options.ApiCredentials;

        options.Rest.Environment ??= ParibuEnvironment.Live;

        services.Configure<ParibuRestOptions>(o => options.Rest.Set(o));

        services.AddHttpClient<IParibuRestClient, ParibuRestClient>(httpClient =>
        {
            httpClient.Timeout = options.Rest.RequestTimeout;
        });

        return services;
    }
}
