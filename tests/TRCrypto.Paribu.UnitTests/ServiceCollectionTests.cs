using Microsoft.Extensions.DependencyInjection;
using TRCrypto.Paribu.Interfaces.Clients;
using Xunit;

namespace TRCrypto.Paribu.UnitTests;

/// <summary>Bagimlilik enjeksiyonu kaydini dogrular.</summary>
public class ServiceCollectionTests
{
    [Fact]
    public void Istemci_anahtarsiz_cozumlenir()
    {
        using var provider = new ServiceCollection().AddTRCryptoParibu().BuildServiceProvider();

        Assert.False(provider.GetRequiredService<IParibuRestClient>().SpotApi.Authenticated);
    }

    [Fact]
    public void Kimlik_bilgisi_istemciye_aktarilir()
    {
        using var provider = new ServiceCollection()
            .AddTRCryptoParibu(o => o.ApiCredentials = new ParibuCredentials("anahtar", "gizli"))
            .BuildServiceProvider();

        Assert.True(provider.GetRequiredService<IParibuRestClient>().SpotApi.Authenticated);
    }

    [Fact]
    public void Akis_istemcisi_tekil_paylasilir()
    {
        // Borsa adres basina 8 baglantiya izin verir; istemciyi cogaltmak bu hakki tuketir.
        using var provider = new ServiceCollection().AddTRCryptoParibu().BuildServiceProvider();

        Assert.Same(
            provider.GetRequiredService<IParibuSocketClient>(),
            provider.GetRequiredService<IParibuSocketClient>());
    }
}
