using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;
using static CoinLore.CryptoApi.Tests.MockHandler;

namespace CoinLore.CryptoApi.Tests;

public class ClientTests
{
    private readonly MockHandler _mock = new();
    private readonly CoinLoreClient _client;

    public ClientTests()
    {
        _client = new CoinLoreClient(new CoinLoreClientOptions { RetryBackoff = TimeSpan.FromMilliseconds(1) }, new HttpClient(_mock));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Dictionary<string, string> Map(params string[] pairs)
    {
        var map = new SortedDictionary<string, string>();
        for (var i = 0; i < pairs.Length; i += 2)
        {
            map[pairs[i]] = pairs[i + 1];
        }
        return new Dictionary<string, string>(map);
    }

    // ------------------------------------------------------------------ requests

    [Fact]
    public async Task TickerUrlAndDecimals()
    {
        _mock.Reply(Json(200, """
            {"data":[{"id":"90","symbol":"BTC","rank":1,"price_usd":"48277.551052632","max_supply":null,
            "percent_change_1h":"-0.12","prices":{"EUR":"44000.1"}}],"meta":{"synced_at":"2026-12-08T10:00:00Z"}}
            """));
        var response = await _client.TickerAsync(["90", "80"], currencies: ["EUR", "GBP"], cancellationToken: Ct);

        Assert.Equal("?id=90,80&currencies=EUR,GBP", _mock.Requests[0].RequestUri!.Query);
        var quote = response.Data[0];
        Assert.Equal("BTC", quote.Symbol);
        Assert.Equal(1, quote.Rank);
        Assert.Equal(48277.551052632m, quote.PriceUsd);
        Assert.Equal(-0.12m, quote.PercentChange1h);
        Assert.Null(quote.MaxSupply);
        Assert.Equal(44000.1m, quote.Prices!["EUR"]);
        Assert.Equal("2026-12-08T10:00:00Z", response.Meta.SyncedAt);
    }

    public static TheoryData<string, string, Dictionary<string, string>> Routes() => new()
    {
        { "price", "price", Map("ids", "btc,eth", "vs", "usd,eur", "include", "market_cap") },
        { "search", "search", Map("q", "bitcoin", "include", "market") },
        { "assets", "assets", Map() },
        { "tickers", "tickers", Map("start", "100", "limit", "50", "currency", "EUR") },
        { "tickersDefault", "tickers", Map("start", "0", "limit", "100") },
        { "coinInfo", "coin/info", Map("id", "90") },
        { "ohlcv", "coin/ohlcv", Map("coin", "90", "limit", "30") },
        { "ohlcvDefault", "coin/ohlcv", Map("coin", "90") },
        { "history", "coin/history", Map("id", "90", "interval", "30m", "limit", "10") },
        { "sparklines", "sparklines", Map("ids", "bitcoin,80", "period", "30d") },
        { "markets", "coin/markets", Map("id", "90") },
        { "forecast", "coin/forecast", Map("id", "90") },
        { "liquidity", "coin/liquidity", Map("id", "90") },
        { "socialStats", "coin/social_stats", Map("id", "90") },
        { "compare", "compare", Map("ids", "90,ethereum", "days", "30") },
        { "currencies", "currencies", Map() },
        { "convert", "convert", Map("from", "bitcoin", "to", "EUR", "amount", "0.5") },
        { "sectors", "sectors", Map() },
        { "sector", "sector", Map("id", "defi", "start", "100", "limit", "50") },
        { "exchanges", "exchanges", Map() },
        { "exchange", "exchange", Map("id", "5") },
        { "global", "global", Map() },
        { "fearAndGreed", "fear-and-greed", Map() },
        { "movers", "movers", Map("sort", "7d") },
        { "screener", "screener", Map("max_rsi", "30", "rating", "bullish", "start", "0", "limit", "20") },
    };

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task RoutesAndParameters(string method, string path, Dictionary<string, string> query)
    {
        _mock.Always(() => Json(200, """{"data":{}}"""));
        var empty = """{"data":[]}""";
        Task call = method switch
        {
            "price" => _client.PriceAsync(["btc", "eth"], vs: ["usd", "eur"], include: ["market_cap"], cancellationToken: Ct),
            "search" => Reply(empty, () => _client.SearchAsync("bitcoin", includeMarket: true, Ct)),
            "assets" => Reply(empty, () => _client.AssetsAsync(Ct)),
            "tickers" => Reply(empty, () => _client.TickersAsync(start: 100, limit: 50, currency: "EUR", cancellationToken: Ct)),
            "tickersDefault" => Reply(empty, () => _client.TickersAsync(cancellationToken: Ct)),
            "coinInfo" => _client.CoinInfoAsync("90", Ct),
            "ohlcv" => Reply(empty, () => _client.OhlcvAsync("90", 30, Ct)),
            "ohlcvDefault" => Reply(empty, () => _client.OhlcvAsync("90", cancellationToken: Ct)),
            "history" => Reply(empty, () => _client.HistoryAsync("90", "30m", 10, Ct)),
            "sparklines" => _client.SparklinesAsync(["bitcoin", "80"], "30d", Ct),
            "markets" => Reply(empty, () => _client.MarketsAsync("90", Ct)),
            "forecast" => _client.ForecastAsync("90", Ct),
            "liquidity" => _client.LiquidityAsync("90", Ct),
            "socialStats" => _client.SocialStatsAsync("90", Ct),
            "compare" => _client.CompareAsync(["90", "ethereum"], 30, Ct),
            "currencies" => Reply(empty, () => _client.CurrenciesAsync(Ct)),
            "convert" => _client.ConvertAsync("bitcoin", "EUR", 0.50m, Ct),
            "sectors" => Reply(empty, () => _client.SectorsAsync(Ct)),
            "sector" => Reply(empty, () => _client.SectorAsync("defi", 100, 50, Ct)),
            "exchanges" => Reply(empty, () => _client.ExchangesAsync(Ct)),
            "exchange" => _client.ExchangeAsync("5", Ct),
            "global" => _client.GlobalMarketAsync(Ct),
            "fearAndGreed" => _client.FearAndGreedAsync(Ct),
            "movers" => _client.MoversAsync("7d", Ct),
            "screener" => Reply(empty, () => _client.ScreenerAsync(new ScreenerOptions { MaxRsi = 30, Rating = "bullish" }, Ct)),
            _ => throw new ArgumentException(method),
        };
        await call;
        var request = Assert.Single(_mock.Requests);
        Assert.Equal($"/api/v2/{path}/", request.RequestUri!.AbsolutePath);
        Assert.Equal(query, Query(request));
    }

    private Task Reply(string body, Func<Task> call)
    {
        _mock.Reply(Json(200, body));
        return call();
    }

    [Fact]
    public async Task WrapsTheTwoUnwrappedRoutes()
    {
        _mock.Reply(Json(200, """{"id":"90","rating":"sell","signals":{"bullish":2,"neutral":null,"bearish":5},"indicators":{"rsi_14":41.5,"macd":null}}"""));
        _mock.Reply(Json(200, """{"data":{"id":"90","returns":{"7d":1.25,"1y":null}}}"""));
        var technicals = (await _client.TechnicalsAsync("90", Ct)).Data;
        Assert.Equal("sell", technicals.Rating);
        Assert.Equal(0, technicals.Signals!.Neutral);
        Assert.Equal(41.5, technicals.Indicators["rsi_14"]);
        Assert.Null(technicals.Indicators["macd"]);
        var performance = (await _client.PerformanceAsync("90", Ct)).Data;
        Assert.Equal(1.25, performance.Returns["7d"]);
        Assert.Null(performance.Returns["1y"]);
    }

    [Fact]
    public async Task TypedShapes()
    {
        _mock.Reply(Json(200, """
            {"data":{"coin_id":"90","short_term":{"tomorrow":"50000.5","7d":"51000","7d_range":{"low":"49000","high":"53000"}},
            "long_term":{"2030":"150000"}},"meta":{"model_version":"v3","disclaimer":"Not advice."}}
            """));
        _mock.Reply(Json(200, """
            {"period":"7d","interval_seconds":3600,"start_at":1765000000,"currency":"USD",
            "data":{"bitcoin":{"id":"90","prices":[1.5,null,2]}},"meta":{}}
            """));
        _mock.Reply(Json(200, """{"data":{"winners":[{"id":"1","percent_change_24h":"55.5"}],"losers":[]}}"""));
        _mock.Reply(Json(200, """{"data":{"coin_id":"90","liquidity":{"rating":"high","active_exchanges":120,"active_pairs":900},"data_quality":{"status":"normal","is_stale":false}}}"""));

        var forecast = await _client.ForecastAsync("90", Ct);
        Assert.Equal(50000.5m, forecast.Data.ShortTerm!.Tomorrow);
        Assert.Equal(51000m, forecast.Data.ShortTerm.Days7);
        Assert.Equal(53000m, forecast.Data.ShortTerm.Range7d!.High);
        Assert.Equal(150000m, forecast.Data.LongTerm!["2030"]);
        Assert.Equal("v3", forecast.Meta.ModelVersion);

        var sparklines = await _client.SparklinesAsync(["bitcoin"], cancellationToken: Ct);
        Assert.Equal(3600, sparklines.IntervalSeconds);
        Assert.Equal([1.5, null, 2.0], sparklines.Data["bitcoin"].Prices);

        var movers = await _client.MoversAsync(cancellationToken: Ct);
        Assert.Equal(55.5m, movers.Data.Winners[0].PercentChange24h);

        var liquidity = await _client.LiquidityAsync("90", Ct);
        Assert.Equal("high", liquidity.Data.Rating!.Rating);
        Assert.Equal(900, liquidity.Data.Rating.ActivePairs);
    }

    [Fact]
    public async Task DecimalsBeyondDoublePrecisionAndRange()
    {
        _mock.Reply(Json(200, """{"data":[{"id":"1","price_usd":"0.000000000012345678901234567","total_supply":"1e40","market_cap_usd":12345678901234567890.12}]}"""));
        var quote = (await _client.TickerAsync(["1"], cancellationToken: Ct)).Data[0];
        Assert.Equal(0.000000000012345678901234567m, quote.PriceUsd);
        Assert.Equal(12345678901234567890.12m, quote.MarketCapUsd);
        Assert.Null(quote.TotalSupply); // beyond decimal's range
    }

    [Fact]
    public async Task SendsNumbersWithoutExponents()
    {
        _mock.Always(() => Json(200, """{"data":[]}"""));
        await _client.ScreenerAsync(new ScreenerOptions { MinVolume = 1e21, MinRsi = 0.0000001, MinMarketCap = 1e30 }, Ct);
        var query = Query(_mock.Requests[0]);
        Assert.Equal("1000000000000000000000", query["min_volume"]);
        Assert.Equal("0.0000001", query["min_rsi"]);
        Assert.Equal("1000000000000000019884624838656", query["min_market_cap"]);
        Assert.Null(CoinLoreClient.Plain(double.NaN));
        Assert.Equal("0", CoinLoreClient.Plain(-0.0));
    }

    [Fact]
    public async Task SendsHeaders()
    {
        _mock.Reply(Json(200, """{"data":{}}"""));
        using var custom = new CoinLoreClient(new CoinLoreClientOptions { UserAgent = "my-bot/2", ApiKey = "secret" }, new HttpClient(_mock));
        await custom.GlobalMarketAsync(Ct);
        var request = _mock.Requests[0];
        Assert.Equal($"coinlore-crypto-api-dotnet/{CoinLoreClient.Version} my-bot/2", string.Join(" ", request.Headers.GetValues("User-Agent")));
        Assert.Equal("secret", Assert.Single(request.Headers.GetValues("X-API-Key")));
    }

    [Fact]
    public void DefaultsAndEncoding()
    {
        using var defaults = new CoinLoreClient();
        Assert.Equal("https://api.coinlore.net/api/v2/coin/info/?id=90", defaults.BuildUrl("coin/info", new Dictionary<string, string?> { ["id"] = "90" }));
        Assert.Equal("https://api.coinlore.net/api/v2/search/?q=a%20b%26c", defaults.BuildUrl("/search/", new Dictionary<string, string?> { ["q"] = "a b&c", ["x"] = null }));
    }

    [Fact]
    public async Task CsvAndRawGet()
    {
        _mock.Reply(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("time,open\r\n") });
        _mock.Reply(Json(200, """{"data":{"id":"90","big":123456789012345678901234567890.5}}"""));
        Assert.Equal("time,open\r\n", await _client.GetCsvAsync("coin/ohlcv", new Dictionary<string, string?> { ["coin"] = "90", ["limit"] = "2" }, Ct));
        Assert.Equal(Map("coin", "90", "limit", "2", "format", "csv"), Query(_mock.Requests[0]));
        var raw = await _client.GetAsync<JsonElement>("coin/info", new Dictionary<string, string?> { ["id"] = "90" }, Ct);
        Assert.Equal("123456789012345678901234567890.5", raw.GetProperty("data").GetProperty("big").GetRawText());
    }

