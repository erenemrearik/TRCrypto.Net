using System.Net;
using CryptoExchange.Net.Objects.Errors;
using TRCrypto.Bitlo.Enums;
using Xunit;

namespace TRCrypto.Bitlo.UnitTests;

/// <summary>Piyasa verisi uclarinin istek kurulumunu ve yanit cozumlemesini dogrular.</summary>
/// <remarks>Fixture'lar 24 Aralik 2026'da canli API'den alinmistir.</remarks>
public class ExchangeDataTests
{
    private static readonly DateTime _start = DateTimeOffset.FromUnixTimeSeconds(1798095600).UtcDateTime;
    private static readonly DateTime _end = DateTimeOffset.FromUnixTimeSeconds(1798113600).UtcDateTime;

    [Fact]
    public async Task Pariteler_ve_varliklar_cozumlenir()
    {
        var (client, http) = StubHttp.FromFixture("config.json");

        var result = await client.SpotApi.ExchangeData.GetExchangeInfoAsync();

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("https://api4.bitlo.com/config", http.Uri!.AbsoluteUri);

        var symbol = result.Data.Symbols.Single(x => x.Name == "BTC-TRY");
        Assert.Equal("BTC", symbol.BaseAsset);
        Assert.Equal("TRY", symbol.QuoteAsset);
        Assert.Equal(1m, symbol.PriceStep);
        Assert.Equal(0, symbol.PriceDecimals);
        Assert.Equal(0.0000001m, symbol.QuantityStep);
        Assert.Equal(7, symbol.QuantityDecimals);
        Assert.Equal(0.0000003m, symbol.MinQuantity);
        Assert.Equal(0.99m, symbol.MinNotionalValue);
        Assert.True(symbol.IsTrading);

        // Liste kapali pariteleri de icerir.
        var closed = result.Data.Symbols.Single(x => x.Name == "LRC-TRY");
        Assert.False(closed.IsTrading);
        Assert.Equal("MARKET_DISABLED", closed.DisabledReason);

        Assert.Equal(AssetType.Fiat, result.Data.Assets.Single(x => x.Name == "TRY").Type);
        Assert.Equal(AssetType.Crypto, result.Data.Assets.Single(x => x.Name == "BTC").Type);
    }

    [Fact]
    public async Task Ticker_cozumlenir()
    {
        var (client, http) = StubHttp.FromFixture("ticker.json");

        var result = await client.SpotApi.ExchangeData.GetTickerAsync("BTC-TRY");

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("/market/market-ticker", http.Uri!.AbsolutePath);
        Assert.Contains("market=BTC-TRY", http.Parameters);
        Assert.Equal("BTC-TRY", result.Data.Symbol);
        Assert.Equal(2497447m, result.Data.LastPrice);
        Assert.Equal(2497447m, result.Data.BestAskPrice);
        Assert.Equal(2488748m, result.Data.BestBidPrice);
        Assert.Equal(2.66m, result.Data.ChangePercentage);
        Assert.True(result.Data.QuoteVolume > result.Data.Volume);
    }

    [Fact]
    public async Task Butun_tickerlar_cozumlenir()
    {
        var (client, http) = StubHttp.FromFixture("tickers.json");

        var result = await client.SpotApi.ExchangeData.GetTickersAsync();

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("/market/ticker/all", http.Uri!.AbsolutePath);
        Assert.Contains(result.Data, x => x.Symbol == "ETH-USDT" && x.LastPrice == 1569m);
    }

    [Fact]
    public async Task Emir_defteri_anahtar_sirasindan_bagimsiz_cozumlenir()
    {
        // Canli yanitta miktar ("1") fiyattan ("0") once gelir, belgede tersi. Siraya gore
        // okunursa fiyatla miktar yer degistirir.
        var (client, http) = StubHttp.FromFixture("orderbook.json");

        var result = await client.SpotApi.ExchangeData.GetOrderBookAsync("BTC-TRY");

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("/market/orderbook", http.Uri!.AbsolutePath);
        Assert.Equal(2488748m, result.Data.Bids[0].Price);
        Assert.Equal(0.1030111m, result.Data.Bids[0].Quantity);
        Assert.Equal(2497447m, result.Data.Asks[0].Price);
        Assert.Equal(100000020483177, result.Data.Sequence);
    }

    [Fact]
    public async Task Islemler_cozumlenir()
    {
        var (client, http) = StubHttp.FromFixture("trades.json");

        var result = await client.SpotApi.ExchangeData.GetTradesAsync("BTC-TRY");

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("/market/orderbook/fills", http.Uri!.AbsolutePath);
        Assert.Equal(12, result.Data.Length);

        var trade = result.Data[0];
        Assert.Equal(2497447m, trade.Price);
        Assert.Equal(0.000008m, trade.Quantity);
        Assert.Equal(19.979576m, trade.QuoteQuantity);
        Assert.Equal(OrderSide.Sell, trade.Side);
        Assert.Equal(new DateTime(2026, 12, 24, 12, 54, 58, 461, DateTimeKind.Utc), trade.Timestamp);
        Assert.Equal(DateTimeKind.Utc, trade.Timestamp.Kind);
    }

