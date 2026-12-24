using System.Net;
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

    /// <remarks>
    /// Yoklama bir sure 2xx disi yaniti govdesine bakmadan "engel degil" sayiyordu; testler
    /// runner'da atlanmak yerine kirilmaya devam etti.
    /// </remarks>
    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task Engel_sayfasi_durum_kodundan_bagimsiz_taninir(HttpStatusCode status)
    {
        using var http = new HttpClient(new StubHandler(status, "<body><embed src='/not-support'/></body>"));

        Assert.NotNull(await RegionAccess.ProbeAsync(http));
    }

    [Fact]
    public async Task Baska_bir_hata_engel_sayilmaz()
    {
        using var http = new HttpClient(new StubHandler(HttpStatusCode.BadGateway, "<body>502</body>"));

        Assert.Null(await RegionAccess.ProbeAsync(http));
    }

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }
}