    // ------------------------------------------------------------------ errors

    [Theory]
    [InlineData(400, "invalid_parameter", typeof(InvalidParameterException))]
    [InlineData(404, "coin_not_found", typeof(NotFoundException))]
    [InlineData(404, "forecast_not_available", typeof(NotFoundException))]
    [InlineData(405, "method_not_allowed", typeof(ApiException))]
    [InlineData(500, "internal_error", typeof(ServerException))]
    public async Task ErrorClasses(int status, string code, Type type)
    {
        _mock.Reply(Error(status, code));
        var e = await Assert.ThrowsAnyAsync<ApiException>(() => _client.CoinInfoAsync("1", Ct));
        Assert.Equal(type, e.GetType());
        Assert.Equal(status, e.StatusCode);
        Assert.Equal(code, e.ErrorCode);
        Assert.Equal($"{status} {code}: Nope.", e.Message);
    }

    [Fact]
    public async Task NonJsonErrorBody()
    {
        _mock.Always(() => new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>Bad Gateway</html>") });
        var e = await Assert.ThrowsAsync<ServerException>(() => _client.GlobalMarketAsync(Ct));
        Assert.Null(e.ErrorCode);
        Assert.Equal("502: HTTP 502", e.Message);
    }

    [Fact]
    public async Task InvalidJsonOnSuccess()
    {
        _mock.Reply(Json(200, "not json"));
        var e = await Assert.ThrowsAsync<CoinLoreException>(() => _client.GlobalMarketAsync(Ct));
        Assert.Contains("invalid JSON for global", e.Message);
    }

    // ------------------------------------------------------------------ retries

    [Fact]
    public async Task RetriesThenSucceeds()
    {
        _mock.Reply(Error(503, "data_unavailable")).Reply(new HttpResponseMessage(HttpStatusCode.BadGateway)).Reply(Json(200, """{"data":{"coins_count":5}}"""));
        Assert.Equal(5, (await _client.GlobalMarketAsync(Ct)).Data.CoinsCount);
        Assert.Equal(3, _mock.Requests.Count);
    }

    [Fact]
    public async Task GivesUpAfterMaxRetries()
    {
        _mock.Always(() => Error(503, "data_unavailable"));
        var e = await Assert.ThrowsAsync<DataUnavailableException>(() => _client.GlobalMarketAsync(Ct));
        Assert.IsAssignableFrom<ServerException>(e);
        Assert.Equal(3, _mock.Requests.Count);
    }

    [Fact]
    public async Task FollowsRetryAfter()
    {
        _mock.Reply(Json(429, "{}", ("Retry-After", "0"))).Reply(Json(200, """{"data":{}}"""));
        await _client.GlobalMarketAsync(Ct);
        Assert.Equal(2, _mock.Requests.Count);
        var backoff = TimeSpan.FromMilliseconds(500);
        Assert.Equal(TimeSpan.FromSeconds(3), CoinLoreClient.RetryDelay(0, TimeSpan.FromSeconds(3), backoff));
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var baseMs = Math.Min(8000, 500 << attempt);
            var delay = CoinLoreClient.RetryDelay(attempt, null, backoff).TotalMilliseconds;
            Assert.InRange(delay, baseMs / 2.0, baseMs);
        }
    }

