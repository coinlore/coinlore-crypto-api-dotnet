using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using System.Security.Authentication;
using System.Text;
using System.Text.Json;

namespace CoinLore.CryptoApi;

/// <summary>Settings of a <see cref="CoinLoreClient"/>.</summary>
public sealed record CoinLoreClientOptions
{
    /// <summary>
    /// The API host, without /api/v2. Default <see cref="CoinLoreClient.DefaultBaseUrl"/>. Change it
    /// only to route requests through your own proxy or mirror.
    /// </summary>
    public string BaseUrl { get; init; } = CoinLoreClient.DefaultBaseUrl;

    /// <summary>How long each attempt may take. Default 10 seconds.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Extra attempts after a network error or an HTTP 429, 502, 503 or 504 response. Default 2; 0 disables retries.</summary>
    public int MaxRetries { get; init; } = 2;

    /// <summary>
    /// The first retry wait, doubled for each later attempt up to 8 seconds, with jitter. Default 500 ms.
    /// A Retry-After header takes precedence, up to 30 seconds.
    /// </summary>
    public TimeSpan RetryBackoff { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>An optional key, sent as X-API-Key. The public API needs none.</summary>
    public string? ApiKey { get; init; }

    /// <summary>Text added to the User-Agent header, such as your app's name.</summary>
    public string? UserAgent { get; init; }
}

/// <summary>
/// Client for the CoinLore cryptocurrency API v2. It is thread-safe: create one and share it.
/// </summary>
/// <example>
/// <code>
/// using var client = new CoinLoreClient();
/// var prices = await client.PriceAsync(["bitcoin", "ethereum"]);
/// Console.WriteLine(prices.Data["bitcoin"].Prices["USD"]);
/// </code>
/// </example>
public sealed class CoinLoreClient : IDisposable
{
    /// <summary>This library's version, sent in the User-Agent header.</summary>
    public const string Version = "1.0.0";

    /// <summary>The official API host.</summary>
    public const string DefaultBaseUrl = "https://api.coinlore.net";

    private readonly CoinLoreClientOptions _options;
    private readonly string _baseUrl;
    private readonly string _userAgent;
    private readonly HttpClient _http;
    private readonly bool _ownsHttp;

    /// <summary>
    /// Creates a client. Pass your own <paramref name="httpClient"/>, such as one from
    /// IHttpClientFactory or with a proxy; the client then leaves disposing it to you.
    /// </summary>
    public CoinLoreClient(CoinLoreClientOptions? options = null, HttpClient? httpClient = null)
    {
        _options = options ?? new CoinLoreClientOptions();
        _baseUrl = _options.BaseUrl.TrimEnd('/');
        _userAgent = string.IsNullOrEmpty(_options.UserAgent)
            ? $"coinlore-crypto-api-dotnet/{Version}"
            : $"coinlore-crypto-api-dotnet/{Version} {_options.UserAgent}";
        if (httpClient is null)
        {
            var handler = new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            };
            _http = new HttpClient(handler) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
            _ownsHttp = true;
        }
        else
        {
            _http = httpClient;
        }
    }

    /// <summary>Disposes the HTTP client, if this client created it.</summary>
    public void Dispose()
    {
        if (_ownsHttp)
        {
            _http.Dispose();
        }
    }

    // ------------------------------------------------------------------ coins and quotes

    /// <summary>
    /// Prices for up to 100 coins by ID, slug or symbol, keyed by each identifier as given.
    /// Unknown identifiers are listed in <see cref="PriceMeta.NotFound"/>.
    /// </summary>
    /// <param name="ids">Coin IDs, slugs or symbols.</param>
    /// <param name="vs">Up to 10 currency codes, default USD. btc is supported.</param>
    /// <param name="include">Any of market_cap, volume_24h and change_24h.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<Dictionary<string, PriceEntry>, PriceMeta>> PriceAsync(
        IEnumerable<string> ids, IEnumerable<string>? vs = null, IEnumerable<string>? include = null, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<Dictionary<string, PriceEntry>, PriceMeta>>("price", Params("ids", Join(ids), "vs", Join(vs), "include", Join(include)), cancellationToken);

