using System.Text;
using System.Text.Json;
using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Paribu.Clients;
using TRCrypto.Paribu.Clients.MessageHandlers;
using TRCrypto.Paribu.Enums;
using TRCrypto.Paribu.Objects.Internal;
using TRCrypto.Paribu.Objects.Models;
using TRCrypto.Paribu.Objects.Models.Socket;
using Xunit;

namespace TRCrypto.Paribu.UnitTests;

/// <summary>Akis mesajlarinin yonlendirilmesini, cozumlenmesini ve birlestirilmesini dogrular.</summary>
/// <remarks>Fixture'lar 24 Aralik 2026'da canli akistan alinmistir.</remarks>
public class StreamTests
{
    private static ParibuStreamFrame<T> Read<T>(string fixture)
        => JsonSerializer.Deserialize<ParibuStreamFrame<T>>(FixtureLoader.Load(fixture), ParibuJsonOptions.Default)!;

    [Theory]
    [InlineData("socket-snapshot.json", "snapshot")]
    [InlineData("socket-diff.json", "diff")]
    [InlineData("socket-heartbeat.json", "heartbeat")]
    [InlineData("socket-book-ticker.json", "book-ticker")]
    [InlineData("socket-match-price.json", "match-price")]
    [InlineData("socket-match.json", "match")]
    [InlineData("socket-subscribed.json", "subscribed")]
    [InlineData("socket-error.json", "error")]
    public void Tur_govdedeki_alandan_okunur(string fixture, string expected)
    {
        // Ustteki "e" alani dort farkli mesajda da "orderbook"tur.
        var identifier = new ParibuSocketMessageHandler()
            .GetTypeIdentifier(Encoding.UTF8.GetBytes(FixtureLoader.Load(fixture)), null);

        Assert.Equal(expected, identifier);
    }

