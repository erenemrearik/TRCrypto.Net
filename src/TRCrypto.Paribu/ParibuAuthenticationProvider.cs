using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CryptoExchange.Net.Clients;

namespace TRCrypto.Paribu;

/// <summary>
/// Paribu istek imzalama saglayicisi.
/// </summary>
/// <remarks>
/// <para>
/// Imzalanan deger <c>zaman damgasi + sorgu + govde</c> birlesimidir ve ayirici yoktur;
/// sorgu bastaki soru isareti olmadan girer. <b>Yol imzaya dahil degildir.</b> Sonuc
/// Base64 kodlanir.
/// </para>
/// <para>
/// Sema resmi dokumantasyondan alinmistir; <b>gercek bir hesapta denenmedi</b> ve hicbir
/// private uc bu surumde sunulmaz.
/// </para>
/// </remarks>
public class ParibuAuthenticationProvider : AuthenticationProvider<ParibuCredentials, HMACCredential>
{
    /// <summary>API anahtarinin gonderildigi baslik. <c>Bearer</c> oneki yoktur.</summary>
    internal const string KeyHeader = "Authorization";

    /// <summary>Imzanin gonderildigi baslik.</summary>
    internal const string SignatureHeader = "X-Signature";

    /// <summary>Milisaniye cinsinden zaman damgasinin gonderildigi baslik.</summary>
    internal const string TimestampHeader = "X-Timestamp";

    private readonly byte[] _secretBytes;

    /// <summary>Yeni bir imzalama saglayicisi olusturur.</summary>
    /// <param name="credentials">Kullanilacak kimlik bilgileri.</param>
    public ParibuAuthenticationProvider(ParibuCredentials credentials)
        : base(credentials, credentials)
    {
        _secretBytes = Encoding.UTF8.GetBytes(Credential.Secret);
    }

    /// <summary>Verilen yuk icin Base64 kodlu HMAC-SHA256 imzasi uretir.</summary>
    internal string CreateSignature(string payload)
    {
        using var hmac = new HMACSHA256(_secretBytes);
        return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));
    }

    /// <inheritdoc />
    public override void ProcessRequest(RestApiClient apiClient, RestRequestConfiguration requestConfig)
    {
        if (!requestConfig.RequestDefinition.Authenticated)
            return;

        // Govde imzaya gonderildigi baytlarla birebir girmelidir. Govdeli bir uc henuz yok;
        // eklendiginde bu esitlik testle sabitlenmeden imzasiz govde gondermek yerine durulur.
        if (requestConfig.BodyParameters is { Count: > 0 })
            throw new NotSupportedException("Govdeli isteklerin imzalanmasi henuz desteklenmiyor.");

        var timestamp = DateTimeConverter
            .ConvertToMilliseconds(GetTimestamp(apiClient))!
            .Value
            .ToString(CultureInfo.InvariantCulture);

        var query = requestConfig.QueryParameters is { Count: > 0 }
            ? requestConfig.QueryParameters.CreateParamString(true, requestConfig.ArraySerialization)
            : string.Empty;

        requestConfig.Headers ??= new Dictionary<string, string>();
        requestConfig.Headers[KeyHeader] = Credential.Key;
        requestConfig.Headers[SignatureHeader] = CreateSignature(timestamp + query);
        requestConfig.Headers[TimestampHeader] = timestamp;
    }
}
