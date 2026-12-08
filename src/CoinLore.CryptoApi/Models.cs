using System.Text.Json;
using System.Text.Json.Serialization;

namespace CoinLore.CryptoApi;

// Shapes of the API v2 responses. Prices, volumes, supplies and percentage changes are decimal
// strings in the API and decimal? here. A field the API leaves out or sends as null is null.

/// <summary>A v2 API response: the route's data and its metadata, such as sync times and pagination.</summary>
public sealed record ApiResponse<TData, TMeta>
{
    /// <summary>The route's data.</summary>
    [JsonPropertyName("data")] public TData Data { get; init; } = default!;

    /// <summary>Metadata such as <c>synced_at</c>, pagination and sources.</summary>
    [JsonPropertyName("meta")] public TMeta Meta { get; init; } = default!;
}

/// <summary>A coin's market data, as returned by ticker, tickers, sector and movers.</summary>
public record Quote
{
    /// <summary>CoinLore's coin ID, such as "90" for Bitcoin.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>Ticker symbol, such as BTC.</summary>
    [JsonPropertyName("symbol")] public string? Symbol { get; init; }
    /// <summary>Display name.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }
    /// <summary>URL slug, such as bitcoin.</summary>
    [JsonPropertyName("nameid")] public string? NameId { get; init; }
    /// <summary>Rank by market cap.</summary>
    [JsonPropertyName("rank")] public int? Rank { get; init; }
    /// <summary>Price in USD.</summary>
    [JsonPropertyName("price_usd")] public decimal? PriceUsd { get; init; }
    /// <summary>Price in BTC.</summary>
    [JsonPropertyName("price_btc")] public decimal? PriceBtc { get; init; }
    /// <summary>Price change over 1 hour, in percent.</summary>
    [JsonPropertyName("percent_change_1h")] public decimal? PercentChange1h { get; init; }
    /// <summary>Price change over 24 hours, in percent.</summary>
    [JsonPropertyName("percent_change_24h")] public decimal? PercentChange24h { get; init; }
    /// <summary>Price change over 7 days, in percent.</summary>
    [JsonPropertyName("percent_change_7d")] public decimal? PercentChange7d { get; init; }
    /// <summary>Market cap in USD.</summary>
    [JsonPropertyName("market_cap_usd")] public decimal? MarketCapUsd { get; init; }
    /// <summary>24-hour trading volume in USD.</summary>
    [JsonPropertyName("volume_24h_usd")] public decimal? Volume24hUsd { get; init; }
    /// <summary>Circulating supply.</summary>
    [JsonPropertyName("circulating_supply")] public decimal? CirculatingSupply { get; init; }
    /// <summary>Total supply.</summary>
    [JsonPropertyName("total_supply")] public decimal? TotalSupply { get; init; }
    /// <summary>Maximum supply, or null when unlimited or unknown.</summary>
    [JsonPropertyName("max_supply")] public decimal? MaxSupply { get; init; }
    /// <summary>Price in the requested <c>currency</c>.</summary>
    [JsonPropertyName("price")] public decimal? Price { get; init; }
    /// <summary>Market cap in the requested <c>currency</c>.</summary>
    [JsonPropertyName("market_cap")] public decimal? MarketCap { get; init; }
    /// <summary>24-hour volume in the requested <c>currency</c>.</summary>
    [JsonPropertyName("volume_24h")] public decimal? Volume24h { get; init; }
    /// <summary>Prices in the requested <c>currencies</c>, keyed by uppercase code.</summary>
    [JsonPropertyName("prices")] public Dictionary<string, decimal?>? Prices { get; init; }
}