    [Fact]
    public void Islem_cozumlenir()
    {
        var frame = Read<ParibuStreamTrade>("socket-match.json");

        Assert.Equal("usdt_tl", frame.Symbol);
        Assert.Equal(51.415m, frame.Data.Price);
        Assert.Equal(109.91m, frame.Data.Quantity);
        Assert.Equal(OrderSide.Sell, frame.Data.Side);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1798071897524).UtcDateTime, frame.Data.Timestamp);
    }

    [Fact]
    public void En_iyi_fiyat_cozumlenir()
    {
        var ticker = Read<ParibuStreamBookTicker>("socket-book-ticker.json").Data;

        Assert.Equal(2415270m, ticker.BestBidPrice);
        Assert.Equal(0.022341m, ticker.BestAskQuantity);
    }

    [Fact]
    public void Defterin_bos_tarafi_null_okunur()
    {
        // Borsa bos taraf icin sayi yerine "" gonderir.
        var frame = JsonSerializer.Deserialize<ParibuStreamFrame<ParibuStreamBookTicker>>(
            """{"e":"orderbook","E":1,"s":"x_tl","r":{"t":"book-ticker","b":"","bq":"","a":"5","aq":"1","u":1}}""",
            ParibuJsonOptions.Default)!;

        Assert.Null(frame.Data.BestBidPrice);
        Assert.Equal(5m, frame.Data.BestAskPrice);
    }

    [Theory]
    [InlineData("2003", ErrorType.UnknownSymbol, false)]
    [InlineData("5004", ErrorType.SystemError, true)]
    public void Gecici_hata_bilinmeyen_parite_sayilmaz(string code, ErrorType expected, bool transient)
    {
        var info = ParibuErrors.Mapping.GetErrorInfo(code, null);

        Assert.Equal(expected, info.ErrorType);
        Assert.Equal(transient, info.IsTransient);
    }

    [Fact]
    public void Goruntu_ve_fark_birlestirilir()
    {
        var merger = new OrderBookMerger();

        Assert.Equal(MergeResult.Updated, merger.Apply(Frame("snapshot", 10, bids: [(100, 1), (99, 2)], asks: [(101, 1)])));
        Assert.Equal(MergeResult.Updated, merger.Apply(Frame("diff", 11, bids: [(100, 0), (98, 5), (99, 3)], asks: [(100.5m, 4)])));

        var book = merger.ToOrderBook();
        Assert.Equal(11, book.Sequence);
        Assert.Equal([(99m, 3m), (98m, 5m)], book.Bids.Select(x => (x.Price, x.Quantity)));
        Assert.Equal([(100.5m, 4m), (101m, 1m)], book.Asks.Select(x => (x.Price, x.Quantity)));
    }

    [Fact]
    public void Atlanan_fark_uygulanmaz()
    {
        // Atlanan bir farktan sonra devam etmek hatasiz ama yanlis bir defter uretir.
        var merger = Started(10);

        Assert.Equal(MergeResult.OutOfSync, merger.Apply(Frame("diff", 12, bids: [(50, 1)])));

        // Yeni goruntu gelene kadar hicbir fark kabul edilmez.
        Assert.Equal(MergeResult.OutOfSync, merger.Apply(Frame("diff", 13)));
        Assert.Equal(MergeResult.Updated, merger.Apply(Frame("snapshot", 20, bids: [(100, 1)])));
    }

    [Fact]
    public void Goruntusuz_gelen_fark_senkron_disidir()
    {
        // Ayni kanala ikinci abonelikte borsa goruntu gondermez; bu durum fark edilmezse
        // ikinci abone hic guncelleme almaz.
        Assert.Equal(MergeResult.OutOfSync, new OrderBookMerger().Apply(Frame("diff", 5)));
        Assert.Equal(MergeResult.OutOfSync, new OrderBookMerger().Apply(Frame("heartbeat", 5)));
    }

    [Fact]
    public void Yinelenen_fark_ve_canlilik_mesaji_defteri_degistirmez()
    {
        var merger = Started(10);

        Assert.Equal(MergeResult.Unchanged, merger.Apply(Frame("diff", 10, bids: [(100, 0)])));
        Assert.Equal(MergeResult.Unchanged, merger.Apply(Frame("heartbeat", 10)));
        Assert.Single(merger.ToOrderBook().Bids);
    }

    [Fact]
    public void Ileri_sirali_canlilik_mesaji_kacan_farki_ele_verir()
        => Assert.Equal(MergeResult.OutOfSync, Started(10).Apply(Frame("heartbeat", 11)));

    [Fact]
    public void Yetenek_listesi_uygulanan_arayuzlerle_birebir_ortusur()
    {
        using var client = new ParibuSocketClient();

        CapabilityAssert.MatchesImplementedInterfaces(client.SpotApi.SharedClient, SharedTransport.Socket);

        // Borsa 24 saatlik ozeti akis olarak vermez.
        Assert.False(client.SpotApi.SharedClient is ITickerSocketClient);
    }

    [Fact]
    public void SharedClient_ve_SharedApi_uyelerine_dogrudan_erisilebilir()
    {
        // Derlendigi surece V1 ve V2 arayuzleri birlestirilmemistir (docs/MIMARI.md).
        using var client = new ParibuSocketClient();

        Assert.Same(
            client.SpotApi.SharedClient.SubscribeOrderBookOptions,
            client.SpotApi.SharedApi.SubscribeOrderBookOptions);
    }

    [Fact]
    public async Task Bos_sembol_reddedilir()
    {
        using var client = new ParibuSocketClient();

        await Assert.ThrowsAsync<ArgumentException>(
            () => client.SpotApi.SubscribeToOrderBookUpdatesAsync(" ", _ => { }));
        await Assert.ThrowsAsync<ArgumentException>(
            () => client.SpotApi.SubscribeToTradeUpdatesAsync("", _ => { }));
    }

    private static OrderBookMerger Started(long sequence)
    {
        var merger = new OrderBookMerger();
        merger.Apply(Frame("snapshot", sequence, bids: [(100, 1)], asks: [(101, 1)]));
        return merger;
    }

    private static ParibuStreamBookFrame Frame(
        string type, long sequence, (decimal, decimal)[]? bids = null, (decimal, decimal)[]? asks = null)
        => new() { Type = type, Sequence = sequence, Bids = Entries(bids), Asks = Entries(asks) };

    private static ParibuOrderBookEntry[] Entries((decimal Price, decimal Quantity)[]? values)
        => (values ?? []).Select(x => new ParibuOrderBookEntry { Price = x.Price, Quantity = x.Quantity }).ToArray();
}
