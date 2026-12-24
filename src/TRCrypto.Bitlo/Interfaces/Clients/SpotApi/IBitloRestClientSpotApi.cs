namespace TRCrypto.Bitlo.Interfaces.Clients.SpotApi;

/// <summary>
/// Bitlo spot REST API'si.
/// </summary>
/// <remarks>
/// Bu surum yalnizca herkese acik piyasa verisi sunar. Imzalama yazilmistir ancak hesap ve
/// emir uclari, canli bir hesaba karsi dogrulanmadan eklenmeyecektir.
/// </remarks>
public interface IBitloRestClientSpotApi : IRestApiClient<BitloCredentials>, IDisposable
{
    /// <summary>Piyasa verisi uclari.</summary>
    IBitloRestClientSpotApiExchangeData ExchangeData { get; }

    /// <summary>Borsadan bagimsiz (shared) yuzey.</summary>
    IBitloRestClientSpotApiShared SharedClient { get; }

    /// <summary>Borsadan bagimsiz yuzeyin ince taneli (V2) gorunumu.</summary>
    /// <remarks>
    /// <see cref="SharedClient"/> ile ayni nesnedir. Yeni kod icin tercih edilir: her islem
    /// ayri bir arayuzdur ve yalnizca ihtiyac duyulan yetenege baglanilabilir.
    /// </remarks>
    IBitloRestClientSpotSharedApi SharedApi { get; }
}