/// <summary>Metadata of quote lists. Pagination fields are set by paged routes.</summary>
public sealed record QuoteMeta
{
    /// <summary>Time of the price snapshot, ISO 8601.</summary>
    [JsonPropertyName("synced_at")] public string? SyncedAt { get; init; }
    /// <summary>Offset of this page.</summary>
    [JsonPropertyName("start")] public int? Start { get; init; }
    /// <summary>Page size.</summary>
    [JsonPropertyName("limit")] public int? Limit { get; init; }
    /// <summary>Total number of results.</summary>
    [JsonPropertyName("total")] public int? Total { get; init; }
    /// <summary>Start of the next page, or null at the end.</summary>
    [JsonPropertyName("next_start")] public int? NextStart { get; init; }
    /// <summary>The requested currency.</summary>
    [JsonPropertyName("currency")] public string? Currency { get; init; }
    /// <summary>The requested currency's rate per USD.</summary>
    [JsonPropertyName("rate_per_usd")] public decimal? RatePerUsd { get; init; }
    /// <summary>The sector, for sector pages.</summary>
    [JsonPropertyName("sector")] public Sector? Sector { get; init; }
    /// <summary>Sort field, for the screener.</summary>
    [JsonPropertyName("sort")] public string? Sort { get; init; }
    /// <summary>Sort order, for the screener.</summary>
    [JsonPropertyName("order")] public string? Order { get; init; }
}

/// <summary>One coin's prices, keyed by uppercase currency code.</summary>
public sealed record PriceEntry
{
    /// <summary>CoinLore's coin ID.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>Ticker symbol.</summary>
    [JsonPropertyName("symbol")] public string? Symbol { get; init; }
    /// <summary>Display name.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }
    /// <summary>URL slug.</summary>
    [JsonPropertyName("nameid")] public string? NameId { get; init; }
    /// <summary>Prices keyed by uppercase currency code, such as USD.</summary>
    [JsonPropertyName("prices")] public Dictionary<string, decimal?> Prices { get; init; } = new();
    /// <summary>Market caps, when <c>include</c> has market_cap.</summary>
    [JsonPropertyName("market_cap")] public Dictionary<string, decimal?>? MarketCap { get; init; }
    /// <summary>24-hour volumes, when <c>include</c> has volume_24h.</summary>
    [JsonPropertyName("volume_24h")] public Dictionary<string, decimal?>? Volume24h { get; init; }
    /// <summary>24-hour change in percent, when <c>include</c> has change_24h.</summary>
    [JsonPropertyName("percent_change_24h")] public decimal? PercentChange24h { get; init; }
}

/// <summary>Metadata of price. <see cref="NotFound"/> lists identifiers that matched no coin.</summary>
public sealed record PriceMeta
{
    /// <summary>Time of the price snapshot.</summary>
    [JsonPropertyName("synced_at")] public string? SyncedAt { get; init; }
    /// <summary>The currencies returned.</summary>
    [JsonPropertyName("vs")] public List<string> Vs { get; init; } = new();
    /// <summary>Identifiers that matched no coin.</summary>
    [JsonPropertyName("not_found")] public List<string> NotFound { get; init; } = new();
}

/// <summary>A token contract address on a chain.</summary>
public sealed record Contract
{
    /// <summary>The chain, such as ethereum.</summary>
    [JsonPropertyName("chain")] public string? Chain { get; init; }
    /// <summary>The contract address.</summary>
    [JsonPropertyName("address")] public string? Address { get; init; }
}

/// <summary>A coin found by search.</summary>
public sealed record SearchResult
{
    /// <summary>CoinLore's coin ID.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>Ticker symbol.</summary>
    [JsonPropertyName("symbol")] public string? Symbol { get; init; }
    /// <summary>Display name.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }
    /// <summary>URL slug.</summary>
    [JsonPropertyName("nameid")] public string? NameId { get; init; }
    /// <summary>Rank by market cap.</summary>
    [JsonPropertyName("rank")] public int? Rank { get; init; }
    /// <summary>Logo URL.</summary>
    [JsonPropertyName("logo")] public string? Logo { get; init; }
    /// <summary>coin or token.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }
    /// <summary>Price in USD, with includeMarket.</summary>
    [JsonPropertyName("price_usd")] public decimal? PriceUsd { get; init; }
    /// <summary>24-hour change in percent, with includeMarket.</summary>
    [JsonPropertyName("percent_change_24h")] public decimal? PercentChange24h { get; init; }
    /// <summary>Unix time of the price, with includeMarket.</summary>
    [JsonPropertyName("updated_at")] public long? UpdatedAt { get; init; }
    /// <summary>Contract addresses, when found by address.</summary>
    [JsonPropertyName("contracts")] public List<Contract>? Contracts { get; init; }
}

