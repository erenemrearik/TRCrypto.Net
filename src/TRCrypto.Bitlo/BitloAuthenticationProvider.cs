using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CryptoExchange.Net.Clients;

namespace TRCrypto.Bitlo;

/// <summary>Bitlo istek imzalama saglayicisi.</summary>
/// <remarks>
/// <para>
/// Imzalanan deger yalnizca <c>anahtar + nonce</c> birlesimidir; yol, sorgu ve <b>govde imzaya
/// girmez</b>. Nonce milisaniye cinsinden zaman damgasidir ve borsa saatinden en fazla iki
/// dakika sapabilir. Imza kucuk harfli onaltilik yazilir.
/// </para>
/// <para>
/// Sema resmi dokumantasyondan alinmistir; <b>gercek bir hesapta denenmedi</b> ve hicbir
/// private uc bu surumde sunulmaz.
/// </para>
/// </remarks>
public class BitloAuthenticationProvider : AuthenticationProvider<BitloCredentials, HMACCredential>
{
    /// <summary>API anahtarinin gonderildigi baslik.</summary>
    internal const string KeyHeader = "x-pubkey";

    /// <summary>Imzanin gonderildigi baslik.</summary>
    internal const string SignatureHeader = "x-signature";

    /// <summary>Nonce degerinin gonderildigi baslik.</summary>
    internal const string NonceHeader = "x-nonce";

    private readonly byte[] _secretBytes;

    /// <summary>Yeni bir imzalama saglayicisi olusturur.</summary>
    /// <param name="credentials">Kullanilacak kimlik bilgileri.</param>
    public BitloAuthenticationProvider(BitloCredentials credentials)
        : base(credentials, credentials)
    {
        _secretBytes = Encoding.UTF8.GetBytes(Credential.Secret);
    }

    /// <summary>Verilen nonce icin kucuk harfli onaltilik HMAC-SHA256 imzasi uretir.</summary>
    internal string CreateSignature(string nonce)
    {
        using var hmac = new HMACSHA256(_secretBytes);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(Credential.Key + nonce));

        var builder = new StringBuilder(hash.Length * 2);
        foreach (var value in hash)
            builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));

        return builder.ToString();
    }

    /// <inheritdoc />
    public override void ProcessRequest(RestApiClient apiClient, RestRequestConfiguration requestConfig)
    {
        if (!requestConfig.RequestDefinition.Authenticated)
            return;

        var nonce = DateTimeConverter
            .ConvertToMilliseconds(GetTimestamp(apiClient))!
            .Value
            .ToString(CultureInfo.InvariantCulture);

        requestConfig.Headers ??= new Dictionary<string, string>();
        requestConfig.Headers[KeyHeader] = Credential.Key;
        requestConfig.Headers[NonceHeader] = nonce;
        requestConfig.Headers[SignatureHeader] = CreateSignature(nonce);
    }
}
