# Free Crypto API for C# and .NET – CoinLore SDK

[![NuGet](https://img.shields.io/nuget/v/CoinLore.CryptoApi.svg)](https://www.nuget.org/packages/CoinLore.CryptoApi)
[![.NET 8+](https://img.shields.io/badge/.NET-8%2B-512BD4.svg)](https://www.nuget.org/packages/CoinLore.CryptoApi)
[![Tests](https://github.com/coinlore/coinlore-crypto-api-dotnet/actions/workflows/tests.yml/badge.svg)](https://github.com/coinlore/coinlore-crypto-api-dotnet/actions/workflows/tests.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/coinlore/coinlore-crypto-api-dotnet/blob/main/LICENSE)
[![API v2](https://img.shields.io/badge/API-v2-orange.svg)](https://www.coinlore.com/cryptocurrency-data-api)
[![API key: not required](https://img.shields.io/badge/API%20key-not%20required-brightgreen.svg)](https://www.coinlore.com/cryptocurrency-data-api)

**Free Crypto API for C# and .NET. 15,000+ cryptocurrencies. 26 endpoints. No API key or registration required for public API access.**

The official .NET SDK for the free [CoinLore Cryptocurrency API](https://www.coinlore.com/cryptocurrency-data-api) (v2). Access live cryptocurrency prices, historical market data, market capitalization, trading volume and advanced crypto analytics for 15,000+ cryptocurrencies, from C#, F# or Visual Basic.

[API documentation](https://www.coinlore.com/cryptocurrency-data-api) · [MCP server for AI assistants](https://www.coinlore.com/crypto-mcp-server) · [CoinLore website](https://www.coinlore.com) · [Changelog](https://github.com/coinlore/coinlore-crypto-api-dotnet/blob/main/CHANGELOG.md) · [Report an issue](https://github.com/coinlore/coinlore-crypto-api-dotnet/issues)

## Installation

```bash
dotnet add package CoinLore.CryptoApi
```

Requires .NET 8 or later. Tested on .NET 8 and .NET 10.

## Quick start

```csharp
using CoinLore.CryptoApi;

using var client = new CoinLoreClient();

// Get Bitcoin and Ethereum prices
var prices = await client.PriceAsync(["bitcoin", "ethereum"]);
Console.WriteLine(prices.Data["bitcoin"].Prices["USD"]);   // 48277.551052632

// Get historical Bitcoin prices: the last 30 daily candles
var candles = await client.OhlcvAsync("90", limit: 30);
Console.WriteLine(candles.Data[0].Close);

// Get technical analysis
var technicals = await client.TechnicalsAsync("90");
Console.WriteLine(technicals.Data.Rating);
```

No API key or configuration required.

Every method returns the API's `Data` and `Meta` (sync times, pagination and sources) as typed records. Coins can be named by slug or symbol in `PriceAsync`, `SearchAsync`, `CompareAsync` and `ConvertAsync`. Other methods take CoinLore's coin ID as a string (Bitcoin is `"90"`, Ethereum `"80"`), which `PriceAsync` and `SearchAsync` return.

Prices, market caps, volumes, supplies and percentage changes arrive from the API as decimal strings and are read into `decimal?`, with no precision lost. Counts, ranks, scores and analytics such as returns, volatility and indicator values are `int` or `double?`. A field the API leaves out or sends as null is null.

## Features

- **Live cryptocurrency prices**: Bitcoin, Ethereum, Solana and thousands of altcoins, in USD, BTC and 10+ fiat currencies.
- **Historical market data**: daily OHLCV candles, price history and sparklines.
- **Technical analysis**: RSI, indicators and daily technical ratings.
- **Price predictions**: short-term and long-term model-based forecasts.
- **Exchange data**: trading pairs, volumes, liquidity ratings and market information.
- **Crypto market analytics**: market dominance, the Fear & Greed Index, sectors, performance comparisons and cryptocurrency screening.
- **Zero runtime dependencies**: built on `HttpClient` and `System.Text.Json` from .NET itself.
- **Decimal precision**: prices as `decimal`, exactly as the API sends them.
- **Typed and async**: records for every response, `CancellationToken` on every call, and `IAsyncEnumerable` for pagination.
- **Reliable requests**: automatic retries and typed exceptions.
- **Thread-safe**: create one client and share it, or register it as a singleton.

## Endpoint coverage

| Category | Features |
| --- | --- |
| Cryptocurrency prices | Live quotes, market caps, trading volumes, prices in 10+ fiat currencies, conversion |
| Historical data | Daily OHLCV candles, intraday prices for the last 24 hours, sparklines |
| Technical analysis | RSI, MACD, moving averages and daily technical ratings |
| Price predictions | Short-term and long-term forecasts |
| Market analytics | Fear & Greed Index, market dominance, top gainers and losers |
| Research tools | Screener, coin comparisons, performance and volatility |
| Exchange data | Trading pairs, liquidity ratings, exchange information |
| Asset discovery | Search by name, symbol or contract address, sectors, asset directory |

## Use cases

- Cryptocurrency portfolio trackers and dashboards
- ASP.NET Core APIs and Blazor apps that show crypto prices
- Trading bots and quantitative research
- Cryptocurrency price alerts and market monitoring
- Unity games and .NET MAUI apps with crypto data
- Discord and Telegram crypto bots
- AI agents and cryptocurrency research applications
- Cryptocurrency screeners and market research tools

## AI assistants (MCP)

Working with an AI assistant or agent instead of code? The free [CoinLore MCP server](https://www.coinlore.com/crypto-mcp-server) connects Claude, Cursor, VS Code and other Model Context Protocol clients to the same market data, with 27 read-only tools and no API key. Add this server URL to your client:

```
https://mcp.coinlore.com/mcp
```

See the [MCP server documentation](https://www.coinlore.com/crypto-mcp-server) for setup in each client.

## Examples

```csharp
// Prices by slug, symbol or ID, in several currencies
await client.PriceAsync(["bitcoin", "eth", "90"], vs: ["usd", "eur"], include: ["change_24h"]);

// Full quotes: price, market cap, volume, supply and 1h/24h/7d changes
await client.TickerAsync(["90", "80"]);

// Find a coin by name or token contract address
await client.SearchAsync("solana");
await client.SearchAsync("0xdac17f958d2ee523a2206206994597c13d831ec7");

// Every coin's quote, 100 per request
await foreach (var quote in client.EnumerateTickersAsync())
{
    Console.WriteLine($"{quote.Rank} {quote.Symbol} {quote.PriceUsd}");
}

// Daily candles, newest first, and the last 24 hours of prices
await client.OhlcvAsync("90", limit: 30);
await client.HistoryAsync("90", interval: "30m");

// Coin details, markets, technicals, forecast and liquidity
await client.CoinInfoAsync("90");
await client.MarketsAsync("90");
await client.TechnicalsAsync("90");   // daily rating: strong_buy ... strong_sell
await client.ForecastAsync("90");     // model projections, not guaranteed prices
await client.LiquidityAsync("90");    // rating and data quality

// Compare coins and convert amounts
await client.CompareAsync(["90", "ethereum"], days: 90);
await client.ConvertAsync("bitcoin", "EUR", amount: 0.25m);

// Market overview
await client.GlobalMarketAsync();
await client.FearAndGreedAsync();
await client.MoversAsync("24h");

// Oversold large caps with a bullish rating
var filters = new ScreenerOptions { MaxRsi = 30, MinMarketCap = 1e9, Rating = "bullish" };
await foreach (var coin in client.EnumerateScreenerAsync(filters))
{
    Console.WriteLine($"{coin.Symbol} {coin.Rsi14}");
}
```

With dependency injection, register one client for the whole app:

```csharp
builder.Services.AddSingleton(new CoinLoreClient(new CoinLoreClientOptions { UserAgent = "my-app/1.0" }));
```

## Methods

| Method | Route |
| --- | --- |
| `PriceAsync(ids, vs, include)` | `/api/v2/price/` |
| `SearchAsync(query, includeMarket)` | `/api/v2/search/` |
| `AssetsAsync()` | `/api/v2/assets/` |
| `TickerAsync(ids, currency, currencies)` | `/api/v2/ticker/` |
| `TickersAsync(start, limit, currency, currencies)`, `EnumerateTickersAsync(...)` | `/api/v2/tickers/` |
| `CoinInfoAsync(coinId)` | `/api/v2/coin/info/` |
| `OhlcvAsync(coinId, limit)` | `/api/v2/coin/ohlcv/` |
| `HistoryAsync(coinId, interval, limit)` | `/api/v2/coin/history/` |
| `SparklinesAsync(ids, period)` | `/api/v2/sparklines/` |
| `MarketsAsync(coinId)` | `/api/v2/coin/markets/` |
| `TechnicalsAsync(coinId)` | `/api/v2/coin/technicals/` |
| `ForecastAsync(coinId)` | `/api/v2/coin/forecast/` |
| `LiquidityAsync(coinId)` | `/api/v2/coin/liquidity/` |
| `PerformanceAsync(coinId)` | `/api/v2/performance/` |
| `SocialStatsAsync(coinId)` | `/api/v2/coin/social_stats/` |
| `CompareAsync(ids, days)` | `/api/v2/compare/` |
| `CurrenciesAsync()` | `/api/v2/currencies/` |
| `ConvertAsync(from, to, amount)` | `/api/v2/convert/` |
| `SectorsAsync()` | `/api/v2/sectors/` |
| `SectorAsync(sectorId, start, limit)`, `EnumerateSectorAsync(sectorId)` | `/api/v2/sector/` |
| `ExchangesAsync()` | `/api/v2/exchanges/` |
| `ExchangeAsync(exchangeId)` | `/api/v2/exchange/` |
| `GlobalMarketAsync()` | `/api/v2/global/` |
| `FearAndGreedAsync()` | `/api/v2/fear-and-greed/` |
| `MoversAsync(sort)` | `/api/v2/movers/` |
| `ScreenerAsync(options)`, `EnumerateScreenerAsync(options)` | `/api/v2/screener/` |

Every method takes an optional `CancellationToken` last. `SocialStatsAsync`, `CompareAsync` and `ExchangeAsync` return their data as `JsonElement`.

`GetAsync<T>(path, parameters)` calls any v2 route, including ones added after this release; use `JsonElement` for `T` to read it untyped. `GetCsvAsync(path, parameters)` returns CSV text from routes that support it (`price`, `tickers`, `coin/ohlcv`, `coin/history`):

```csharp
var info = await client.GetAsync<JsonElement>("coin/info", new Dictionary<string, string?> { ["id"] = "90" });
var csv = await client.GetCsvAsync("coin/ohlcv", new Dictionary<string, string?> { ["coin"] = "90", ["limit"] = "365" });
```

## Errors

Every exception extends `CoinLoreException`.

```csharp
try
{
    await client.ForecastAsync("12345");
}
catch (NotFoundException e)
{
    Console.WriteLine(e.ErrorCode);   // coin_not_found or forecast_not_available
}
catch (CoinLoreException e)
{
    Console.WriteLine($"Request failed: {e.Message}");
}
```

| Exception | When |
| --- | --- |
| `InvalidParameterException` | HTTP 400, a missing or invalid parameter |
| `NotFoundException` | HTTP 404: unknown coin, exchange or sector, or no data such as `technicals_not_available` |
| `RateLimitException` | HTTP 429 |
| `DataUnavailableException` | HTTP 503, data temporarily unavailable |
| `ServerException` | Other HTTP 5xx |
| `ApiException` | Base of the above; has `StatusCode`, `ErrorCode` and `Body` |
| `ConnectionException` | The API could not be reached or did not answer in time; `IsTimeout` tells which |
| `CoinLoreException` | Base of every exception here |

Network errors and HTTP 429, 502, 503 and 504 responses are retried twice with backoff, following `Retry-After` when sent. Other errors are thrown at once. Cancelling your `CancellationToken` throws `OperationCanceledException`, as usual in .NET.

## Data freshness and fair use

Prices are refreshed every few minutes, not tick by tick, and responses can be cached briefly on the way to you. Quote responses include `Meta.SyncedAt`, the time of the price snapshot they come from. Daily data such as OHLCV candles, technical ratings and forecasts update once a day.

The public API has no monthly request quotas. Fair-use and rate limits may apply: keep to around one request per second, cache results you reuse, and avoid polling the same route more often than the data changes. Requests that hit a rate limit throw `RateLimitException` after the client's automatic retries.

## Options

```csharp
using var client = new CoinLoreClient(new CoinLoreClientOptions
{
    BaseUrl = "https://api.coinlore.net",   // the default
    Timeout = TimeSpan.FromSeconds(10),     // per attempt
    MaxRetries = 2,                         // 0 disables retries
    UserAgent = "my-app/1.0",
});
```

Requests go to the official API host, `https://api.coinlore.net`. Change `BaseUrl` only to route requests through your own proxy or mirror. The second constructor argument accepts your own `HttpClient`, such as one from `IHttpClientFactory` or with a proxy; the client then leaves disposing it to you.

## Development

```bash
dotnet test                                                        # unit tests
COINLORE_LIVE=1 dotnet test -- --filter-class CoinLore.CryptoApi.Tests.LiveTests # calls the real API
dotnet pack src/CoinLore.CryptoApi -c Release -o artifacts
```

## License

MIT
