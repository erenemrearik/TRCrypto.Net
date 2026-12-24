using TRCrypto.Paribu.Objects.Models;
using TRCrypto.Paribu.Objects.Models.Socket;

namespace TRCrypto.Paribu.Objects.Internal;

/// <summary>Bir emir defteri mesajinin yerel deftere etkisi.</summary>
internal enum MergeResult
{
    /// <summary>Defter degisti.</summary>
    Updated,

    /// <summary>Mesaj yeni bir sey tasimiyor.</summary>
    Unchanged,

    /// <summary>Defter guvenilir degil; yeni bir goruntu gerekir.</summary>
    OutOfSync
}

/// <summary>Goruntu ve farklardan guncel emir defterini kurar.</summary>
/// <remarks>
/// Kural borsanin belgesindendir: fark yalnizca sira numarasi tam olarak bir sonrakiyse
/// uygulanir. Atlanan bir farktan sonra devam etmek, hata vermeyen ama yanlis bir defter
/// uretirdi.
/// </remarks>
internal sealed class OrderBookMerger
{
    private readonly SortedDictionary<decimal, decimal> _bids =
        new(Comparer<decimal>.Create((x, y) => y.CompareTo(x)));
    private readonly SortedDictionary<decimal, decimal> _asks = new();
    private long? _sequence;

    /// <summary>Defteri bosaltir; bir sonraki goruntuye kadar guncelleme uretilmez.</summary>
    public void Reset()
    {
        _sequence = null;
        _bids.Clear();
        _asks.Clear();
    }

    /// <summary>Bir mesaji uygular.</summary>
    public MergeResult Apply(ParibuStreamBookFrame frame)
    {
        if (frame.Type == "snapshot")
        {
            Reset();
            Merge(_bids, frame.Bids);
            Merge(_asks, frame.Asks);
            _sequence = frame.Sequence;
            return MergeResult.Updated;
        }

        if (_sequence is not { } current)
            return MergeResult.OutOfSync;

        // Canlilik mesaji sirayi ilerletmez, yineler. Esit degilse bir fark kacmistir.
        if (frame.Type == "heartbeat")
            return frame.Sequence == current ? MergeResult.Unchanged : MarkOutOfSync();

        if (frame.Sequence <= current)
            return MergeResult.Unchanged;

        if (frame.Sequence != current + 1)
            return MarkOutOfSync();

        Merge(_bids, frame.Bids);
        Merge(_asks, frame.Asks);
        _sequence = frame.Sequence;
        return MergeResult.Updated;
    }

    /// <summary>Defterin degismez bir kopyasini dondurur.</summary>
    public ParibuStreamOrderBook ToOrderBook() => new()
    {
        Sequence = _sequence ?? 0,
        Bids = ToEntries(_bids),
        Asks = ToEntries(_asks)
    };

    private MergeResult MarkOutOfSync()
    {
        Reset();
        return MergeResult.OutOfSync;
    }

    private static void Merge(SortedDictionary<decimal, decimal> side, ParibuOrderBookEntry[] entries)
    {
        foreach (var entry in entries)
        {
            if (entry.Quantity == 0)
                side.Remove(entry.Price);
            else
                side[entry.Price] = entry.Quantity;
        }
    }

    private static ParibuOrderBookEntry[] ToEntries(SortedDictionary<decimal, decimal> side)
        => side.Select(x => new ParibuOrderBookEntry { Price = x.Key, Quantity = x.Value }).ToArray();
}