    /// <summary>Coins matching a name, symbol, slug or token contract address, best match first (up to 20).</summary>
    /// <param name="query">The text to search for.</param>
    /// <param name="includeMarket">Add price_usd and percent_change_24h.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<List<SearchResult>, JsonElement>> SearchAsync(string query, bool includeMarket = false, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<SearchResult>, JsonElement>>("search", Params("q", query, "include", includeMarket ? "market" : null), cancellationToken);

    /// <summary>The asset directory.</summary>
    public Task<ApiResponse<List<Asset>, JsonElement>> AssetsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<Asset>, JsonElement>>("assets", Params(), cancellationToken);

    /// <summary>Quotes for up to 100 coin IDs, in request order.</summary>
    /// <param name="ids">Coin IDs, such as "90".</param>
    /// <param name="currency">Add price, market_cap and volume_24h in this currency, such as EUR.</param>
    /// <param name="currencies">Add prices for up to 10 currencies. Use currency or currencies, not both.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<List<Quote>, QuoteMeta>> TickerAsync(
        IEnumerable<string> ids, string? currency = null, IEnumerable<string>? currencies = null, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<Quote>, QuoteMeta>>("ticker", Params("id", Join(ids), "currency", currency, "currencies", Join(currencies)), cancellationToken);

    /// <summary>
    /// One page of quotes for all coins, by rank. <see cref="QuoteMeta.NextStart"/> is the next page's start, or null at the end.
    /// </summary>
    /// <param name="start">Offset of the first coin.</param>
    /// <param name="limit">Page size, 1-100.</param>
    /// <param name="currency">Add price, market_cap and volume_24h in this currency.</param>
    /// <param name="currencies">Add prices for up to 10 currencies.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<List<Quote>, QuoteMeta>> TickersAsync(
        int start = 0, int limit = 100, string? currency = null, IEnumerable<string>? currencies = null, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<Quote>, QuoteMeta>>("tickers", Params(
            "start", Int(start), "limit", Int(limit), "currency", currency, "currencies", Join(currencies)), cancellationToken);

    /// <summary>Every coin's quote, fetching pages of <paramref name="limit"/> as needed.</summary>
    /// <param name="limit">Page size, 1-100.</param>
    /// <param name="currency">Add price, market_cap and volume_24h in this currency.</param>
    /// <param name="currencies">Add prices for up to 10 currencies.</param>
    /// <param name="cancellationToken">Cancels the requests.</param>
    public IAsyncEnumerable<Quote> EnumerateTickersAsync(
        int limit = 100, string? currency = null, IEnumerable<string>? currencies = null, CancellationToken cancellationToken = default)
    {
        var list = currencies?.ToList();
        return PagesAsync(async (start, ct) =>
        {
            var page = await TickersAsync(start, limit, currency, list, ct).ConfigureAwait(false);
            return (page.Data, page.Meta.NextStart);
        }, cancellationToken);
    }

