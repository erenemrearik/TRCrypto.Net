using System.Text;

namespace TRCrypto.Bitlo.Objects.Sockets;

/// <summary>Sunucudan gelen, govdesi JSON olmayan bir STOMP cercevesi.</summary>
/// <param name="Command"><c>CONNECTED</c> ya da <c>ERROR</c>.</param>
/// <param name="Message">Hata cercevesindeki <c>message</c> basligi.</param>
internal record StompFrame(string Command, string? Message);

/// <summary>Bitlo akisinin kullandigi STOMP 1.2 cercevelerini yazar ve okur.</summary>
/// <remarks>
/// Cerceve; komut satiri, basliklar, bos satir, govde ve bir <c>NUL</c> baytindan olusur.
/// Yalnizca bu akista gecen komutlar desteklenir.
/// </remarks>
internal static class Stomp
{
    public const string Connected = "CONNECTED";
    public const string Error = "ERROR";
    public const string Heartbeat = "HEARTBEAT";

    /// <summary>Oturum acma cercevesi.</summary>
    /// <remarks>
    /// Sunucu <c>heart-beat:0,0</c> bildirir, yani STOMP canlilik mesaji gondermez. Baglantiyi
    /// WebSocket ping cerceveleri acik tutar.
    /// </remarks>
    public static string ConnectFrame(string host)
        => $"CONNECT\naccept-version:1.2\nhost:{host}\nheart-beat:0,0\n\n\0";

    /// <summary>Abonelik cercevesi; kanal adi ayni zamanda abonelik kimligidir.</summary>
    public static string SubscribeFrame(string destination)
        => $"SUBSCRIBE\nid:{destination}\ndestination:{destination}\n\n\0";

    public static string UnsubscribeFrame(string destination)
        => $"UNSUBSCRIBE\nid:{destination}\n\n\0";

    /// <summary>Cercevenin turunu dondurur: veri mesajinda kanal adi, digerlerinde komut.</summary>
    public static string? GetIdentifier(ReadOnlySpan<byte> data)
    {
        if (IsHeartbeat(data))
            return Heartbeat;

        var headerEnd = FindHeaderEnd(data);
        if (headerEnd < 0)
            return null;

        var commandEnd = data.IndexOf((byte)'\n');
        var command = ToText(data.Slice(0, commandEnd));

        return command == "MESSAGE" ? GetHeader(data.Slice(0, headerEnd), "destination") : command;
    }

    /// <summary>Govdeyi, sondaki <c>NUL</c> olmadan dondurur.</summary>
    public static ReadOnlySpan<byte> GetBody(ReadOnlySpan<byte> data)
    {
        var body = data.Slice(FindHeaderEnd(data) + 2);
        var end = body.LastIndexOf((byte)0);
        return end < 0 ? body : body.Slice(0, end);
    }

    /// <summary>Govdesi JSON olmayan cerceveyi okur.</summary>
    public static StompFrame Read(ReadOnlySpan<byte> data)
        => new(GetIdentifier(data) ?? string.Empty, GetHeader(data.Slice(0, FindHeaderEnd(data)), "message"));

    private static bool IsHeartbeat(ReadOnlySpan<byte> data)
    {
        foreach (var value in data)
        {
            if (value is not ((byte)'\n' or (byte)'\r'))
                return false;
        }

        return true;
    }

    private static int FindHeaderEnd(ReadOnlySpan<byte> data)
    {
        for (var i = 1; i < data.Length; i++)
        {
            if (data[i] == '\n' && data[i - 1] == '\n')
                return i - 1;
        }

        return -1;
    }

    private static string? GetHeader(ReadOnlySpan<byte> headers, string name)
    {
        foreach (var line in ToText(headers).Split('\n').Skip(1))
        {
            if (line.StartsWith(name + ":", StringComparison.Ordinal))
                return line.Substring(name.Length + 1);
        }

        return null;
    }

    private static string ToText(ReadOnlySpan<byte> data) => Encoding.UTF8.GetString(data.ToArray());
}

/// <summary>Hazir STOMP cercevesini oldugu gibi gonderir.</summary>
internal class StompSerializer : IStringMessageSerializer
{
    public string Serialize<T>(T message)
        => message as string ?? throw new InvalidOperationException("Yalnizca hazir STOMP cercevesi gonderilebilir.");
}