    [Fact]
    public async Task RetryAfterIsCapped()
    {
        _mock.Reply(Json(429, "{}", ("Retry-After", "120")));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var call = _client.GlobalMarketAsync(cts.Token);
        await Task.Delay(200, Ct);
        Assert.False(call.IsCompleted); // waiting up to 30 s, not failing
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
    }

    [Fact]
    public async Task RateLimitWithoutRetries()
    {
        _mock.Always(() => Error(429, "rate_limited"));
        using var noRetries = new CoinLoreClient(new CoinLoreClientOptions { MaxRetries = 0 }, new HttpClient(_mock));
        await Assert.ThrowsAsync<RateLimitException>(() => noRetries.GlobalMarketAsync(Ct));
        Assert.Single(_mock.Requests);
    }

    [Fact]
    public async Task DoesNotRetryClientErrors()
    {
        _mock.Always(() => Error(404, "coin_not_found"));
        await Assert.ThrowsAsync<NotFoundException>(() => _client.TickerAsync(["999999"], cancellationToken: Ct));
        Assert.Single(_mock.Requests);
    }

    [Fact]
    public async Task DoesNotRetryCertificateErrors()
    {
        _mock.Always(() => throw new HttpRequestException("SSL failed", new System.Security.Authentication.AuthenticationException("bad cert")));
        var e = await Assert.ThrowsAsync<ConnectionException>(() => _client.GlobalMarketAsync(Ct));
        Assert.False(e.IsTimeout);
        Assert.Single(_mock.Requests);
    }

