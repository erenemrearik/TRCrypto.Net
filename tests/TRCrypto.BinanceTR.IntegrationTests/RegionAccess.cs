namespace TRCrypto.BinanceTR.IntegrationTests;

/// <summary>
/// Binance TR'nin bu makineden gelen istekleri bolge nedeniyle engelleyip engellemedigini
/// bir kez yoklar.
/// </summary>
/// <remarks>
/// <para>
/// Binance TR, Turkiye disindan gelen isteklere JSON yerine <c>/not-support</c> sayfasina
/// yonlendiren bir HTML govdesi dondurur. GitHub'in barindirdigi runner'lar yurt disinda
/// oldugu icin haftalik canli is 21 Eylul 2026'dan itibaren her hafta bu yuzden kirmizi
/// kaldi ve on hafta boyunca kimse fark etmedi: hep kirmizi olan bir isin kirmizisina
/// bakilmaz. Boylece BtcTurk ya da Binance TR'de gercek bir degisiklik olsa da gorulmezdi.
/// </para>
/// <para>
/// Bu sinif yalnizca o belirli sayfayi taniyip testi <b>gerekcesiyle atlatir</b>. Baska
/// her hata (zaman asimi, 5xx, farkli bir govde) testi eskisi gibi kirar; yoklama dar
/// tutuldu ki gercek bir kirilma "engel" sanilip sessizce atlanmasin.
/// </para>
/// </remarks>
internal static class RegionAccess
{
    private const string ProbeUrl = "https://www.binance.tr/open/v1/common/time";
    private const string BlockMarker = "/not-support";

    private static readonly Lazy<Task<string?>> _probe = new(ProbeOnceAsync);

    /// <summary>
    /// Bolge engeli varsa atlama nedeni, yoksa <c>null</c>.
    /// </summary>
    public static Task<string?> SkipReasonAsync() => _probe.Value;

    private static async Task<string?> ProbeOnceAsync()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        return await ProbeAsync(http).ConfigureAwait(false);
    }

    internal static async Task<string?> ProbeAsync(HttpClient http)
    {
        try
        {
            // GetStringAsync 2xx disi yanitta govdeyi vermeden istisna firlatir; engel
            // sayfasi boyle bir kodla gelirse taninmazdi.
            using var response = await http.GetAsync(ProbeUrl).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            return IsBlockPage(body)
                ? "Binance TR bu bolgeden gelen istekleri engelliyor (/not-support sayfasi dondu). " +
                  "Bu testler Turkiye'den calistirilmalidir; ayrinti docs/DURUM.md."
                : null;
        }
        catch (HttpRequestException)
        {
            // Engel degil; testin kendisi ayni hatayi alip anlamli bir mesajla kirilsin.
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>Govde bolge engeli sayfasi mi?</summary>
    internal static bool IsBlockPage(string body) =>
        body.TrimStart().StartsWith('<') && body.Contains(BlockMarker, StringComparison.Ordinal);
}
