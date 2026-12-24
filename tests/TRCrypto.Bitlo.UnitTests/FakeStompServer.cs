using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using TRCrypto.Bitlo.Clients;

namespace TRCrypto.Bitlo.UnitTests;

/// <summary>Bitlo'nun akis ve emir defteri uclarini yerel adreste taklit eder.</summary>
/// <remarks>
/// Canlida olculen iki sessiz davranisi uygular: oturum acilmadan gelen abonelik yok sayilir ve
/// hicbir abonelik onaylanmaz. Yeniden baglanma, borsayi rahatsiz etmeden yalnizca boyle denenir.
/// </remarks>
internal sealed class FakeStompServer : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly int _port = FreePort();
    private volatile WebSocket? _socket;

    /// <summary>Emir defteri istegine donecek govde.</summary>
    public string OrderBook { get; set; } = Book(100);

    public int SnapshotRequests;

    /// <summary>Oturum acildiktan sonra gelen, yani gercekten calisan abonelikler.</summary>
    public BlockingCollection<string> Subscriptions { get; } = [];

    public ConcurrentQueue<string> Commands { get; } = new();

    public FakeStompServer()
    {
        _listener.Prefixes.Add($"http://localhost:{_port}/");
        _listener.Start();
        _ = AcceptAsync();
    }

    public BitloSocketClient CreateClient()
        => new(o =>
        {
            o.Environment = BitloEnvironment.CreateCustom(
                "test", $"http://localhost:{_port}", $"http://localhost:{_port}", $"ws://localhost:{_port}/ws");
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
    public void Drop() => _socket!.Abort();

    public void Dispose() => _listener.Close();

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                var context = await _listener.GetContextAsync();
                if (context.Request.IsWebSocketRequest)
                {
                    var socket = (await context.AcceptWebSocketAsync(null)).WebSocket;
                    _socket = socket;
                    _ = ReceiveAsync(socket);
                    continue;
                }

                Interlocked.Increment(ref SnapshotRequests);
                var body = Encoding.UTF8.GetBytes(OrderBook);
                context.Response.ContentLength64 = body.Length;
                await context.Response.OutputStream.WriteAsync(body);
                context.Response.Close();
            }
        }
        catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
        {
            // Sunucu kapatildi.
        }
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
        catch (Exception exception) when (exception is WebSocketException or ObjectDisposedException or HttpListenerException)
        {
            // Baglanti koptu.
        }
    }

    private Task WriteAsync(string frame)
        => _socket!.SendAsync(
            Encoding.UTF8.GetBytes(frame), WebSocketMessageType.Text, true, CancellationToken.None);

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
