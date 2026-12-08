using Xunit;

namespace CoinLore.CryptoApi.Tests;

/// <summary>Calls every method against the real API. Run with: COINLORE_LIVE=1 dotnet test</summary>
public class LiveTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static CoinLoreClient Client()
    {
        if (Environment.GetEnvironmentVariable("COINLORE_LIVE") != "1")
        {
            Assert.Skip("Set COINLORE_LIVE=1 to call the real API.");
        }
        var baseUrl = Environment.GetEnvironmentVariable("COINLORE_BASE_URL");
        return new CoinLoreClient(baseUrl is null ? null : new CoinLoreClientOptions { BaseUrl = baseUrl });
    }

    [Fact]
    public async Task Quotes()
    {
        using var client = Client();
        var quote = (await client.TickerAsync(["90"], cancellationToken: Ct)).Data[0];
        Assert.Equal("BTC", quote.Symbol);
        Assert.True(quote.PriceUsd > 0);
        Assert.Equal(1, quote.Rank);
        var page = await client.TickersAsync(limit: 2, cancellationToken: Ct);
        Assert.Equal(2, page.Data.Count);
        Assert.Equal(2, page.Meta.NextStart);
        var btc = (await client.PriceAsync(["btc"], vs: ["usd", "eur"], include: ["market_cap"], cancellationToken: Ct)).Data["btc"];
        Assert.NotNull(btc.Prices["EUR"]);
        Assert.NotNull(btc.MarketCap!["USD"]);
    }

    [Fact]
    public async Task EveryRoute()
    {
        using var client = Client();
        Assert.NotEmpty((await client.SearchAsync("bitcoin", true, Ct)).Data);
        Assert.NotEmpty((await client.AssetsAsync(Ct)).Data);
        Assert.Equal("BTC", (await client.CoinInfoAsync("90", Ct)).Data.Symbol);
        Assert.NotNull((await client.OhlcvAsync("90", 2, Ct)).Data[0].Close);
        Assert.NotNull((await client.HistoryAsync("90", limit: 2, cancellationToken: Ct)).Data[0].Price);
        Assert.NotEmpty((await client.SparklinesAsync(["bitcoin"], "24h", Ct)).Data["bitcoin"].Prices);
        Assert.NotEmpty((await client.MarketsAsync("90", Ct)).Data);
        Assert.NotNull((await client.TechnicalsAsync("90", Ct)).Data.Rating);
        Assert.NotNull((await client.ForecastAsync("90", Ct)).Data.ShortTerm?.Tomorrow);
        Assert.NotNull((await client.LiquidityAsync("90", Ct)).Data.Rating?.Rating);
        Assert.NotEmpty((await client.PerformanceAsync("90", Ct)).Data.Returns);
        await client.SocialStatsAsync("90", Ct);
        await client.CompareAsync(["90", "80"], 30, Ct);
        Assert.Contains((await client.CurrenciesAsync(Ct)).Data, c => c.Code == "EUR");
        Assert.True((await client.ConvertAsync("bitcoin", "EUR", 0.5m, Ct)).Data.ConvertedAmount > 0);
        Assert.True((await client.GlobalMarketAsync(Ct)).Data.CoinsCount > 0);
        Assert.InRange((await client.FearAndGreedAsync(Ct)).Data.Value, 0, 100);
        Assert.NotEmpty((await client.MoversAsync(cancellationToken: Ct)).Data.Winners);
        Assert.NotEmpty((await client.ScreenerAsync(new ScreenerOptions { MinMarketCap = 1e9, Limit = 5 }, Ct)).Data);
    }

    [Fact]
    public async Task SectorAndExchange()
    {
        using var client = Client();
        var sector = (await client.SectorsAsync(Ct)).Data[0].Id;
        Assert.NotNull((await client.SectorAsync(sector, 0, 2, Ct)).Meta.Sector);
        var exchange = (await client.ExchangesAsync(Ct)).Data[0].Id;
        Assert.Equal(System.Text.Json.JsonValueKind.Object, (await client.ExchangeAsync(exchange, Ct)).Data.ValueKind);
    }

    [Fact]
    public async Task Csv()
    {
        using var client = Client();
        var csv = await client.GetCsvAsync("coin/ohlcv", new Dictionary<string, string?> { ["coin"] = "90", ["limit"] = "2" }, Ct);
        Assert.StartsWith("time,", csv);
        Assert.Equal(3, csv.Trim().Split('\n').Length);
    }

    [Fact]
    public async Task Errors()
    {
        using var client = Client();
        var e = await Assert.ThrowsAsync<NotFoundException>(() => client.CoinInfoAsync("999999999", Ct));
        Assert.Equal("coin_not_found", e.ErrorCode);
        await Assert.ThrowsAsync<InvalidParameterException>(() => client.TickerAsync(["abc"], cancellationToken: Ct));
    }
}