    [Fact]
    public async Task Mumlar_ayri_adresten_saniye_ile_istenir()
    {
        var (client, http) = StubHttp.FromFixture("klines.json");

        var result = await client.SpotApi.ExchangeData.GetKlinesAsync("btc-try", KlineInterval.OneHour, _start, _end);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("api3.bitlo.com", http.Uri!.Host);
        Assert.Equal("/api/v3/klines/history", http.Uri.AbsolutePath);
        Assert.Contains("symbol=BTC-TRY", http.Parameters);
        Assert.Contains("resolution=60", http.Parameters);
        Assert.Contains("from=1798095600", http.Parameters);
        Assert.Contains("to=1798113600", http.Parameters);

        Assert.Equal(6, result.Data.Length);
        Assert.Equal(_start, result.Data[0].OpenTime);
        Assert.Equal(DateTimeKind.Utc, result.Data[0].OpenTime.Kind);
        Assert.Equal(0.1046002m, result.Data[0].Volume);
        Assert.All(result.Data, x => Assert.InRange(x.OpenPrice, x.LowPrice, x.HighPrice));
    }

    [Fact]
    public async Task Mum_araligi_saat_basina_yuvarlanan_borsaya_ragmen_tam_gelir()
    {
        // Borsa iki siniri da saat basina ceker (D-61). Bitis oldugu gibi gonderilirse saatin
        // icindeki en yeni 15 dakikalik mumlar hata olmadan eksik kalir.
        var (client, http) = StubHttp.FromFixture("klines.json");

        var result = await client.SpotApi.ExchangeData.GetKlinesAsync(
            "BTC-TRY", KlineInterval.FifteenMinutes, _start.AddSeconds(1), _end.AddSeconds(-1));

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains("to=1798113600", http.Parameters);
        Assert.Equal(_start.AddHours(1), result.Data[0].OpenTime);
        Assert.Equal(_end.AddHours(-1), result.Data[^1].OpenTime);
    }

    [Fact]
    public async Task Yerel_saatle_verilen_aralik_ayni_mumlari_dondurur()
    {
        var (client, http) = StubHttp.FromFixture("klines.json");

        var result = await client.SpotApi.ExchangeData.GetKlinesAsync(
            "BTC-TRY", KlineInterval.OneHour, _start.ToLocalTime(), _end.ToLocalTime());

        Assert.Contains("from=1798095600", http.Parameters);
        Assert.Equal(6, result.Data!.Length);
    }

    [Theory]
    [InlineData(KlineInterval.FifteenMinutes, "15")]
    [InlineData(KlineInterval.FourHours, "240")]
    [InlineData(KlineInterval.OneDay, "1D")]
    [InlineData(KlineInterval.OneWeek, "1W")]
    public async Task Mum_araligi_borsanin_degerine_cevrilir(KlineInterval interval, string expected)
    {
        var (client, http) = StubHttp.FromFixture("klines.json");

        await client.SpotApi.ExchangeData.GetKlinesAsync("BTC-TRY", interval, _start, _end);

        Assert.Contains("resolution=" + expected, http.Parameters);
    }

