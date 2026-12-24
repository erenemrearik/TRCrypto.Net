using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TRCrypto.Paribu.Clients;
using TRCrypto.Paribu.Interfaces.Clients;
using TRCrypto.Paribu.Objects.Options;

namespace TRCrypto.Paribu;

/// <summary>Paribu istemcilerini bagimlilik enjeksiyonuna kaydeder.</summary>
public static class ParibuServiceCollectionExtensions
{
    /// <summary><see cref="IParibuRestClient"/> ve <see cref="IParibuSocketClient"/> kaydini yapar.</summary>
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
        {
            options.Rest.ApiCredentials ??= options.ApiCredentials;
            options.Socket.ApiCredentials ??= options.ApiCredentials;
        }

        options.Rest.Environment ??= ParibuEnvironment.Live;
        options.Socket.Environment ??= ParibuEnvironment.Live;

        services.Configure<ParibuRestOptions>(o => options.Rest.Set(o));
        services.Configure<ParibuSocketOptions>(o => options.Socket.Set(o));

        services.AddHttpClient<IParibuRestClient, ParibuRestClient>(httpClient =>
        {
            httpClient.Timeout = options.Rest.RequestTimeout;
        });

        // Tek ornek: istemciyi cogaltmak, adres basina 8 olan baglanti hakkini tuketir.
        services.AddSingleton<IParibuSocketClient>(provider => new ParibuSocketClient(
            provider.GetRequiredService<IOptions<ParibuSocketOptions>>(),
            provider.GetService<ILoggerFactory>()));

        return services;
    }
}