/// <summary>An entry of the asset directory.</summary>
public sealed record Asset
{
    /// <summary>CoinLore's coin ID.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>Ticker symbol.</summary>
    [JsonPropertyName("symbol")] public string? Symbol { get; init; }
    /// <summary>Display name.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }
    /// <summary>URL slug.</summary>
    [JsonPropertyName("nameid")] public string? NameId { get; init; }
    /// <summary>Rank by market cap.</summary>
    [JsonPropertyName("rank")] public int? Rank { get; init; }
}

/// <summary>A coin's details.</summary>
public sealed record CoinInfo
{
    /// <summary>CoinLore's coin ID.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>Ticker symbol.</summary>
    [JsonPropertyName("symbol")] public string? Symbol { get; init; }
    /// <summary>Display name.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }
    /// <summary>URL slug.</summary>
    [JsonPropertyName("nameid")] public string? NameId { get; init; }
    /// <summary>Rank by market cap.</summary>
    [JsonPropertyName("rank")] public int? Rank { get; init; }
    /// <summary>Logo URL.</summary>
    [JsonPropertyName("logo")] public string? Logo { get; init; }
    /// <summary>Official website.</summary>
    [JsonPropertyName("website")] public string? Website { get; init; }
    /// <summary>Twitter / X account.</summary>
    [JsonPropertyName("twitter")] public string? Twitter { get; init; }
    /// <summary>Block explorer.</summary>
    [JsonPropertyName("explorer")] public string? Explorer { get; init; }
    /// <summary>Token contracts.</summary>
    [JsonPropertyName("contracts")] public List<Contract>? Contracts { get; init; }
    /// <summary>All-time high in USD.</summary>
    [JsonPropertyName("ath")] public decimal? Ath { get; init; }
    /// <summary>Date of the all-time high.</summary>
    [JsonPropertyName("ath_date")] public string? AthDate { get; init; }
    /// <summary>Circulating supply.</summary>
    [JsonPropertyName("circulating_supply")] public decimal? CirculatingSupply { get; init; }
    /// <summary>Total supply.</summary>
    [JsonPropertyName("total_supply")] public decimal? TotalSupply { get; init; }
    /// <summary>Maximum supply.</summary>
    [JsonPropertyName("max_supply")] public decimal? MaxSupply { get; init; }
    /// <summary>Launch date, when known.</summary>
    [JsonPropertyName("startdate")] public string? StartDate { get; init; }
    /// <summary>Platform chain for tokens, when known.</summary>
    [JsonPropertyName("platform")] public string? Platform { get; init; }
    /// <summary>The coin's sector IDs.</summary>
    [JsonPropertyName("sector_ids")] public List<string>? SectorIds { get; init; }
    /// <summary>First recorded price in USD.</summary>
    [JsonPropertyName("first_price")] public decimal? FirstPrice { get; init; }
    /// <summary>Date of the first recorded price.</summary>
    [JsonPropertyName("first_price_date")] public string? FirstPriceDate { get; init; }
}

/// <summary>A daily USD OHLCV candle.</summary>
public sealed record Candle
{
    /// <summary>The day, ISO 8601.</summary>
    [JsonPropertyName("time")] public string? Time { get; init; }
    /// <summary>Opening price.</summary>
    [JsonPropertyName("open")] public decimal? Open { get; init; }
    /// <summary>Highest price.</summary>
    [JsonPropertyName("high")] public decimal? High { get; init; }
    /// <summary>Lowest price.</summary>
    [JsonPropertyName("low")] public decimal? Low { get; init; }
    /// <summary>Closing price.</summary>
    [JsonPropertyName("close")] public decimal? Close { get; init; }
    /// <summary>Volume in USD.</summary>
    [JsonPropertyName("volume")] public decimal? Volume { get; init; }
}

