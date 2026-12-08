# Changelog

## 1.0.0

First release, for the CoinLore API v2. NuGet package `CoinLore.CryptoApi`.

- `CoinLoreClient` with async methods for every v2 route, including forecasts, liquidity, technicals, screener, compare, sectors and fear and greed.
- Typed records for every response, with prices, volumes and supplies as exact `decimal`.
- No dependencies beyond .NET itself. .NET 8 or later.
- Typed exceptions for API error codes, retries for temporary failures, `CancellationToken` support, and `IAsyncEnumerable` for paginated routes.
