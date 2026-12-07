using System.Net;
using System.Net.Http.Headers;

namespace NbaPointsPrediction.Ingestion;

public sealed class NbaStatsClient : IDisposable
{
    private const string Endpoint = "https://stats.nba.com/stats/leaguegamelog";
    private readonly HttpClient _http;
    private readonly TimeSpan _requestDelay;
    private readonly int _maxAttempts;
    private bool _disposed;

    public NbaStatsClient()
        : this(timeout: TimeSpan.FromSeconds(30), requestDelay: TimeSpan.FromMilliseconds(800), maxAttempts: 3)
    {
    }

    public NbaStatsClient(TimeSpan timeout, TimeSpan requestDelay, int maxAttempts)
    {
        if (maxAttempts < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxAttempts));
        }

        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All
        };

        _http = new HttpClient(handler)
        {
            Timeout = timeout
        };
        _requestDelay = requestDelay;
        _maxAttempts = maxAttempts;
    }

    public async Task<LeagueGameLogTable> FetchLeagueGameLogAsync(
        string season,
        string playerOrTeam,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(season);
        ArgumentException.ThrowIfNullOrWhiteSpace(playerOrTeam);

        string url = BuildUrl(season, playerOrTeam);
        Exception? lastException = null;

        for (int attempt = 1; attempt <= _maxAttempts; attempt++)
        {
            try
            {
                using var request = CreateRequest(url);
                using HttpResponseMessage response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);

                if (IsTransient(response.StatusCode) && attempt < _maxAttempts)
                {
                    await Task.Delay(Backoff(attempt), cancellationToken).ConfigureAwait(false);
                    continue;
                }

                response.EnsureSuccessStatusCode();
                string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                await Task.Delay(_requestDelay, cancellationToken).ConfigureAwait(false);
                return LeagueGameLogTable.Parse(json);
            }
            catch (Exception ex) when (attempt < _maxAttempts && IsRetriable(ex))
            {
                lastException = ex;
                await Task.Delay(Backoff(attempt), cancellationToken).ConfigureAwait(false);
            }
        }

        throw lastException ?? new InvalidOperationException("Failed to fetch league game log.");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _http.Dispose();
        _disposed = true;
    }

    private static string BuildUrl(string season, string playerOrTeam)
    {
        var query = new Dictionary<string, string>
        {
            ["Counter"] = "0",
            ["Direction"] = "DESC",
            ["LeagueID"] = "00",
            ["PlayerOrTeam"] = playerOrTeam,
            ["Season"] = season,
            ["SeasonType"] = "Regular Season",
            ["Sorter"] = "DATE"
        };

        return Endpoint + "?" + string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
    }

    private static HttpRequestMessage CreateRequest(string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation(
            "User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        request.Headers.TryAddWithoutValidation("Referer", "https://www.nba.com/");
        request.Headers.TryAddWithoutValidation("Origin", "https://www.nba.com");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.TryAddWithoutValidation("Accept", "application/json, text/plain, */*");
        request.Headers.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");
        request.Headers.TryAddWithoutValidation("x-nba-stats-origin", "stats");
        request.Headers.TryAddWithoutValidation("x-nba-stats-token", "true");
        return request;
    }

    private static bool IsTransient(HttpStatusCode statusCode)
    {
        int value = (int)statusCode;
        return statusCode == HttpStatusCode.RequestTimeout
            || statusCode == HttpStatusCode.TooManyRequests
            || value >= 500;
    }

    private static bool IsRetriable(Exception ex)
    {
        return ex is HttpRequestException or TaskCanceledException or IOException;
    }

    private static TimeSpan Backoff(int attempt)
    {
        return TimeSpan.FromMilliseconds(1000 * attempt);
    }
}
