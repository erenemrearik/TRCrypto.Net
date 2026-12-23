using CryptoExchange.Net.SharedApis;
using TRCrypto.BinanceTR.Clients;
using Xunit;
using Xunit.Abstractions;

namespace TRCrypto.BinanceTR.IntegrationTests;

/// <summary>
/// Hesap ve emir okuma uclarini kutuphanenin kendi istemcisiyle canli hesapta dogrular.
/// </summary>
/// <remarks>
/// <see cref="AuthenticationProbeTests"/> imzayi elle uretir ve kutuphanenin imzalama kodunu
/// calistirmaz; semanin dogru olmasi kutuphanenin onu dogru uyguladigini kanitlamaz. Bu
/// testler salt okunurdur, emir gondermez ve iptal etmez. Ciktida yalnizca adetler yer
/// alir; bakiye, fiyat ve emir kimligi yazilmaz.
/// </remarks>
public class PrivateReadTests
{
    private readonly ITestOutputHelper _output;

    public PrivateReadTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [SkippableFact]
    public async Task Hesap_kutuphane_uzerinden_okunur()
    {
        using var client = await CreateClientAsync();

        var account = await client.SpotApi.Account.GetAccountAsync();
        Assert.True(account.Success, account.Error?.ToString());

        _output.WriteLine($"Varlik: {account.Data.Assets.Count}, sifirdan farkli: {account.Data.Assets.Count(a => a.Total > 0)}");
        _output.WriteLine($"canTrade={account.Data.CanTrade}, canWithdraw={account.Data.CanWithdraw}");
        Assert.All(account.Data.Assets, a => Assert.False(string.IsNullOrEmpty(a.Asset)));

        var asset = await client.SpotApi.Account.GetAssetAsync("TRY");
        Assert.True(asset.Success, asset.Error?.ToString());
        Assert.Equal("TRY", asset.Data.Asset);
    }

    [SkippableFact]
    public async Task Emirler_ve_islemler_kutuphane_uzerinden_okunur()
    {
        using var client = await CreateClientAsync();

        foreach (var symbol in await SymbolsAsync(client))
        {
            var orders = await client.SpotApi.Trading.GetOrdersAsync(symbol);
            Assert.True(orders.Success, $"{symbol} emirler: {orders.Error}");

            var trades = await client.SpotApi.Trading.GetUserTradesAsync(symbol);
            Assert.True(trades.Success, $"{symbol} islemler: {trades.Error}");

            _output.WriteLine($"{symbol}: {orders.Data.Orders.Count} emir, {trades.Data.Trades.Count} islem");

            // Islem varsa onu ureten emir listede olmalidir; type gonderilmediginde borsa
            // gecmis emirleri hata vermeden disarida birakiyordu (D-54).
            Assert.All(trades.Data.Trades, t => Assert.Contains(orders.Data.Orders, o => o.OrderId == t.OrderId));

            // Eslesmeyen bir alan hata vermez, varsayilan degerde kalir.
            Assert.All(orders.Data.Orders, o =>
            {
                Assert.NotEqual(0, o.OrderId);
                Assert.Equal(symbol, o.Symbol);
                Assert.True(o.Quantity > 0 || o.QuoteQuantity > 0, "Miktar cozumlenmedi");
                Assert.True(Enum.IsDefined(o.Status), "Tanimsiz emir durumu");
                Assert.True(Enum.IsDefined(o.Type), "Tanimsiz emir turu");
                Assert.True(Enum.IsDefined(o.Side), "Tanimsiz emir yonu");
                Assert.True(o.CreateTime.Year > 2017, "Zaman cozumlenmedi");
            });
            Assert.All(trades.Data.Trades, t =>
            {
                Assert.NotEqual(0, t.TradeId);
                Assert.NotEqual(0, t.OrderId);
                Assert.True(t.Price > 0 && t.Quantity > 0, "Fiyat ya da miktar cozumlenmedi");
                Assert.True(t.Timestamp.Year > 2017, "Zaman cozumlenmedi");
            });

            var orderId = orders.Data.Orders.FirstOrDefault()?.OrderId;
            if (orderId == null)
                continue;

            var single = await client.SpotApi.Trading.GetOrderAsync(orderId);
            _output.WriteLine(single.Success
                ? $"  tek emir: durum={single.Data.Status}, tur={single.Data.Type}, yas={(DateTime.UtcNow - single.Data.CreateTime).TotalDays:N0} gun"
                : $"  tek emir: {single.Error}");
            Assert.True(single.Success, $"Tek emir: {single.Error}");
            Assert.Equal(orderId, single.Data.OrderId);
            Assert.True(Enum.IsDefined(single.Data.Status) && Enum.IsDefined(single.Data.Type), "Tanimsiz enum");
        }
    }

    [SkippableFact]
    public async Task Paylasilan_yuzey_bakiye_ve_emirleri_okur()
    {
        using var client = await CreateClientAsync();
        var balances = (IBalanceRestClient)client.SpotApi.SharedClient;
        var orders = (ISpotOrderRestClient)client.SpotApi.SharedClient;
        var symbol = new SharedSymbol(TradingMode.Spot, "USDT", "TRY");

        var balance = await balances.GetBalancesAsync(new GetBalancesRequest());
        Assert.True(balance.Success, $"Bakiye: {balance.Error}");

        var open = await orders.GetOpenSpotOrdersAsync(new GetOpenOrdersRequest(symbol));
        Assert.True(open.Success, $"Acik emirler: {open.Error}");

        var closed = await orders.GetClosedSpotOrdersAsync(new GetClosedOrdersRequest(symbol));
        Assert.True(closed.Success, $"Kapali emirler: {closed.Error}");

        var trades = await orders.GetSpotUserTradesAsync(new GetUserTradesRequest(symbol));
        Assert.True(trades.Success, $"Islemler: {trades.Error}");

        // Iki uc da ayni gecmisi anlatir: islem varken kapali ve acik emirlerin ikisi de bos olamaz.
        Assert.True(trades.Data.Length == 0 || closed.Data.Length + open.Data.Length > 0, "Islem var, emir yok");

        _output.WriteLine($"bakiye={balance.Data.Length}, acik={open.Data.Length}, kapali={closed.Data.Length}, islem={trades.Data.Length}");
    }

    private static async Task<BinanceTRRestClient> CreateClientAsync()
    {
        Skip.IfNot(TestCredentials.Available, TestCredentials.SkipReason);
        var blocked = await RegionAccess.SkipReasonAsync();
        Skip.If(blocked is not null, blocked);

        return new BinanceTRRestClient(options => options.ApiCredentials = TestCredentials.Create());
    }

    /// <summary>Emir gecmisi bulma olasiligi en yuksek pariteler: eldeki varliklar ve iki ana parite.</summary>
    private static async Task<IReadOnlyList<string>> SymbolsAsync(BinanceTRRestClient client)
    {
        var account = await client.SpotApi.Account.GetAccountAsync();
        Assert.True(account.Success, account.Error?.ToString());
        var info = await client.SpotApi.ExchangeData.GetSymbolsAsync();
        Assert.True(info.Success, info.Error?.ToString());

        var known = info.Data.Symbols.Select(s => s.Name).ToHashSet();
        return account.Data.Assets.Where(a => a.Total > 0).Select(a => a.Asset + "_TRY")
            .Concat(["BTC_TRY", "USDT_TRY"])
            .Distinct().Where(known.Contains).Take(10).ToList();
    }
}