/// <summary>A USD price at a time.</summary>
public sealed record PricePoint
{
    /// <summary>The time, ISO 8601.</summary>
    [JsonPropertyName("time")] public string? Time { get; init; }
    /// <summary>Price in USD.</summary>
    [JsonPropertyName("price")] public decimal? Price { get; init; }
}

/// <summary>The sparklines response, keyed by each identifier as given.</summary>
public sealed record SparklinesResponse
{
    /// <summary>The period, such as 7d.</summary>
    [JsonPropertyName("period")] public string? Period { get; init; }
    /// <summary>Seconds between points.</summary>
    [JsonPropertyName("interval_seconds")] public int IntervalSeconds { get; init; }
    /// <summary>Unix time of the first point.</summary>
    [JsonPropertyName("start_at")] public long StartAt { get; init; }
    /// <summary>Always USD.</summary>
    [JsonPropertyName("currency")] public string? Currency { get; init; }
    /// <summary>Series keyed by each identifier as given.</summary>
    [JsonPropertyName("data")] public Dictionary<string, Sparkline> Data { get; init; } = new();
    /// <summary>Metadata.</summary>
    [JsonPropertyName("meta")] public JsonElement Meta { get; init; }
}

/// <summary>A USD price series. A null entry is a gap.</summary>
public sealed record Sparkline
{
    /// <summary>CoinLore's coin ID.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>Prices from <see cref="SparklinesResponse.StartAt"/>, one per interval.</summary>
    [JsonPropertyName("prices")] public List<double?> Prices { get; init; } = new();
}

/// <summary>A trading pair of a coin.</summary>
public sealed record Market
{
    /// <summary>Exchange name.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }
    /// <summary>Base symbol.</summary>
    [JsonPropertyName("base")] public string? Base { get; init; }
    /// <summary>Quote symbol.</summary>
    [JsonPropertyName("quote")] public string? QuoteSymbol { get; init; }
    /// <summary>Price in the quote currency.</summary>
    [JsonPropertyName("price")] public decimal? Price { get; init; }
    /// <summary>Price in USD.</summary>
    [JsonPropertyName("price_usd")] public decimal? PriceUsd { get; init; }
    /// <summary>Volume in the base currency.</summary>
    [JsonPropertyName("volume")] public decimal? Volume { get; init; }
    /// <summary>Volume in USD.</summary>
    [JsonPropertyName("volume_usd")] public decimal? VolumeUsd { get; init; }
    /// <summary>Last update.</summary>
    [JsonPropertyName("time")] public string? Time { get; init; }
}

/// <summary>Counts of bullish, neutral and bearish signals.</summary>
public sealed record SignalCounts
{
    /// <summary>Bullish signals.</summary>
    [JsonPropertyName("bullish")] public int Bullish { get; init; }
    /// <summary>Neutral signals.</summary>
    [JsonPropertyName("neutral")] public int Neutral { get; init; }
    /// <summary>Bearish signals.</summary>
    [JsonPropertyName("bearish")] public int Bearish { get; init; }
}

/// <summary>A coin's daily technical rating: strong_buy, buy, neutral, sell or strong_sell.</summary>
public sealed record Technicals
{
    /// <summary>CoinLore's coin ID.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>The interval, such as 1d.</summary>
    [JsonPropertyName("interval")] public string? Interval { get; init; }
    /// <summary>strong_buy, buy, neutral, sell or strong_sell.</summary>
    [JsonPropertyName("rating")] public string? Rating { get; init; }
    /// <summary>Signal counts.</summary>
    [JsonPropertyName("signals")] public SignalCounts? Signals { get; init; }
    /// <summary>Indicators such as rsi_14, macd, sma_50, sma_200, ema_20 and adx_14.</summary>
    [JsonPropertyName("indicators")] public Dictionary<string, double?> Indicators { get; init; } = new();
    /// <summary>Unix time of the rating.</summary>
    [JsonPropertyName("updated_at")] public long UpdatedAt { get; init; }
}

