using System.Net;
using CryptoExchange.Net.Objects.Errors;
using TRCrypto.Paribu.Enums;
using Xunit;

namespace TRCrypto.Paribu.UnitTests;

/// <summary>
/// Piyasa verisi uclarinin istek kurulumunu ve yanit cozumlemesini dogrular.
/// </summary>
/// <remarks>Fixture'lar 24 Aralik 2026'da canli API'den alinmistir.</remarks>
public class ExchangeDataTests
{
    [Fact]
    public async Task Pariteler_yapilandirmadan_okunur()
    {
        var (client, http) = StubHttp.FromFixture("config-markets.json");

        var result = await client.SpotApi.ExchangeData.GetSymbolsAsync();

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("/initials/config", http.Uri!.AbsolutePath);
        Assert.Contains("scope=markets", http.Parameters);

        var symbol = result.Data.Single(x => x.Name == "btc_usdt");
        Assert.Equal("btc", symbol.BaseAsset);
        Assert.Equal("usdt", symbol.QuoteAsset);
        Assert.Equal(2, symbol.PriceDecimals);
        Assert.Equal(6, symbol.QuantityDecimals);
        Assert.Equal(0.01m, symbol.PriceStep);
        Assert.Equal(0.000001m, symbol.QuantityStep);
        Assert.True(symbol.IsTrading);
    }

    [Theory]
    // Hem durdurulmus hem kaldirilmis.
    [InlineData("agix_tl")]
    // Yalnizca kaldirilmis; durdurma nedeni gonderilmez.
    [InlineData("odos_tl")]
    public async Task Kaldirilmis_parite_islem_goruyor_sayilmaz(string name)
    {
        // Yapilandirma eski pariteleri de listeler. Ayiklanmazsa cagiran taraf ticker'i
        // olmayan bir pariteyi islem yapilabilir sanir.
        var (client, _) = StubHttp.FromFixture("config-markets.json");

        var result = await client.SpotApi.ExchangeData.GetSymbolsAsync();

        Assert.True(result.Success, result.Error?.ToString());
        Assert.False(result.Data.Single(x => x.Name == name).IsTrading);
    }

    [Fact]
    public async Task Ticker_cozumlenir()
    {
        var (client, http) = StubHttp.FromFixture("ticker.json");

        var result = await client.SpotApi.ExchangeData.GetTickersAsync("btc_tl");

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains("market=btc_tl", http.Parameters);

        var ticker = Assert.Single(result.Data);
        Assert.Equal(2449280m, ticker.OpenPrice);
        Assert.Equal(2420000m, ticker.LastPrice);
        Assert.Equal(53.303096m, ticker.Volume);
        Assert.Equal(128825120m, ticker.QuoteVolume);
        Assert.Equal(-1.19m, ticker.ChangePercentage);
    }

    [Fact]
    public async Task Buyuk_harfli_sembol_kucuk_harfe_cevrilir()
    {
        // Emir defteri BTC_TL'yi kabul eder, ticker ayni sembol icin 500 dondurur.
        var (client, http) = StubHttp.FromFixture("ticker.json");

        await client.SpotApi.ExchangeData.GetTickersAsync("BTC_TL");

        Assert.Contains("market=btc_tl", http.Parameters);
    }

