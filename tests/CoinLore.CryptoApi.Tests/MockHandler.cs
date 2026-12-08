using System.Net;
using System.Text;

namespace CoinLore.CryptoApi.Tests;

/// <summary>Answers requests from a queue and records each one.</summary>
internal sealed class MockHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>> _replies = new();
    private Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? _always;

    public List<HttpRequestMessage> Requests { get; } = new();

    public static HttpResponseMessage Json(int status, string body, params (string Name, string Value)[] headers)
    {
        var response = new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        foreach (var (name, value) in headers)
        {
            response.Headers.TryAddWithoutValidation(name, value);
        }
        return response;
    }

    public static HttpResponseMessage Error(int status, string code) =>
        Json(status, $"{{\"error\":{{\"code\":\"{code}\",\"message\":\"Nope.\"}}}}");

    public MockHandler Reply(HttpResponseMessage response)
    {
        _replies.Enqueue((_, _) => Task.FromResult(response));
        return this;
    }

    public MockHandler Reply(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> reply)
    {
        _replies.Enqueue(reply);
        return this;
    }

    public MockHandler Always(Func<HttpResponseMessage> response)
    {
        _always = (_, _) => Task.FromResult(response());
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        if (_replies.TryDequeue(out var reply))
        {
            return reply(request, cancellationToken);
        }
        return _always?.Invoke(request, cancellationToken) ?? Task.FromResult(new HttpResponseMessage((HttpStatusCode)599));
    }

    public static Dictionary<string, string> Query(HttpRequestMessage request)
    {
        var query = new SortedDictionary<string, string>();
        var raw = request.RequestUri!.Query.TrimStart('?');
        if (raw.Length > 0)
        {
            foreach (var pair in raw.Split('&'))
            {
                var parts = pair.Split('=', 2);
                query[parts[0]] = Uri.UnescapeDataString(parts[1]);
            }
        }
        return new Dictionary<string, string>(query);
    }
}
