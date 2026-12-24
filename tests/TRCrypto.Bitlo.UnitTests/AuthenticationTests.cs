using Xunit;

namespace TRCrypto.Bitlo.UnitTests;

/// <summary>Imza semasini sabitler. Sema belgeden alindi, canli denenmedi.</summary>
public class AuthenticationTests
{
    // Sahte degerler; hicbir hesaba ait degildir.
    private const string TestKey = "FAKE-KEY-FAKE-KEY";
    private const string TestSecret = "FAKE-SECRET-FAKE-SECRET";

    [Fact]
    public void Imza_anahtar_ve_nonce_ile_onaltilik_uretilir()
    {
        var provider = new BitloAuthenticationProvider(new BitloCredentials(TestKey, TestSecret));

        // Beklenen deger kutuphane disinda, Python hmac ile hesaplandi.
        Assert.Equal("161013c071d4501414e494c647b681280ec332691f5a195f20de6255dc036c57", provider.CreateSignature("1707070000000"));
    }

    [Fact]
    public void Kimlik_bilgisi_gosterimi_ham_deger_icermez()
    {
        var text = new BitloCredentials(TestKey, TestSecret).ToString();

        Assert.DoesNotContain(TestKey, text, StringComparison.Ordinal);
        Assert.DoesNotContain(TestSecret, text, StringComparison.Ordinal);
    }

    [Fact]
    public void Kimlik_bilgisi_kopyalanir()
    {
        var copy = (BitloCredentials)new BitloCredentials(TestKey, TestSecret).Copy();

        Assert.Equal(TestKey, copy.Key);
        Assert.Equal(TestSecret, copy.Secret);
    }
}