    [Fact]
    public async Task Emir_defteri_cozumlenir()
    {
        var (client, http) = StubHttp.FromFixture("orderbook.json");

        var result = await client.SpotApi.ExchangeData.GetOrderBookAsync("btc_tl", 3);

        Assert.True(result.Success, result.Error?.ToString());
        Assert.Contains("limit=3", http.Parameters);
        Assert.Equal(2416496m, result.Data.Bids[0].Price);
        Assert.Equal(0.052698m, result.Data.Bids[0].Quantity);
        Assert.Equal(2419610m, result.Data.Asks[0].Price);
        Assert.Equal(95306266, result.Data.Sequence);

        // Damga saniyedir; milisaniye sanilirsa 1970'e duser.
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1798071380).UtcDateTime, result.Data.Timestamp);
    }

    [Fact]
    public async Task Bos_govde_basari_sayilmaz()
    {
        // Borsa taninmayan parite icin HTTP 200 ve null dondurur. Hataya cevrilmezse
        // cagiran taraf basarili bir sonucun icinde null veriyle karsilasir.
        var (client, _) = StubHttp.Create("null");

        var result = await client.SpotApi.ExchangeData.GetOrderBookAsync("yok_tl");

        Assert.False(result.Success);
        Assert.Equal(ErrorType.UnknownSymbol, result.Error!.ErrorType);
    }

    [Fact]
    public async Task Islemler_cozumlenir()
    {
        var (client, http) = StubHttp.FromFixture("trades.json");

        var result = await client.SpotApi.ExchangeData.GetTradesAsync("btc_tl");

        Assert.True(result.Success, result.Error?.ToString());

        // limit bu ucta zorunludur; belirtilmese de gonderilmelidir.
        Assert.Contains("limit=20", http.Parameters);

        var trade = result.Data[0];
        Assert.Equal(2419474m, trade.Price);
        Assert.Equal(0.118231m, trade.Quantity);
        Assert.Equal(OrderSide.Buy, trade.Side);
        Assert.Equal(OrderSide.Sell, result.Data[1].Side);

        // Nanosaniye hassasiyeti .NET'in 100 ns adimina indirgenir.
        Assert.Equal(DateTimeKind.Utc, trade.Timestamp.Kind);
        Assert.Equal(new DateTime(2026, 12, 24, 0, 15, 42, DateTimeKind.Utc).AddTicks(5066583), trade.Timestamp);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Emir_defteri_siniri_disindaki_deger_reddedilir(int limit)
    {
        // Borsa hata vermez: 101'i 100'e keser, sifiri 20 sayar.
        var (client, http) = StubHttp.FromFixture("orderbook.json");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => client.SpotApi.ExchangeData.GetOrderBookAsync("btc_tl", limit));
        Assert.Null(http.Uri);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Islem_siniri_disindaki_deger_reddedilir(int limit)
    {
        var (client, http) = StubHttp.FromFixture("trades.json");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => client.SpotApi.ExchangeData.GetTradesAsync("btc_tl", limit));
        Assert.Null(http.Uri);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Bos_sembol_reddedilir(string symbol)
    {
        var (client, _) = StubHttp.FromFixture("orderbook.json");
        var data = client.SpotApi.ExchangeData;

        await Assert.ThrowsAsync<ArgumentException>(() => data.GetOrderBookAsync(symbol));
        await Assert.ThrowsAsync<ArgumentException>(() => data.GetTradesAsync(symbol));
        await Assert.ThrowsAsync<ArgumentException>(() => data.GetTickersAsync(symbol));
    }

    [Fact]
    public async Task Hata_kodu_ve_mesaji_korunur()
    {
        var (client, _) = StubHttp.Create(FixtureLoader.Load("error.json"), HttpStatusCode.BadRequest);

        var result = await client.SpotApi.ExchangeData.GetTradesAsync("btc_tl");

        Assert.False(result.Success);
        Assert.Equal("4001", result.Error!.ErrorCode);
        Assert.Equal(ErrorType.InvalidParameter, result.Error.ErrorType);
        Assert.Contains("positive integer", result.Error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Istemci_kendini_User_Agent_ile_tanitir()
    {
        // /initials/config, User-Agent'siz istegi bos govdeli 403 ile reddeder. Diger uclar
        // kabul ettigi icin eksiklik yalnizca parite listesinde gorunur.
        var (client, http) = StubHttp.FromFixture("config-markets.json");

        await client.SpotApi.ExchangeData.GetSymbolsAsync();

        Assert.StartsWith("TRCrypto.Paribu/", http.UserAgent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Bos_govdeli_hata_durum_kodunu_bildirir()
    {
        // "Gecersiz JSON" demek gercek nedeni (403) gizler.
        var (client, _) = StubHttp.Create(string.Empty, HttpStatusCode.Forbidden);

        var result = await client.SpotApi.ExchangeData.GetSymbolsAsync();

        Assert.False(result.Success);
        Assert.Equal("403", result.Error!.ErrorCode);
    }

    [Fact]
    public async Task Mesaji_nesne_olan_hata_istisna_firlatmaz()
    {
        // Tanimsiz yollar message alanini metin yerine nesne olarak dondurur.
        var (client, _) = StubHttp.Create(FixtureLoader.Load("not-found.json"), HttpStatusCode.NotFound);

        var result = await client.SpotApi.ExchangeData.GetTickersAsync();

        Assert.False(result.Success);
        Assert.IsType<CryptoExchange.Net.Objects.ServerError>(result.Error);
    }
}