/// <summary>A low-high price range.</summary>
public sealed record PriceRange
{
    /// <summary>Low end.</summary>
    [JsonPropertyName("low")] public decimal? Low { get; init; }
    /// <summary>High end.</summary>
    [JsonPropertyName("high")] public decimal? High { get; init; }
}

/// <summary>Short-term forecast.</summary>
public sealed record ShortTermForecast
{
    /// <summary>Projected price tomorrow.</summary>
    [JsonPropertyName("tomorrow")] public decimal? Tomorrow { get; init; }
    /// <summary>Projected price in 7 days.</summary>
    [JsonPropertyName("7d")] public decimal? Days7 { get; init; }
    /// <summary>Projected 7-day range.</summary>
    [JsonPropertyName("7d_range")] public PriceRange? Range7d { get; init; }
}

/// <summary>CoinLore's model price projections. They are model output, not guaranteed prices.</summary>
public sealed record Forecast
{
    /// <summary>CoinLore's coin ID.</summary>
    [JsonPropertyName("coin_id")] public string? CoinId { get; init; }
    /// <summary>Ticker symbol.</summary>
    [JsonPropertyName("symbol")] public string? Symbol { get; init; }
    /// <summary>Always USD.</summary>
    [JsonPropertyName("currency")] public string? Currency { get; init; }
    /// <summary>Tomorrow and 7-day projections.</summary>
    [JsonPropertyName("short_term")] public ShortTermForecast? ShortTerm { get; init; }
    /// <summary>Projections keyed by year, such as "2030".</summary>
    [JsonPropertyName("long_term")] public Dictionary<string, decimal?>? LongTerm { get; init; }
}

/// <summary>Metadata of forecast.</summary>
public sealed record ForecastMeta
{
    /// <summary>The model version.</summary>
    [JsonPropertyName("model_version")] public string? ModelVersion { get; init; }
    /// <summary>When the forecast was made.</summary>
    [JsonPropertyName("generated_at")] public string? GeneratedAt { get; init; }
    /// <summary>The forecast disclaimer.</summary>
    [JsonPropertyName("disclaimer")] public string? Disclaimer { get; init; }
    /// <summary>The forecast page on coinlore.com.</summary>
    [JsonPropertyName("source_url")] public string? SourceUrl { get; init; }
}

/// <summary>Liquidity rating and market counts.</summary>
public sealed record LiquidityRating
{
    /// <summary>high, medium, low, very_low or none.</summary>
    [JsonPropertyName("rating")] public string? Rating { get; init; }
    /// <summary>Exchanges with recent trades.</summary>
    [JsonPropertyName("active_exchanges")] public int ActiveExchanges { get; init; }
    /// <summary>Pairs with recent trades.</summary>
    [JsonPropertyName("active_pairs")] public int ActivePairs { get; init; }
}

/// <summary>Freshness of a coin's market data.</summary>
public sealed record DataQuality
{
    /// <summary>normal, warning, stale or no_data.</summary>
    [JsonPropertyName("status")] public string? Status { get; init; }
    /// <summary>Whether the data is stale.</summary>
    [JsonPropertyName("is_stale")] public bool IsStale { get; init; }
}

/// <summary>A coin's liquidity rating and data quality.</summary>
public sealed record Liquidity
{
    /// <summary>CoinLore's coin ID.</summary>
    [JsonPropertyName("coin_id")] public string? CoinId { get; init; }
    /// <summary>Ticker symbol.</summary>
    [JsonPropertyName("symbol")] public string? Symbol { get; init; }
    /// <summary>Rating and counts.</summary>
    [JsonPropertyName("liquidity")] public LiquidityRating? Rating { get; init; }
    /// <summary>Data freshness.</summary>
    [JsonPropertyName("data_quality")] public DataQuality? DataQuality { get; init; }
}

/// <summary>Metadata of liquidity.</summary>
public sealed record LiquidityMeta
{
    /// <summary>When the data was computed.</summary>
    [JsonPropertyName("data_as_of")] public string? DataAsOf { get; init; }
    /// <summary>The coin page on coinlore.com.</summary>
    [JsonPropertyName("source_url")] public string? SourceUrl { get; init; }
}

