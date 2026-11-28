using Xunit;

namespace TRCrypto.BinanceTR.IntegrationTests;

/// <summary>
/// Bolge engeli taniyicisinin dar kaldigini sabitler. Aga cikmaz.
/// </summary>
/// <remarks>
/// Taniyici genis olursa gercek bir kirilma "engel" sanilip sessizce atlanir; bu, canli
/// isin varlik nedenini ortadan kaldirir. Ilk ornek haftalik isin 19 Ekim 2026 kaydindan
/// alinan gercek govdedir.
/// </remarks>
public class RegionAccessTests
{
    [Theory]
    [InlineData("<body><embed src='/not-support' type='text/html' style='width:100%;height:100vh;'/></body>", true)]
    [InlineData("  <html><body><embed src='/not-support'/></body></html>", true)]
    [InlineData("{\"code\":0,\"msg\":\"Success\",\"data\":1764370000000}", false)]
    [InlineData("<html><body>502 Bad Gateway</body></html>", false)]
    [InlineData("{\"code\":-1,\"msg\":\"/not-support\"}", false)]
    public void Yalnizca_engel_sayfasi_taninir(string body, bool expected)
    {
        Assert.Equal(expected, RegionAccess.IsBlockPage(body));
    }
}
