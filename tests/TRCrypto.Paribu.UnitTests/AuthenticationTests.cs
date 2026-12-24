using Xunit;

namespace TRCrypto.Paribu.UnitTests;

/// <summary>Imza semasini sabitler. Sema belgeden alindi, canli denenmedi.</summary>
public class AuthenticationTests
{
    // Sahte degerler; hicbir hesaba ait degildir.
    private const string TestKey = "test-access-key";
    private const string TestSecret = "test-access-secret";

    [Fact]
    public void Imza_ham_secret_ve_base64_ile_uretilir()
    {
        var provider = new ParibuAuthenticationProvider(new ParibuCredentials(TestKey, TestSecret));

        // Beklenen deger kutuphane disinda, Python hmac ile hesaplandi.
        Assert.Equal("AsBI4lcgzU600zvxSYgVhkT8eQ4jd0tBDTfwdqGdkHU=", provider.CreateSignature("1776699340943market=btc_tl"));
    }

    [Fact]
    public void Kimlik_bilgisi_gosterimi_ham_deger_icermez()
    {
        var text = new ParibuCredentials(TestKey, TestSecret).ToString();

        Assert.DoesNotContain(TestKey, text, StringComparison.Ordinal);
        Assert.DoesNotContain(TestSecret, text, StringComparison.Ordinal);
    }

    [Fact]
    public void Kimlik_bilgisi_kopyalanir()
    {
        var copy = (ParibuCredentials)new ParibuCredentials(TestKey, TestSecret).Copy();

        Assert.Equal(TestKey, copy.Key);
        Assert.Equal(TestSecret, copy.Secret);
    }
}
