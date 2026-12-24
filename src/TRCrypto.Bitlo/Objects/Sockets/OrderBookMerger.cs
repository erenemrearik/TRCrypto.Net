using TRCrypto.Bitlo.Objects.Models;
using TRCrypto.Bitlo.Objects.Models.Socket;

namespace TRCrypto.Bitlo.Objects.Sockets;

/// <summary>REST goruntusu ile akistaki farklari tek bir deftere birlestirir.</summary>
/// <remarks>
/// <para>
/// Borsa farklari zaman zaman sirasiz teslim eder (D-64). Farklar mutlak miktar tasidigi icin
/// gelis sirasiyla uygulamak hatasiz ama yanlis bir defter uretirdi; bu yuzden yalnizca sirasi
/// gelen fark uygulanir, erken gelen bekletilir.
/// </para>
/// <para>
/// Goruntu her yonde 50 kademeyle sinirlidir. Daha uzaktaki kademelerin tamami bilinmedigi icin
/// goruntunun en uzak fiyatinin otesine gecen farklar yok sayilir. Fiyat o yone ilerledikce
/// bilinen derinlik azalir ve yeni goruntu gerekir.
/// </para>
/// <para>Is parcacigi guvenli degildir; cagiran kilitler.</para>
/// </remarks>
internal class OrderBookMerger
{
    public const int MaxDepth = 50;
    private const int MinDepth = 25;
    private const int MaxRecent = 1000;

    private readonly SortedDictionary<long, BitloStreamBookDiff> _recent = [];
    private readonly Side _bids = new(descending: true);
    private readonly Side _asks = new(descending: false);
    private long _highest;

    /// <summary>Defterin sira numarasi; goruntu henuz yoksa <c>null</c>.</summary>
    public long? Sequence { get; private set; }

    /// <summary>Ileri sirali bir fark geldi ama aradaki eksik mi.</summary>
    public bool HasGap => Sequence < _highest;

    /// <summary>Bilinen derinlik yeni goruntu gerektirecek kadar azaldi mi.</summary>
    public bool IsShallow => _bids.IsShallow || _asks.IsShallow;

    /// <summary>Defteri ve bekleyen farklari siler.</summary>
    public void Reset()
    {
        _recent.Clear();
        _highest = 0;
        Sequence = null;
    }

    /// <summary>Bir farki isler.</summary>
    /// <returns>Defter degistiyse <c>true</c>.</returns>
    public bool Apply(BitloStreamBookDiff diff)
    {
        // Uygulanan farklar da bir sure saklanir: yeni goruntu, defterden eski olabilir.
        _recent[diff.BeginSequence] = diff;
        _highest = Math.Max(_highest, diff.EndSequence);
        if (_recent.Count > MaxRecent)
            _recent.Remove(_recent.First().Key);

        return Sequence != null && Advance();
    }

    /// <summary>Defteri goruntuyle degistirir ve goruntuden sonraki farklari yeniden uygular.</summary>
    public void ApplySnapshot(BitloOrderBook snapshot)
    {
        _bids.Load(snapshot.Bids);
        _asks.Load(snapshot.Asks);
        Sequence = snapshot.Sequence;
        Advance();
    }

    public BitloStreamOrderBook ToOrderBook(string symbol)
        => new()
        {
            Symbol = symbol,
            Sequence = Sequence ?? 0,
            Bids = _bids.ToEntries(),
            Asks = _asks.ToEntries()
        };

    private bool Advance()
    {
        var changed = false;
        while (_recent.TryGetValue(Sequence!.Value + 1, out var diff))
        {
            _bids.Apply(diff.Bids);
            _asks.Apply(diff.Asks);
            Sequence = diff.EndSequence;
            changed = true;
        }

        return changed;
    }

    /// <summary>Defterin tek yonu.</summary>
    private sealed class Side(bool descending)
    {
        private readonly SortedDictionary<decimal, decimal> _levels = new(
            Comparer<decimal>.Create((x, y) => descending ? y.CompareTo(x) : x.CompareTo(y)));

        // Goruntu dolu degilse yonun tamami bilinir ve sinir yoktur.
        private decimal? _limit;

        public bool IsShallow => _limit != null && _levels.Count < MinDepth;

        public void Load(BitloOrderBookEntry[] entries)
        {
            _levels.Clear();
            foreach (var entry in entries)
                _levels[entry.Price] = entry.Quantity;

            _limit = _levels.Count >= MaxDepth ? _levels.Keys.Last() : null;
        }

        public void Apply(decimal[][] levels)
        {
            foreach (var level in levels)
            {
                if (_limit is { } limit && _levels.Comparer.Compare(level[0], limit) > 0)
                    continue;

                if (level[1] == 0)
                    _levels.Remove(level[0]);
                else
                    _levels[level[0]] = level[1];
            }
        }

        public BitloOrderBookEntry[] ToEntries()
            => _levels.Take(MaxDepth)
                .Select(x => new BitloOrderBookEntry { Price = x.Key, Quantity = x.Value })
                .ToArray();
    }
}
