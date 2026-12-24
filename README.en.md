<div align="center">

<img src="assets/logo.svg" alt="" width="88" height="88">

# TRCrypto.Net

**A .NET client ecosystem for Turkish crypto asset platforms**

[![CI](https://img.shields.io/github/actions/workflow/status/erenemrearik/TRCrypto.Net/ci.yml?branch=main&label=build&style=flat-square&logo=github&logoColor=white)](https://github.com/erenemrearik/TRCrypto.Net/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/TRCrypto.BtcTurk?style=flat-square&logo=nuget&logoColor=white&label=nuget)](https://www.nuget.org/profiles/arikerenemre)
[![.NET](https://img.shields.io/badge/.net-8%20%7C%209%20%7C%2010%20%7C%20standard%202.0%20%7C%202.1-512BD4?style=flat-square&logo=dotnet&logoColor=white)](#target-frameworks)
[![License](https://img.shields.io/badge/license-MIT-1F3E8C?style=flat-square)](LICENSE)
[![Documentation](https://img.shields.io/badge/documentation-site-10707B?style=flat-square)](https://erenemrearik.github.io/TRCrypto.Net/)

[Türkçe](README.md) · **English**

Built on [JKorf/CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) 13.10.0.

</div>

The APIs of Turkish exchanges do not resemble each other: signing schemes, symbol formats,
response envelopes and WebSocket protocols all differ. TRCrypto.Net closes that gap. Each
exchange is an independent package that offers two surfaces:

| Surface | What it is for |
|---|---|
| **Native** | The exchange's own endpoints, fields and symbol format |
| **Shared** | Running the same code on every exchange through `CryptoExchange.Net.SharedApis` |

> [!IMPORTANT]
> **This project is not official.** It is not affiliated with BtcTurk, Binance TR, CoinTR,
> Paribu, Bitlo or JKorf, and is not responsible for API changes or outages on their side.

> [!NOTE]
> The documentation, code comments and XML docs are written in Turkish, because the audience
> is Turkish developers. This page exists so the project can be understood without it.

---

## Supported exchanges

| Package | Market data | WebSocket | Account and orders | NuGet |
|---|---|---|---|---|
| [`TRCrypto.BtcTurk`](src/TRCrypto.BtcTurk/README.md) | ✅ | ✅ | ✅ | [![NuGet](https://img.shields.io/nuget/v/TRCrypto.BtcTurk?style=flat-square&logo=nuget&logoColor=white&label=)](https://www.nuget.org/packages/TRCrypto.BtcTurk) |
| [`TRCrypto.BinanceTR`](src/TRCrypto.BinanceTR/README.md) | ✅ | ✅ | ✅ | [![NuGet](https://img.shields.io/nuget/v/TRCrypto.BinanceTR?style=flat-square&logo=nuget&logoColor=white&label=)](https://www.nuget.org/packages/TRCrypto.BinanceTR) |
| [`TRCrypto.CoinTR`](src/TRCrypto.CoinTR/README.md) | ✅ | ✅ | not yet | [![NuGet](https://img.shields.io/nuget/v/TRCrypto.CoinTR?style=flat-square&logo=nuget&logoColor=white&label=)](https://www.nuget.org/packages/TRCrypto.CoinTR) |
| [`TRCrypto.Paribu`](src/TRCrypto.Paribu/README.md) | ✅ | ✅ | not yet | in development |
| [`TRCrypto.Bitlo`](src/TRCrypto.Bitlo/README.md) | ✅ | ✅ | not yet | in development |

> [!WARNING]
> **Placing and cancelling orders has not been tried live yet.** On BtcTurk and Binance TR,
> signing and the read endpoints are verified against real accounts; endpoints that require a
> real order are not. Try them on a low-balance account first.

**OKX TR needs no separate package.** It uses the same API as global OKX, and `JK.OKX.Net`
works side by side with TRCrypto:
[guide and example, in Turkish](examples/TRCrypto.Examples.OkxTr/README.md)

**Gate TR needs no separate package either.** `GateIo.Net` connects to it once the addresses are
changed: [guide and example, in Turkish](examples/TRCrypto.Examples.GateTr/README.md)

On Binance TR the ticker arrives only over WebSocket, because the exchange does not serve it
over REST without a key. User-specific streams on BtcTurk do not exist yet. Deposits and
withdrawals are deliberately out of scope. What was verified and how:
[docs/DURUM.md](docs/DURUM.md)

---

## Installation

Install the exchange you need; the packages do not depend on each other.

```bash
dotnet add package TRCrypto.BtcTurk
dotnet add package TRCrypto.BinanceTR
dotnet add package TRCrypto.CoinTR
```

The published version is `1.0.1`. A breaking change only ever comes with a major version, and
every package is checked against the previous release before it ships.

---

## Quick start

Market data needs no API key.

```csharp
using TRCrypto.BtcTurk.Clients;

var client = new BtcTurkRestClient();

var result = await client.SpotApi.ExchangeData.GetTickerAsync("BTCTRY");
if (!result.Success)
{
    Console.WriteLine(result.Error);
    return;
}

Console.WriteLine($"BTC/TRY: {result.Data.LastPrice:N0}");
```

### Real-time data

```csharp
var socket = new BtcTurkSocketClient();

var sub = await socket.SpotApi.SubscribeToTickerUpdatesAsync("BTCTRY",
    update => Console.WriteLine(update.Data.LastPrice));
if (!sub.Success)
{
    Console.WriteLine(sub.Error);
    return;
}

// Close the subscription when you are done
await sub.Data.CloseAsync();
```

If the connection drops, the library reconnects and restores the subscriptions.

### Same code, three exchanges

No exchange-specific symbol format appears anywhere in this code:

```csharp
using CryptoExchange.Net.SharedApis;

var symbol = new SharedSymbol(TradingMode.Spot, "BTC", "TRY");

IGetOrderBookRest[] exchanges =
[
    new BtcTurkRestClient().SpotApi.SharedApi,
    new BinanceTRRestClient().SpotApi.SharedApi,
    new CoinTRRestClient().SpotApi.SharedApi
];

foreach (var exchange in exchanges)
{
    var book = await exchange.GetOrderBookAsync(new GetOrderBookRequest(symbol, 5), CancellationToken.None);
    if (book.Success)
        Console.WriteLine($"{exchange.Exchange}: {book.Data.Bids[0].Price:N0}");
}
```

`SharedApi` exposes every operation as its own interface and is recommended for new code.
`SharedClient` is the older, aggregate view of the same object.

---

## Good to know

- **Errors are not thrown.** Check `Success` before touching `Data`. Some exchanges return
  errors inside an HTTP 200; the library turns those into failed results.
- **Reuse the clients.** They are thread safe; do not create one per request. For dependency
  injection there are ready-made methods such as `AddTRCryptoBtcTurk()`.
- **An order that times out is not retried.** It may already exist on the exchange; query its
  status first.
- **Keep the withdrawal permission off.** No feature of the library needs it.

---

## Documentation

All of it is searchable on the
[documentation site](https://erenemrearik.github.io/TRCrypto.Net/), in Turkish.

| Topic | Document |
|---|---|
| Obtaining and storing API keys | [docs/credentials/](docs/credentials/README.md) |
| Status and roadmap | [docs/DURUM.md](docs/DURUM.md) |
| Exchange differences and design decisions | [docs/MIMARI.md](docs/MIMARI.md) |
| Verified endpoint inventories | [docs/vendor/](docs/vendor/) |
| Changelog | [CHANGELOG.md](CHANGELOG.md) |
| Contributing | [CONTRIBUTING.md](CONTRIBUTING.md) |
| Reporting a vulnerability | [SECURITY.md](SECURITY.md) |

---

## Building from source

Requires the .NET 10 SDK.

```bash
dotnet build -c Release
dotnet run --project examples/TRCrypto.Examples.Console     # live check against the exchanges
dotnet run --project examples/TRCrypto.Examples.Dashboard   # live market board, localhost:5180
dotnet run --project examples/TRCrypto.Examples.OkxTr       # side by side with OKX TR
dotnet run --project examples/TRCrypto.Examples.GateTr      # side by side with Gate TR
```

Tests and the secret-scanning hook: [CONTRIBUTING.md](CONTRIBUTING.md)

## Target frameworks

`net8.0` · `net9.0` · `net10.0` · `netstandard2.0` · `netstandard2.1`

## License

[MIT](LICENSE)
