using System.Collections.Concurrent;
using System.Text;
using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.SharedApis;
using TRCrypto.Bitlo.Clients;
using TRCrypto.Bitlo.Clients.MessageHandlers;
using TRCrypto.Bitlo.Objects.Models;
using TRCrypto.Bitlo.Objects.Models.Socket;
using TRCrypto.Bitlo.Objects.Options;
using TRCrypto.Bitlo.Objects.Sockets;
using Xunit;

namespace TRCrypto.Bitlo.UnitTests;

/// <summary>Akis cercevelerini, defter birlestirmeyi ve yeniden baglanmayi dogrular.</summary>
/// <remarks>Cerceveler 24 Aralik 2026'da canli akistan alinmistir.</remarks>
public class StreamTests
{
    private const string DiffFrame =
        "MESSAGE\ndestination:/topic/market/USDT-TRY\ncontent-type:application/json\nsubscription:1\n" +
        "message-id:4de3c09c-ed28-b123-86d2-4aac42caddf7-2398313\ncontent-length:177\n\n" +
        """{"timestamp":1798124695496,"market":"USDT-TRY","beginSequenceId":100000004831097,"endSequenceId":100000004831097,"bids":[["51.38","5.30000000"]],"asks":[["51.38","0.00000000"]]}""" +
        "\0";

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);
    private readonly BitloSocketMessageHandler _handler = new();

    [Theory]
    [InlineData(DiffFrame, "/topic/market/USDT-TRY")]
    [InlineData("CONNECTED\nversion:1.2\nheart-beat:0,0\n\n\0", "CONNECTED")]
    [InlineData("ERROR\nmessage:Bu kanala istemci mesaji kabul edilmez\ncontent-length:0\n\n\0", "ERROR")]
    [InlineData("\n", "HEARTBEAT")]
    [InlineData("anlamsiz", null)]
    public void Cercevenin_turu_okunur(string frame, string? expected)
        => Assert.Equal(expected, _handler.GetTypeIdentifier(Encoding.UTF8.GetBytes(frame), null));

    [Fact]
    public void Defter_farki_cozumlenir()
    {
        var diff = (BitloStreamBookDiff)_handler.Deserialize(
            Encoding.UTF8.GetBytes(DiffFrame), typeof(BitloStreamBookDiff));

        Assert.Equal(100000004831097, diff.BeginSequence);
        Assert.Equal([51.38m, 5.3m], diff.Bids.Single());
        Assert.Equal(0m, diff.Asks.Single()[1]);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1798124695496).UtcDateTime, diff.Timestamp);
    }

    [Fact]
    public void Hata_cercevesinin_mesaji_okunur()
    {
        var frame = (StompFrame)_handler.Deserialize(
            "ERROR\nmessage:Bu kanala istemci mesaji kabul edilmez\n\n\0"u8, typeof(StompFrame));

        Assert.Equal(new StompFrame("ERROR", "Bu kanala istemci mesaji kabul edilmez"), frame);
    }

    [Fact]
    public void Sirasiz_gelen_fark_sirasi_gelince_uygulanir()
    {
        // Canlida farklarin yaklasik yuzde biri yer degistirmis gelir (D-64). Gelis sirasiyla
        // uygulansaydi 100 fiyatinda eski miktar olan 5 kalirdi.
        var merger = Started(10);

        Assert.False(merger.Apply(Diff(12, bids: [[100, 7]])));
        Assert.True(merger.HasGap);
        Assert.True(merger.Apply(Diff(11, bids: [[100, 5]])));

        Assert.False(merger.HasGap);
        var book = merger.ToOrderBook("BTC-TRY");
        Assert.Equal(12, book.Sequence);
        Assert.Equal(7m, book.Bids[0].Quantity);
    }

    [Fact]
    public void Goruntuden_once_gelen_farklar_bekletilir()
    {
        var merger = new OrderBookMerger();
        Assert.False(merger.Apply(Diff(10, bids: [[90, 9]])));
        Assert.False(merger.Apply(Diff(11, bids: [[100, 0], [99, 3]])));

        merger.ApplySnapshot(Snapshot(10));

        // 10 numarali fark goruntuye zaten dahildir, yeniden uygulanmaz.
        Assert.Equal([99m], merger.ToOrderBook("x").Bids.Select(x => x.Price));
    }

    [Fact]
    public void Defterden_eski_goruntu_farklari_geri_almaz()
    {
        var merger = Started(10);
        merger.Apply(Diff(11, bids: [[99, 1]]));
        merger.Apply(Diff(12, bids: [[98, 1]]));

        merger.ApplySnapshot(Snapshot(10));

        Assert.Equal(12, merger.Sequence);
        Assert.Equal([100m, 99m, 98m], merger.ToOrderBook("x").Bids.Select(x => x.Price));
    }

    [Fact]
    public void Bilinen_derinligin_otesindeki_fark_yok_sayilir()
    {
        // 50 kademelik goruntu 1000'den 951'e iner; 900'e gelen fark aradaki bilinmeyen
        // kademeleri gizleyip defteri tam gosterirdi.
        var merger = new OrderBookMerger();
        merger.ApplySnapshot(new BitloOrderBook { Sequence = 1, Bids = Levels(1000, -1), Asks = Levels(1001, 1) });

        merger.Apply(Diff(2, bids: [[900, 1], [951, 0]], asks: [[1100, 1]]));

        var book = merger.ToOrderBook("x");
        Assert.Equal(49, book.Bids.Length);
        Assert.Equal(952m, book.Bids[^1].Price);
        Assert.Equal(1050m, book.Asks[^1].Price);
        Assert.False(merger.IsShallow);

        merger.Apply(Diff(3, bids: Enumerable.Range(0, 25).Select(x => new[] { 1000m - x, 0m }).ToArray()));
        Assert.True(merger.IsShallow);
    }

    [Fact]
    public void Sig_ama_tam_bilinen_defter_yeni_goruntu_istemez()
        => Assert.False(Started(10).IsShallow);

    [Fact]
    public async Task Yeniden_baglaninca_oturum_acilir_ve_defter_yenilenir()
    {
        // Kutuphane yeniden baglanista yalnizca abonelikleri gonderir. Oturum acilmazsa borsa
        // hata vermez ve akis sonsuza kadar sessiz kalir (D-63).
        using var server = new FakeStompServer();
        using var client = server.CreateClient();
        var books = new BlockingCollection<BitloStreamOrderBook>();

        var result = await client.SpotApi.SubscribeToOrderBookUpdatesAsync("btc-try", x => books.Add(x.Data));
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("/topic/market/BTC-TRY", Next(server.Subscriptions));
        Assert.Equal(100, Next(books).Sequence);

        await server.SendDiffAsync(101, bids: """["100.5","2"]""");
        Assert.Equal(100.5m, Next(books).Bids[0].Price);

        server.OrderBook = FakeStompServer.Book(500, bid: "200");
        server.Drop();

        Assert.Equal("/topic/market/BTC-TRY", Next(server.Subscriptions));
        var fresh = Next(books);
        Assert.Equal(500, fresh.Sequence);
        Assert.Equal([200m], fresh.Bids.Select(x => x.Price));

        await server.SendDiffAsync(501, asks: """["101","0"]""");
        Assert.Empty(Next(books).Asks);
    }

    [Fact]
    public async Task Kapanmayan_bosluk_yeni_goruntu_istetir()
    {
        using var server = new FakeStompServer();
        using var client = server.CreateClient();
        var books = new BlockingCollection<BitloStreamOrderBook>();

        await client.SpotApi.SubscribeToOrderBookUpdatesAsync("BTC-TRY", x => books.Add(x.Data));
        Assert.Equal(100, Next(books).Sequence);

        server.OrderBook = FakeStompServer.Book(103, bid: "300");
        await server.SendDiffAsync(103, bids: """["300","1"]""");

        Assert.Equal(103, Next(books).Sequence);
        Assert.Equal(2, server.SnapshotRequests);
    }

    [Fact]
    public async Task Ayni_pariteye_ikinci_abone_de_defteri_alir()
    {
        using var server = new FakeStompServer();
        using var client = server.CreateClient();
        await client.SpotApi.SubscribeToOrderBookUpdatesAsync("BTC-TRY", _ => { });
        var books = new BlockingCollection<BitloStreamOrderBook>();

        var second = await client.SpotApi.SubscribeToOrderBookUpdatesAsync("BTC-TRY", x => books.Add(x.Data));

        Assert.True(second.Success, second.Error?.ToString());
        Assert.Equal(100, Next(books).Sequence);
    }

    [Fact]
    public async Task Taninmayan_paritenin_defteri_hata_verir()
    {
        // Akis taninmayan pariteye ses cikarmaz; hatayi REST'in bos govdesi ele verir.
        using var server = new FakeStompServer { OrderBook = string.Empty };
        using var client = server.CreateClient();

        var result = await client.SpotApi.SubscribeToOrderBookUpdatesAsync("YOK-TRY", _ => { });

        Assert.False(result.Success);
        Assert.Equal(ErrorType.UnknownSymbol, result.Error!.ErrorType);
    }

    [Fact]
    public async Task Taninmayan_paritenin_tickeri_hata_verir()
    {
        using var server = new FakeStompServer();
        using var client = server.CreateClient();

        var pending = client.SpotApi.SubscribeToTickerUpdatesAsync("YOK-TRY", _ => { });
        Assert.Equal("/topic/ticker/all", Next(server.Subscriptions));
        await server.SendAsync("/topic/ticker/all", FixtureLoader.Load("tickers.json"));

        var result = await pending.WaitAsync(_timeout);
        Assert.False(result.Success);
        Assert.Equal(ErrorType.UnknownSymbol, result.Error!.ErrorType);
    }

    [Fact]
    public async Task Paylasilan_ticker_istenen_pariteyi_iletir()
    {
        using var server = new FakeStompServer();
        using var client = server.CreateClient();
        var tickers = new BlockingCollection<SharedTicker>();

        var pending = client.SpotApi.SharedApi.SubscribeToTickerUpdatesAsync(
            new SubscribeTickerRequest(new SharedSymbol(TradingMode.Spot, "BTC", "TRY")), x => tickers.Add(x.Data));
        Next(server.Subscriptions);
        await server.SendAsync("/topic/ticker/all", FixtureLoader.Load("tickers.json"));

        Assert.True((await pending.WaitAsync(_timeout)).Success);
        Assert.Equal("BTC-TRY", Next(tickers).Symbol);
    }

    [Fact]
    public void Yetenek_listesi_uygulanan_arayuzlerle_birebir_ortusur()
    {
        using var client = new BitloSocketClient();

        CapabilityAssert.MatchesImplementedInterfaces(client.SpotApi.SharedClient, SharedTransport.Socket);
        Assert.False(client.SpotApi.SharedClient is ITradeSocketClient);
    }

    [Fact]
    public void SharedClient_ve_SharedApi_uyelerine_dogrudan_erisilebilir()
    {
        // Derlendigi surece V1 ve V2 arayuzleri birlestirilmemistir (docs/MIMARI.md).
        using var client = new BitloSocketClient();

        Assert.Same(
            client.SpotApi.SharedClient.SubscribeOrderBookOptions,
            client.SpotApi.SharedApi.SubscribeOrderBookOptions);
    }

    [Fact]
    public void Akis_seceneklerinin_varsayilanlari()
    {
        var options = new BitloSocketOptions();

        Assert.False(options.LogSensitiveData);

        // Kutuphane varsayilani kalsaydi sakin paritede surekli yeniden baglanirdi.
        Assert.Equal(TimeSpan.Zero, options.SocketNoDataTimeout);
    }

    private static T Next<T>(BlockingCollection<T> items)
        => items.TryTake(out var item, _timeout) ? item : throw new TimeoutException("Beklenen veri gelmedi");

    private static OrderBookMerger Started(long sequence)
    {
        var merger = new OrderBookMerger();
        merger.ApplySnapshot(Snapshot(sequence));
        return merger;
    }

    private static BitloOrderBook Snapshot(long sequence)
        => new()
        {
            Sequence = sequence,
            Bids = [new BitloOrderBookEntry { Price = 100, Quantity = 1 }],
            Asks = [new BitloOrderBookEntry { Price = 101, Quantity = 1 }]
        };

    private static BitloStreamBookDiff Diff(long sequence, decimal[][]? bids = null, decimal[][]? asks = null)
        => new() { BeginSequence = sequence, EndSequence = sequence, Bids = bids ?? [], Asks = asks ?? [] };

    private static BitloOrderBookEntry[] Levels(decimal first, int step)
        => Enumerable.Range(0, 50)
            .Select(x => new BitloOrderBookEntry { Price = first + (x * step), Quantity = 1 })
            .ToArray();
}