    /// <summary>Coin details, links, supply, price milestones, sectors and contracts.</summary>
    public Task<ApiResponse<CoinInfo, JsonElement>> CoinInfoAsync(string coinId, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<CoinInfo, JsonElement>>("coin/info", Params("id", coinId), cancellationToken);

    /// <summary>Daily USD candles, newest first.</summary>
    /// <param name="coinId">CoinLore's coin ID.</param>
    /// <param name="limit">1-365. Default 365.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<List<Candle>, JsonElement>> OhlcvAsync(string coinId, int? limit = null, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<Candle>, JsonElement>>("coin/ohlcv", Params("coin", coinId, "limit", Int(limit)), cancellationToken);

    /// <summary>USD prices over the last 24 hours, oldest first.</summary>
    /// <param name="coinId">CoinLore's coin ID.</param>
    /// <param name="interval">1h (default, up to 24 points) or 30m (up to 48).</param>
    /// <param name="limit">The most recent points to return.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<List<PricePoint>, JsonElement>> HistoryAsync(
        string coinId, string? interval = null, int? limit = null, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<PricePoint>, JsonElement>>("coin/history", Params("id", coinId, "interval", interval, "limit", Int(limit)), cancellationToken);

    /// <summary>Chart-ready USD price series for up to 20 coins.</summary>
    /// <param name="ids">Coin IDs, slugs or symbols.</param>
    /// <param name="period">24h, 7d (default), 30d, 90d or 1y.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<SparklinesResponse> SparklinesAsync(IEnumerable<string> ids, string? period = null, CancellationToken cancellationToken = default) =>
        GetAsync<SparklinesResponse>("sparklines", Params("ids", Join(ids), "period", period), cancellationToken);

    /// <summary>Up to 50 markets for a coin, highest USD volume first.</summary>
    public Task<ApiResponse<List<Market>, JsonElement>> MarketsAsync(string coinId, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<Market>, JsonElement>>("coin/markets", Params("id", coinId), cancellationToken);

    /// <summary>
    /// The daily technical rating, signal counts and indicators. Throws <see cref="NotFoundException"/>
    /// with code technicals_not_available when the coin has no current data.
    /// </summary>
    public Task<ApiResponse<Technicals, JsonElement>> TechnicalsAsync(string coinId, CancellationToken cancellationToken = default) =>
        GetWrappedAsync<Technicals>("coin/technicals", Params("id", coinId), cancellationToken);

    /// <summary>
    /// Model price projections: tomorrow, 7 days and coming years. They are model output, not guaranteed
    /// prices. Throws <see cref="NotFoundException"/> with code forecast_not_available when the coin has none.
    /// </summary>
    public Task<ApiResponse<Forecast, ForecastMeta>> ForecastAsync(string coinId, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<Forecast, ForecastMeta>>("coin/forecast", Params("id", coinId), cancellationToken);

    /// <summary>Liquidity rating, active exchange and pair counts, and data quality.</summary>
    public Task<ApiResponse<Liquidity, LiquidityMeta>> LiquidityAsync(string coinId, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<Liquidity, LiquidityMeta>>("coin/liquidity", Params("id", coinId), cancellationToken);

    /// <summary>7d, 30d, 90d, 1y and YTD returns, ATH drawdown and 30-day volatility.</summary>
    public Task<ApiResponse<Performance, JsonElement>> PerformanceAsync(string coinId, CancellationToken cancellationToken = default) =>
        GetWrappedAsync<Performance>("performance", Params("id", coinId), cancellationToken);

    /// <summary>Reddit and Twitter statistics.</summary>
    public Task<ApiResponse<JsonElement, JsonElement>> SocialStatsAsync(string coinId, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<JsonElement, JsonElement>>("coin/social_stats", Params("id", coinId), cancellationToken);

    /// <summary>Compare 2 to 5 coins: returns, volatility, drawdown, correlation and a normalized chart.</summary>
    /// <param name="ids">2 to 5 coin IDs or slugs.</param>
    /// <param name="days">7-365. Default 90.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<JsonElement, JsonElement>> CompareAsync(IEnumerable<string> ids, int? days = null, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<JsonElement, JsonElement>>("compare", Params("ids", Join(ids), "days", Int(days)), cancellationToken);

    // ------------------------------------------------------------------ currencies

    /// <summary>Supported currency codes and their rates per USD.</summary>
    public Task<ApiResponse<List<Currency>, JsonElement>> CurrenciesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<Currency>, JsonElement>>("currencies", Params(), cancellationToken);

    /// <summary>Converts an amount of a coin to another coin or a fiat currency.</summary>
    /// <param name="from">A coin ID or slug.</param>
    /// <param name="to">A coin ID, slug or currency code.</param>
    /// <param name="amount">The amount. Default 1.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<Conversion, JsonElement>> ConvertAsync(string from, string to, decimal? amount = null, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<Conversion, JsonElement>>("convert", Params("from", from, "to", to, "amount", Plain(amount)), cancellationToken);

    // ------------------------------------------------------------------ sectors

    /// <summary>Every sector with its member count, market cap, volume and change.</summary>
    public Task<ApiResponse<List<Sector>, JsonElement>> SectorsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<Sector>, JsonElement>>("sectors", Params(), cancellationToken);

    /// <summary>One page of a sector's member quotes, by market cap.</summary>
    /// <param name="sectorId">A sector ID from <see cref="SectorsAsync"/>.</param>
    /// <param name="start">Offset of the first coin.</param>
    /// <param name="limit">Page size, 1-100.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<List<Quote>, QuoteMeta>> SectorAsync(string sectorId, int start = 0, int limit = 100, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<Quote>, QuoteMeta>>("sector", Params("id", sectorId, "start", Int(start), "limit", Int(limit)), cancellationToken);

    /// <summary>Every member quote of a sector, fetching pages as needed.</summary>
    public IAsyncEnumerable<Quote> EnumerateSectorAsync(string sectorId, CancellationToken cancellationToken = default) =>
        PagesAsync(async (start, ct) =>
        {
            var page = await SectorAsync(sectorId, start, 100, ct).ConfigureAwait(false);
            return (page.Data, page.Meta.NextStart);
        }, cancellationToken);

    // ------------------------------------------------------------------ exchanges

    /// <summary>The exchange directory.</summary>
    public Task<ApiResponse<List<Exchange>, JsonElement>> ExchangesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<List<Exchange>, JsonElement>>("exchanges", Params(), cancellationToken);

    /// <summary>Exchange details and up to 100 trading pairs.</summary>
    public Task<ApiResponse<JsonElement, JsonElement>> ExchangeAsync(string exchangeId, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<JsonElement, JsonElement>>("exchange", Params("id", exchangeId), cancellationToken);

    // ------------------------------------------------------------------ market overview

    /// <summary>Total market cap and volume, dominance and 24-hour changes.</summary>
    public Task<ApiResponse<GlobalMarket, JsonElement>> GlobalMarketAsync(CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<GlobalMarket, JsonElement>>("global", Params(), cancellationToken);

    /// <summary>The Crypto Fear &amp; Greed Index (0-100) from alternative.me.</summary>
    public Task<ApiResponse<FearAndGreed, JsonElement>> FearAndGreedAsync(CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<FearAndGreed, JsonElement>>("fear-and-greed", Params(), cancellationToken);

    /// <summary>Up to 20 biggest winners and losers.</summary>
    /// <param name="sort">1h, 24h (default) or 7d.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public Task<ApiResponse<Movers, JsonElement>> MoversAsync(string? sort = null, CancellationToken cancellationToken = default) =>
        GetAsync<ApiResponse<Movers, JsonElement>>("movers", Params("sort", sort), cancellationToken);

    /// <summary>Coins matching every given filter.</summary>
    public Task<ApiResponse<List<ScreenerRow>, QuoteMeta>> ScreenerAsync(ScreenerOptions? options = null, CancellationToken cancellationToken = default)
    {
        var o = options ?? new ScreenerOptions();
        return GetAsync<ApiResponse<List<ScreenerRow>, QuoteMeta>>("screener", Params(
            "min_rsi", Plain(o.MinRsi),
            "max_rsi", Plain(o.MaxRsi),
            "min_volume", Plain(o.MinVolume),
            "min_market_cap", Plain(o.MinMarketCap),
            "category", o.Category,
            "rating", o.Rating,
            "sort", o.Sort,
            "order", o.Order,
            "start", Int(o.Start),
            "limit", Int(o.Limit ?? 20)), cancellationToken);
    }

    /// <summary>Every coin matching the filters, fetching pages of <see cref="ScreenerOptions.Limit"/> (default 100).</summary>
    public IAsyncEnumerable<ScreenerRow> EnumerateScreenerAsync(ScreenerOptions? options = null, CancellationToken cancellationToken = default)
    {
        var o = (options ?? new ScreenerOptions()) with { };
        o = o with { Limit = o.Limit ?? 100 };
        return PagesAsync(async (start, ct) =>
        {
            var page = await ScreenerAsync(o with { Start = start }, ct).ConfigureAwait(false);
            return (page.Data, page.Meta.NextStart);
        }, cancellationToken, o.Start);
    }

    // ------------------------------------------------------------------ raw access

    /// <summary>
    /// Calls any v2 route and deserializes its JSON into <typeparamref name="T"/>, such as
    /// <see cref="JsonElement"/>. <paramref name="path"/> is relative to /api/v2/, such as coin/info.
    /// Null values are left out. Use it for routes added after this release.
    /// </summary>
    public async Task<T> GetAsync<T>(string path, IReadOnlyDictionary<string, string?>? parameters = null, CancellationToken cancellationToken = default)
    {
        var body = await RequestAsync(path, parameters, cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonSerializer.Deserialize<T>(body, JsonDefaults.Options)
                ?? throw new CoinLoreException($"The API returned null for {path}");
        }
        catch (JsonException e)
        {
            throw new CoinLoreException($"The API returned invalid JSON for {path}: {e.Message}", e);
        }
    }

    /// <summary>Calls a route as CSV. Supported by price, tickers, coin/ohlcv and coin/history.</summary>
    public Task<string> GetCsvAsync(string path, IReadOnlyDictionary<string, string?>? parameters = null, CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string?>();
        if (parameters is not null)
        {
            foreach (var parameter in parameters)
            {
                query[parameter.Key] = parameter.Value;
            }
        }
        query["format"] = "csv";
        return RequestAsync(path, query, cancellationToken);
    }

    /// <summary>The full URL for a route and parameters. Null and empty values are left out.</summary>
    public string BuildUrl(string path, IReadOnlyDictionary<string, string?>? parameters = null)
    {
        var url = new StringBuilder(_baseUrl).Append("/api/v2/").Append(path.Trim('/')).Append('/');
        var separator = '?';
        foreach (var parameter in parameters ?? new Dictionary<string, string?>())
        {
            if (string.IsNullOrEmpty(parameter.Value))
            {
                continue;
            }
            url.Append(separator).Append(Encode(parameter.Key)).Append('=').Append(Encode(parameter.Value));
            separator = '&';
        }
        return url.ToString();
    }

    // ------------------------------------------------------------------ internals

    // /coin/technicals/ and /performance/ return their fields at the top level, unlike every other
    // v2 route. Wrap them in the same shape, and keep working if the API starts wrapping them itself.
    private async Task<ApiResponse<T, JsonElement>> GetWrappedAsync<T>(string path, IReadOnlyDictionary<string, string?> parameters, CancellationToken cancellationToken)
    {
        var json = await GetAsync<JsonElement>(path, parameters, cancellationToken).ConfigureAwait(false);
        try
        {
            if (json.ValueKind == JsonValueKind.Object && json.TryGetProperty("data", out _))
            {
                return json.Deserialize<ApiResponse<T, JsonElement>>(JsonDefaults.Options)!;
            }
            return new ApiResponse<T, JsonElement> { Data = json.Deserialize<T>(JsonDefaults.Options)! };
        }
        catch (JsonException e)
        {
            throw new CoinLoreException($"The API returned invalid JSON for {path}: {e.Message}", e);
        }
    }

    private async Task<string> RequestAsync(string path, IReadOnlyDictionary<string, string?>? parameters, CancellationToken cancellationToken)
    {
        var uri = new Uri(BuildUrl(path, parameters));
        for (var attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.TryAddWithoutValidation("Accept", "application/json, text/csv");
            request.Headers.TryAddWithoutValidation("User-Agent", _userAgent);
            if (!string.IsNullOrEmpty(_options.ApiKey))
            {
                request.Headers.TryAddWithoutValidation("X-API-Key", _options.ApiKey);
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_options.Timeout);
            int status;
            string body;
            TimeSpan? retryAfter;
            try
            {
                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseContentRead, timeout.Token).ConfigureAwait(false);
                status = (int)response.StatusCode;
                body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
                retryAfter = RetryAfter(response);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException)
            {
                var timedOut = e is OperationCanceledException;
                if (attempt < _options.MaxRetries && !IsCertificateError(e))
                {
                    await Task.Delay(RetryDelay(attempt, null, _options.RetryBackoff), cancellationToken).ConfigureAwait(false);
                    continue;
                }
                var reason = timedOut ? $"no response within {_options.Timeout.TotalMilliseconds:0} ms" : e.Message;
                throw new ConnectionException($"Could not reach {uri}: {reason}", e, timedOut);
            }

            if (status is >= 200 and < 300)
            {
                return body;
            }
            if (status is 429 or 502 or 503 or 504 && attempt < _options.MaxRetries)
            {
                await Task.Delay(RetryDelay(attempt, retryAfter, _options.RetryBackoff), cancellationToken).ConfigureAwait(false);
                continue;
            }
            throw ApiError(status, body);
        }
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Retry-After", out var values))
        {
            return null;
        }
        var text = values.FirstOrDefault()?.Trim();
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) && double.IsFinite(seconds)
            ? TimeSpan.FromSeconds(Math.Clamp(seconds, 0, 30))
            : null; // an HTTP date or junk: fall back to backoff
    }

    internal static TimeSpan RetryDelay(int attempt, TimeSpan? retryAfter, TimeSpan backoff)
    {
        if (retryAfter is { } wait)
        {
            return wait;
        }
        var baseMs = Math.Min(8000, backoff.TotalMilliseconds * Math.Pow(2, Math.Min(attempt, 16)));
        return TimeSpan.FromMilliseconds(baseMs * (0.5 + Random.Shared.NextDouble() / 2));
    }

    private static bool IsCertificateError(Exception error)
    {
        for (Exception? e = error; e is not null; e = e.InnerException)
        {
            if (e is AuthenticationException)
            {
                return true;
            }
        }
        return false;
    }

    private static ApiException ApiError(int status, string body)
    {
        string? code = null;
        var message = $"HTTP {status}";
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("error", out var error)
                && error.ValueKind == JsonValueKind.Object)
            {
                if (error.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String)
                {
                    code = c.GetString();
                }
                if (error.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                {
                    message = m.GetString()!;
                }
            }
        }
        catch (JsonException)
        {
            // Not JSON, such as a proxy's error page: the status alone is enough.
        }
        return ApiException.Create(status, code, message, body);
    }

    private static async IAsyncEnumerable<T> PagesAsync<T>(
        Func<int, CancellationToken, Task<(List<T> Rows, int? NextStart)>> fetch,
        [EnumeratorCancellation] CancellationToken cancellationToken,
        int start = 0)
    {
        int? next = start;
        while (next is int current)
        {
            var (rows, nextStart) = await fetch(current, cancellationToken).ConfigureAwait(false);
            foreach (var row in rows)
            {
                yield return row;
            }
            // Stop at the end, and guard against a page that would not move forward.
            next = nextStart is int n && n > current ? n : null;
        }
    }

    private static Dictionary<string, string?> Params(params string?[] pairs)
    {
        var result = new Dictionary<string, string?>();
        for (var i = 0; i < pairs.Length; i += 2)
        {
            result[pairs[i]!] = pairs[i + 1];
        }
        return result;
    }

    private static string? Join(IEnumerable<string>? values)
    {
        var text = values is null ? null : string.Join(",", values);
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static string? Int(int? value) => value?.ToString(CultureInfo.InvariantCulture);

    // A plain decimal: the API does not accept exponents such as 1E-07.
    internal static string? Plain(double? value)
    {
        if (value is not double d || !double.IsFinite(d))
        {
            return null;
        }
        if (Math.Abs(d) < 7.9e28)
        {
            return Plain((decimal)d);
        }
        return d.ToString("F0", CultureInfo.InvariantCulture);
    }

    internal static string? Plain(decimal? value)
    {
        if (value is not decimal d)
        {
            return null;
        }
        var text = d.ToString("0.############################", CultureInfo.InvariantCulture);
        return text == "-0" ? "0" : text;
    }

    // Percent-encodes a query component, keeping commas readable as list separators.
    private static string Encode(string text) => Uri.EscapeDataString(text).Replace("%2C", ",");
}