/// <summary>A coin's returns and risk measures, in percent.</summary>
public sealed record Performance
{
    /// <summary>CoinLore's coin ID.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>Returns keyed by 7d, 30d, 90d, 1y and ytd.</summary>
    [JsonPropertyName("returns")] public Dictionary<string, double?> Returns { get; init; } = new();
    /// <summary>Distance below the all-time high.</summary>
    [JsonPropertyName("ath_drawdown_pct")] public double? AthDrawdownPct { get; init; }
    /// <summary>Annualized 30-day volatility.</summary>
    [JsonPropertyName("volatility_30d_annualized_pct")] public double? Volatility30dAnnualizedPct { get; init; }
    /// <summary>Time of the price used.</summary>
    [JsonPropertyName("price_synced_at")] public string? PriceSyncedAt { get; init; }
    /// <summary>Last daily close used.</summary>
    [JsonPropertyName("closes_through")] public string? ClosesThrough { get; init; }
}

/// <summary>The result of convert.</summary>
public sealed record Conversion
{
    /// <summary>The source coin.</summary>
    [JsonPropertyName("from")] public JsonElement From { get; init; }
    /// <summary>The target coin or currency.</summary>
    [JsonPropertyName("to")] public JsonElement To { get; init; }
    /// <summary>The amount converted.</summary>
    [JsonPropertyName("amount")] public decimal? Amount { get; init; }
    /// <summary>The result.</summary>
    [JsonPropertyName("converted_amount")] public decimal? ConvertedAmount { get; init; }
    /// <summary>Units of <see cref="To"/> per unit of <see cref="From"/>.</summary>
    [JsonPropertyName("rate")] public decimal? Rate { get; init; }
}

/// <summary>A supported currency and its rate per USD.</summary>
public sealed record Currency
{
    /// <summary>Currency code, such as EUR.</summary>
    [JsonPropertyName("code")] public string Code { get; init; } = "";
    /// <summary>Units per USD.</summary>
    [JsonPropertyName("rate_per_usd")] public decimal? RatePerUsd { get; init; }
}

/// <summary>A group of coins, such as defi, with its totals.</summary>
public sealed record Sector
{
    /// <summary>Sector ID.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>Display name.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }
    /// <summary>Member count.</summary>
    [JsonPropertyName("coins")] public int Coins { get; init; }
    /// <summary>Total market cap in USD.</summary>
    [JsonPropertyName("market_cap")] public double? MarketCap { get; init; }
    /// <summary>Total 24-hour volume in USD.</summary>
    [JsonPropertyName("volume_24h")] public double? Volume24h { get; init; }
    /// <summary>24-hour change in percent.</summary>
    [JsonPropertyName("change_24h")] public double? Change24h { get; init; }
}

/// <summary>An entry of the exchange directory.</summary>
public sealed record Exchange
{
    /// <summary>Exchange ID.</summary>
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    /// <summary>Display name.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }
    /// <summary>URL slug.</summary>
    [JsonPropertyName("name_id")] public string? NameId { get; init; }
    /// <summary>24-hour volume in USD.</summary>
    [JsonPropertyName("volume_usd")] public decimal? VolumeUsd { get; init; }
    /// <summary>Pairs with recent trades.</summary>
    [JsonPropertyName("active_pairs")] public int ActivePairs { get; init; }
    /// <summary>Website.</summary>
    [JsonPropertyName("url")] public string? Url { get; init; }
    /// <summary>Country.</summary>
    [JsonPropertyName("country")] public string? Country { get; init; }
}

