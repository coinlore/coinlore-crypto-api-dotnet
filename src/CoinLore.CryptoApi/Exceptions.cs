namespace CoinLore.CryptoApi;

/// <summary>Base class for every exception this library throws.</summary>
public class CoinLoreException : Exception
{
    /// <summary>Creates an exception with a message and an optional cause.</summary>
    public CoinLoreException(string message, Exception? innerException = null) : base(message, innerException) { }
}

/// <summary>The API could not be reached, or it did not answer in time. Network errors are retried first.</summary>
public class ConnectionException : CoinLoreException
{
    /// <summary>Creates a connection failure.</summary>
    public ConnectionException(string message, Exception? innerException, bool isTimeout) : base(message, innerException)
    {
        IsTimeout = isTimeout;
    }

    /// <summary>Whether the request ran out of time.</summary>
    public bool IsTimeout { get; }
}

/// <summary>
/// The API answered with an error status. <see cref="ErrorCode"/> is the API's error code, such as
/// <c>coin_not_found</c>, or null when the response had no error body.
/// </summary>
public class ApiException : CoinLoreException
{
    /// <summary>Creates an API error.</summary>
    public ApiException(int statusCode, string? errorCode, string message, string body)
        : base(errorCode is null ? $"{statusCode}: {message}" : $"{statusCode} {errorCode}: {message}")
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        Body = body;
    }

    /// <summary>The HTTP status, such as 404.</summary>
    public int StatusCode { get; }

    /// <summary>The API's error code, such as <c>coin_not_found</c>, or null.</summary>
    public string? ErrorCode { get; }

    /// <summary>The raw response body.</summary>
    public string Body { get; }

    internal static ApiException Create(int status, string? code, string message, string body) => status switch
    {
        400 => new InvalidParameterException(status, code, message, body),
        404 => new NotFoundException(status, code, message, body),
        429 => new RateLimitException(status, code, message, body),
        503 => new DataUnavailableException(status, code, message, body),
        >= 500 => new ServerException(status, code, message, body),
        _ => new ApiException(status, code, message, body),
    };
}

/// <summary>HTTP 400: a parameter was missing or invalid.</summary>
public class InvalidParameterException(int statusCode, string? errorCode, string message, string body)
    : ApiException(statusCode, errorCode, message, body);

/// <summary>
/// HTTP 404: the coin, exchange or sector does not exist, or it has no data for this request
/// (<c>technicals_not_available</c>, <c>forecast_not_available</c>). Check <see cref="ApiException.ErrorCode"/>.
/// </summary>
public class NotFoundException(int statusCode, string? errorCode, string message, string body)
    : ApiException(statusCode, errorCode, message, body);

/// <summary>HTTP 429: too many requests.</summary>
public class RateLimitException(int statusCode, string? errorCode, string message, string body)
    : ApiException(statusCode, errorCode, message, body);

/// <summary>HTTP 5xx: the API failed to answer the request.</summary>
public class ServerException(int statusCode, string? errorCode, string message, string body)
    : ApiException(statusCode, errorCode, message, body);

/// <summary>HTTP 503: the data is temporarily unavailable.</summary>
public class DataUnavailableException(int statusCode, string? errorCode, string message, string body)
    : ServerException(statusCode, errorCode, message, body);
