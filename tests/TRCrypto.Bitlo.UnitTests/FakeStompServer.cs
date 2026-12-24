using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TRCrypto.Bitlo.Clients;

namespace TRCrypto.Bitlo.UnitTests;

/// <summary>Bitlo'nun akis ve emir defteri uclarini yerel adreste taklit eder.</summary>
/// <remarks>
/// Canlida olculen iki sessiz davranisi uygular: oturum acilmadan gelen abonelik yok sayilir ve
/// hicbir abonelik onaylanmaz. Yeniden baglanma, borsayi rahatsiz etmeden yalnizca boyle denenir.
/// <c>HttpListener</c> kullanilmaz: Linux'ta WebSocket'i <c>Abort</c> etmek TCP baglantisini
/// kapatmaz ve istemci kopmayi hic gormez.
/// </remarks>
internal sealed class FakeStompServer : IDisposable
{
    private readonly WebApplication _app;
    private readonly string _host;
    private volatile WebSocket? _socket;
    private volatile HttpContext? _socketContext;

    /// <summary>Emir defteri istegine donecek govde.</summary>
    public string OrderBook { get; set; } = Book(100);

    public int SnapshotRequests;

    /// <summary>Oturum acildiktan sonra gelen, yani gercekten calisan abonelikler.</summary>
    public BlockingCollection<string> Subscriptions { get; } = [];

    public ConcurrentQueue<string> Commands { get; } = new();

    public FakeStompServer()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _app = builder.Build();
        _app.UseWebSockets();
        _app.Run(ServeAsync);
        _app.Start();
        _host = new Uri(_app.Urls.Single()).Authority;
    }

    public BitloSocketClient CreateClient()
        => new(o =>
        {
            o.Environment = BitloEnvironment.CreateCustom(
                "test", $"http://{_host}", $"http://{_host}", $"ws://{_host}/ws");
            o.ReconnectInterval = TimeSpan.FromMilliseconds(100);
        });

    public static string Book(long sequence, string bid = "100", string ask = "101")
        => $$"""{"sequenceId":{{sequence}},"bids":[{"1":"1","0":"{{bid}}"}],"asks":[{"1":"1","0":"{{ask}}"}]}""";

    public Task SendDiffAsync(long sequence, string bids = "", string asks = "")
        => SendAsync("/topic/market/BTC-TRY",
            $$"""{"timestamp":1798124695246,"market":"BTC-TRY","beginSequenceId":{{sequence}},"endSequenceId":{{sequence}},"bids":[{{bids}}],"asks":[{{asks}}]}""");

    public Task SendAsync(string destination, string body)
        => WriteAsync($"MESSAGE\ndestination:{destination}\ncontent-type:application/json\nsubscription:0\n\n{body}\0");

    /// <summary>Baglantiyi el sikismadan koparir.</summary>
    public void Drop() => _socketContext!.Abort();

    public void Dispose() => ((IDisposable)_app).Dispose();

    private async Task ServeAsync(HttpContext context)
    {
        if (context.WebSockets.IsWebSocketRequest)
        {
            var socket = await context.WebSockets.AcceptWebSocketAsync();
            _socketContext = context;
            _socket = socket;
            await ReceiveAsync(socket);
            return;
        }

        Interlocked.Increment(ref SnapshotRequests);
        await context.Response.WriteAsync(OrderBook);
    }

    private async Task ReceiveAsync(WebSocket socket)
    {
        var buffer = new byte[4096];
        var session = false;
        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
                var frame = Encoding.UTF8.GetString(buffer, 0, result.Count);
                var command = frame.Split('\n')[0];
                Commands.Enqueue(command);

                if (command == "CONNECT")
                {
                    session = true;
                    await WriteAsync("CONNECTED\nversion:1.2\nheart-beat:0,0\n\n\0");
                }
                else if (command == "SUBSCRIBE" && session)
                {
                    Subscriptions.Add(frame.Split("destination:")[1].Split('\n')[0]);
                }
            }
        }
        catch (Exception exception) when (exception is WebSocketException or ConnectionAbortedException or OperationCanceledException)
        {
            // Baglanti koptu.
        }
    }

    private Task WriteAsync(string frame)
        => _socket!.SendAsync(
            Encoding.UTF8.GetBytes(frame), WebSocketMessageType.Text, true, CancellationToken.None);
}