/// <summary>Total market cap and volume, dominance and 24-hour changes.</summary>
public sealed record GlobalMarket
{
    /// <summary>Number of coins.</summary>
    [JsonPropertyName("coins_count")] public int CoinsCount { get; init; }
    /// <summary>Number of active markets.</summary>
    [JsonPropertyName("active_markets")] public int ActiveMarkets { get; init; }
    /// <summary>Total market cap in USD.</summary>
    [JsonPropertyName("total_mcap")] public decimal? TotalMcap { get; init; }
    /// <summary>Total 24-hour volume in USD.</summary>
    [JsonPropertyName("total_volume")] public decimal? TotalVolume { get; init; }
    /// <summary>Bitcoin dominance in percent.</summary>
    [JsonPropertyName("btc_d")] public decimal? BtcDominance { get; init; }
    /// <summary>Ethereum dominance in percent.</summary>
    [JsonPropertyName("eth_d")] public decimal? EthDominance { get; init; }
    /// <summary>24-hour market cap change in percent.</summary>
    [JsonPropertyName("mcap_change")] public decimal? McapChange { get; init; }
    /// <summary>24-hour volume change in percent.</summary>
    [JsonPropertyName("volume_change")] public decimal? VolumeChange { get; init; }
    /// <summary>Average 24-hour price change in percent.</summary>
    [JsonPropertyName("avg_change_percent")] public decimal? AvgChangePercent { get; init; }
    /// <summary>All-time high of total volume.</summary>
    [JsonPropertyName("volume_ath")] public decimal? VolumeAth { get; init; }
    /// <summary>All-time high of total market cap.</summary>
    [JsonPropertyName("mcap_ath")] public decimal? McapAth { get; init; }
}

/// <summary>The Crypto Fear &amp; Greed Index, 0 to 100.</summary>
public sealed record FearAndGreed
{
    /// <summary>0 (extreme fear) to 100 (extreme greed).</summary>
    [JsonPropertyName("value")] public int Value { get; init; }
    /// <summary>Such as Fear or Greed.</summary>
    [JsonPropertyName("classification")] public string? Classification { get; init; }
    /// <summary>When the index was observed.</summary>
    [JsonPropertyName("observed_at")] public string? ObservedAt { get; init; }
}

/// <summary>The biggest winners and losers.</summary>
public sealed record Movers
{
    /// <summary>Biggest gainers.</summary>
    [JsonPropertyName("winners")] public List<Quote> Winners { get; init; } = new();
    /// <summary>Biggest losers.</summary>
    [JsonPropertyName("losers")] public List<Quote> Losers { get; init; } = new();
}

/// <summary>A coin matching the screener filters.</summary>
public sealed record ScreenerRow : Quote
{
    /// <summary>24-hour volume change in percent.</summary>
    [JsonPropertyName("volume_change_24h")] public decimal? VolumeChange24h { get; init; }
    /// <summary>The coin's sector IDs.</summary>
    [JsonPropertyName("sector_ids")] public List<string>? SectorIds { get; init; }
    /// <summary>Daily RSI(14).</summary>
    [JsonPropertyName("rsi_14")] public double? Rsi14 { get; init; }
    /// <summary>Daily technical rating.</summary>
    [JsonPropertyName("rating")] public string? Rating { get; init; }
    /// <summary>Unix time of the technical data.</summary>
    [JsonPropertyName("technical_updated_at")] public long? TechnicalUpdatedAt { get; init; }
}

/// <summary>Filters of the screener. Bounds are inclusive; null leaves a filter out.</summary>
public sealed record ScreenerOptions
{
    /// <summary>Minimum daily RSI(14).</summary>
    public double? MinRsi { get; init; }
    /// <summary>Maximum daily RSI(14).</summary>
    public double? MaxRsi { get; init; }
    /// <summary>Minimum 24-hour volume in USD.</summary>
    public double? MinVolume { get; init; }
    /// <summary>Minimum market cap in USD.</summary>
    public double? MinMarketCap { get; init; }
    /// <summary>A sector ID from sectors.</summary>
    public string? Category { get; init; }
    /// <summary>bullish, bearish, or an exact daily rating such as neutral.</summary>
    public string? Rating { get; init; }
    /// <summary>market_cap (default), volume, volume_change or rsi.</summary>
    public string? Sort { get; init; }
    /// <summary>desc (default) or asc.</summary>
    public string? Order { get; init; }
    /// <summary>Offset of the first result.</summary>
    public int Start { get; init; }
    /// <summary>Page size. Default 20 for one page, 100 when enumerating.</summary>
    public int? Limit { get; init; }
}
