using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace PRTracker.Infrastructure.GitHub;

public sealed class GitHubInstallationTokenProvider
{
    private readonly HttpClient _http;
    private readonly GitHubAppJwtFactory _jwtFactory;
    private readonly IMemoryCache _cache;
    private readonly ILogger<GitHubInstallationTokenProvider> _logger;
    private readonly GitHubAppOptions _options;

    public GitHubInstallationTokenProvider(
        HttpClient http,
        GitHubAppJwtFactory jwtFactory,
        IMemoryCache cache,
        ILogger<GitHubInstallationTokenProvider> logger,
        GitHubAppOptions options)
    {
        _http = http;
        _jwtFactory = jwtFactory;
        _cache = cache;
        _logger = logger;
        _options = options;
    }

    public async Task<string> GetInstallationToken(long installationId, CancellationToken ct)
    {
        var cacheKey = $"gh_installation_token:{installationId}";
        if (_cache.TryGetValue(cacheKey, out string? token) && !string.IsNullOrWhiteSpace(token))
        {
            return token;
        }

        var jwt = _jwtFactory.CreateJwt();
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_options.ApiBaseUrl.TrimEnd('/')}/app/installations/{installationId}/access_tokens");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        req.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        req.Headers.UserAgent.ParseAdd("PRTracker");
        req.Headers.Accept.ParseAdd("application/vnd.github+json");

        using var res = await _http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            _logger.LogWarning("Failed to get installation token. status={Status} body_len={BodyLen}", (int)res.StatusCode, body.Length);
            throw new InvalidOperationException("Failed to get GitHub installation token.");
        }

        using var doc = JsonDocument.Parse(body);
        var tokenValue = doc.RootElement.GetProperty("token").GetString();
        var expiresAt = doc.RootElement.GetProperty("expires_at").GetDateTimeOffset();

        if (string.IsNullOrWhiteSpace(tokenValue))
        {
            throw new InvalidOperationException("GitHub installation token missing.");
        }

        var ttl = expiresAt - DateTimeOffset.UtcNow - TimeSpan.FromMinutes(2);
        if (ttl < TimeSpan.FromMinutes(1))
        {
            ttl = TimeSpan.FromMinutes(1);
        }

        _cache.Set(cacheKey, tokenValue, ttl);
        return tokenValue;
    }
}