    [Fact]
    public async Task Desteklenmeyen_aralik_ve_ters_zaman_aga_cikmadan_reddedilir()
    {
        // Borsa ikisine de hata vermez, "no_data" ile bos yanit verir.
        var (client, http) = StubHttp.FromFixture("klines-no-data.json");
        var data = client.SpotApi.ExchangeData;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => data.GetKlinesAsync("BTC-TRY", (KlineInterval)300, _start, _end));
        await Assert.ThrowsAsync<ArgumentException>(
            () => data.GetKlinesAsync("BTC-TRY", KlineInterval.OneHour, _end, _start));
        Assert.Null(http.Uri);
    }

    [Fact]
    public async Task Veri_olmayan_aralik_bos_liste_dondurur()
    {
        var (client, _) = StubHttp.FromFixture("klines-no-data.json");

        var result = await client.SpotApi.ExchangeData.GetKlinesAsync("BTC-TRY", KlineInterval.OneHour, _start, _end);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Empty(result.Data);
    }

    [Fact]
    public async Task Taninmayan_paritenin_mumu_bos_liste_sayilmaz()
    {
        // Borsa HTTP 200 ile durum alani null olan bir yanit verir.
        var (client, _) = StubHttp.FromFixture("klines-unknown.json");

        var result = await client.SpotApi.ExchangeData.GetKlinesAsync("YOK-TRY", KlineInterval.OneHour, _start, _end);

        Assert.False(result.Success);
        Assert.Equal(ErrorType.UnknownSymbol, result.Error!.ErrorType);
    }

    [Theory]
    [InlineData("""{"s":"error","t":null}""")]
    [InlineData("""{"s":"ok","t":[1798095600],"o":[1],"h":[1],"l":[1],"c":[],"v":[1]}""")]
    public async Task Bozuk_mum_yaniti_istisna_degil_hata_olur(string body)
    {
        var (client, _) = StubHttp.Create(body);

        var result = await client.SpotApi.ExchangeData.GetKlinesAsync("BTC-TRY", KlineInterval.OneHour, _start, _end);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Bos_govde_taninmayan_parite_olarak_bildirilir()
    {
        // Ticker ve emir defteri taninmayan pariteye HTTP 200 ile sifir baytlik govde dondurur.
        var (client, _) = StubHttp.Create(string.Empty);

        var ticker = await client.SpotApi.ExchangeData.GetTickerAsync("YOK-TRY");
        var book = await client.SpotApi.ExchangeData.GetOrderBookAsync("YOK-TRY");

        Assert.Equal(ErrorType.UnknownSymbol, ticker.Error!.ErrorType);
        Assert.Equal(ErrorType.UnknownSymbol, book.Error!.ErrorType);
    }

    [Fact]
    public async Task Parite_istemeyen_ucta_bos_govde_parite_hatasi_sayilmaz()
    {
        var (client, _) = StubHttp.Create(string.Empty);

        var result = await client.SpotApi.ExchangeData.GetTickersAsync();

        Assert.False(result.Success);
        Assert.NotEqual(ErrorType.UnknownSymbol, result.Error!.ErrorType);
    }

    [Fact]
    public async Task Kucuk_harfli_sembol_buyuk_harfe_cevrilir()
    {
        var (client, http) = StubHttp.FromFixture("ticker.json");

        await client.SpotApi.ExchangeData.GetTickerAsync("btc-try");

        Assert.Contains("market=BTC-TRY", http.Parameters);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Bos_sembol_reddedilir(string symbol)
    {
        var (client, http) = StubHttp.FromFixture("ticker.json");
        var data = client.SpotApi.ExchangeData;

        await Assert.ThrowsAsync<ArgumentException>(() => data.GetTickerAsync(symbol));
        await Assert.ThrowsAsync<ArgumentException>(() => data.GetOrderBookAsync(symbol));
        await Assert.ThrowsAsync<ArgumentException>(() => data.GetTradesAsync(symbol));
        await Assert.ThrowsAsync<ArgumentException>(
            () => data.GetKlinesAsync(symbol, KlineInterval.OneHour, _start, _end));
        Assert.Null(http.Uri);
    }

    [Fact]
    public async Task Sunucu_hatasi_bilinmeyen_parite_sayilmaz()
    {
        // Son islemler ucu taninmayan pariteye 500 verir; gercek bir ariza da aynidir.
        var (client, _) = StubHttp.Create(
            FixtureLoader.Load("error-server.json"), HttpStatusCode.InternalServerError);

        var result = await client.SpotApi.ExchangeData.GetTradesAsync("YOK-TRY");

        Assert.False(result.Success);
        Assert.Equal("500", result.Error!.ErrorCode);
        Assert.Equal(ErrorType.SystemError, result.Error.ErrorType);
        Assert.Contains("Internal Server Error", result.Error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    // Belgelenen bicim, ama kod 0 ve mesaj bos.
    [InlineData("error-code-zero.json")]
    // Guvenlik duvarinin HTML sayfasi.
    [InlineData(null)]
    public async Task Aciklamasiz_hata_durum_kodunu_bildirir(string? fixture)
    {
        var body = fixture == null ? "<!DOCTYPE html><html></html>" : FixtureLoader.Load(fixture);
        var (client, _) = StubHttp.Create(body, HttpStatusCode.Forbidden);

        var result = await client.SpotApi.ExchangeData.GetExchangeInfoAsync();

        Assert.False(result.Success);
        Assert.Equal("403", result.Error!.ErrorCode);
        Assert.Equal(ErrorType.Unauthorized, result.Error.ErrorType);
    }

    [Fact]
    public async Task Belgelenen_hata_kodu_ve_mesaji_korunur()
    {
        var (client, _) = StubHttp.Create("""{"code":123,"message":"aciklama"}""", HttpStatusCode.BadRequest);

        var result = await client.SpotApi.ExchangeData.GetExchangeInfoAsync();

        Assert.Equal("123", result.Error!.ErrorCode);
        Assert.Contains("aciklama", result.Error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Istemci_kendini_User_Agent_ile_tanitir()
    {
        var (client, http) = StubHttp.FromFixture("ticker.json");

        await client.SpotApi.ExchangeData.GetTickerAsync("BTC-TRY");

        Assert.StartsWith("TRCrypto.Bitlo/", http.UserAgent, StringComparison.Ordinal);
    }
}