    [Fact]
    public async Task RetriesNetworkErrors()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop(); // nothing listens there now
        using var unreachable = new CoinLoreClient(new CoinLoreClientOptions { BaseUrl = $"http://127.0.0.1:{port}", RetryBackoff = TimeSpan.FromMilliseconds(1) });
        var e = await Assert.ThrowsAsync<ConnectionException>(() => unreachable.GlobalMarketAsync(Ct));
        Assert.False(e.IsTimeout);
        Assert.IsType<HttpRequestException>(e.InnerException);
    }

    [Fact]
    public async Task TimesOut()
    {
        _mock.Reply(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return Json(200, """{"data":{}}""");
        });
        using var impatient = new CoinLoreClient(new CoinLoreClientOptions { Timeout = TimeSpan.FromMilliseconds(100), MaxRetries = 0 }, new HttpClient(_mock));
        var e = await Assert.ThrowsAsync<ConnectionException>(() => impatient.GlobalMarketAsync(Ct));
        Assert.True(e.IsTimeout);
        Assert.Contains("no response within 100 ms", e.Message);
    }

    [Fact]
    public async Task CallerCancellationIsNotATimeout()
    {
        _mock.Reply(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return Json(200, """{"data":{}}""");
        });
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.GlobalMarketAsync(cts.Token));
        Assert.Single(_mock.Requests);
    }

    // ------------------------------------------------------------------ pagination

    [Fact]
    public async Task EnumerateTickersFollowsNextStart()
    {
        _mock.Reply(Json(200, """{"data":[{"id":"1"},{"id":"2"}],"meta":{"next_start":2}}"""));
        _mock.Reply(Json(200, """{"data":[{"id":"3"}],"meta":{"next_start":null}}"""));
        var ids = new List<string>();
        await foreach (var quote in _client.EnumerateTickersAsync(limit: 2, cancellationToken: Ct))
        {
            ids.Add(quote.Id);
        }
        Assert.Equal(["1", "2", "3"], ids);
        Assert.Equal(Map("start", "2", "limit", "2"), Query(_mock.Requests[1]));
    }

    [Fact]
    public async Task EnumerationStopsOnErrors()
    {
        _mock.Reply(Json(200, """{"data":[{"id":"1"}],"meta":{"next_start":1}}""")).Reply(Error(404, "sector_not_found"));
        var ids = new List<string>();
        await Assert.ThrowsAsync<NotFoundException>(async () =>
        {
            await foreach (var quote in _client.EnumerateSectorAsync("defi", Ct))
            {
                ids.Add(quote.Id);
            }
        });
        Assert.Equal(["1"], ids);
    }

    [Fact]
    public async Task EnumerateScreenerStopsWhenNextStartDoesNotAdvance()
    {
        _mock.Reply(Json(200, """{"data":[{"id":"1","rsi_14":25.5,"rating":"buy"}],"meta":{"next_start":0}}"""));
        var rows = new List<ScreenerRow>();
        await foreach (var row in _client.EnumerateScreenerAsync(new ScreenerOptions { MaxRsi = 30 }, Ct))
        {
            rows.Add(row);
        }
        Assert.Equal(25.5, Assert.Single(rows).Rsi14);
        Assert.Equal("buy", rows[0].Rating);
        Assert.Single(_mock.Requests);
        Assert.Equal("100", Query(_mock.Requests[0])["limit"]);
    }

    // ------------------------------------------------------------------ release

    [Fact]
    public void VersionMatchesTheProjectAndChangelog()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "CHANGELOG.md")))
        {
            root = Path.GetDirectoryName(root)!;
        }
        var project = File.ReadAllText(Path.Combine(root, "src/CoinLore.CryptoApi/CoinLore.CryptoApi.csproj"));
        Assert.Equal(CoinLoreClient.Version, Regex.Match(project, "<Version>([^<]+)</Version>").Groups[1].Value);
        var changelog = File.ReadAllText(Path.Combine(root, "CHANGELOG.md"));
        Assert.Equal(CoinLoreClient.Version, Regex.Match(changelog, @"(?m)^## (\S+)").Groups[1].Value);
    }
}
