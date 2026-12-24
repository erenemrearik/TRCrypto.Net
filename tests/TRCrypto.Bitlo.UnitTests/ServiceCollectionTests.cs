using Microsoft.Extensions.DependencyInjection;
using TRCrypto.Bitlo.Interfaces.Clients;
using Xunit;

namespace TRCrypto.Bitlo.UnitTests;

/// <summary>Bagimlilik enjeksiyonu kaydini dogrular.</summary>
public class ServiceCollectionTests
{
    [Fact]
    public void Istemci_anahtarsiz_cozumlenir()
    {
        using var provider = new ServiceCollection().AddTRCryptoBitlo().BuildServiceProvider();

        Assert.False(provider.GetRequiredService<IBitloRestClient>().SpotApi.Authenticated);
        Assert.Same(
            provider.GetRequiredService<IBitloSocketClient>(), provider.GetRequiredService<IBitloSocketClient>());
    }

    [Fact]
    public void Kimlik_bilgisi_istemciye_aktarilir()
    {
        using var provider = new ServiceCollection()
            .AddTRCryptoBitlo(o => o.ApiCredentials = new BitloCredentials("anahtar", "gizli"))
            .BuildServiceProvider();

        Assert.True(provider.GetRequiredService<IBitloRestClient>().SpotApi.Authenticated);
    }
}
