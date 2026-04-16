using System.Net.Http.Headers;
using System.Text.Json;

namespace PRTracker.Infrastructure.GitHub;

public sealed class GitHubInstallationRepositoriesClient
{
    private readonly HttpClient _http;
    private readonly GitHubInstallationTokenProvider _tokenProvider;
    private readonly GitHubAppOptions _options;

    public GitHubInstallationRepositoriesClient(
        HttpClient http,
        GitHubInstallationTokenProvider tokenProvider,
        GitHubAppOptions options)
    {
        _http = http;
        _tokenProvider = tokenProvider;
        _options = options;
    }

    public async Task<IReadOnlyList<InstallationRepo>> ListRepos(long installationId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.AppId) || string.IsNullOrWhiteSpace(_options.PrivateKeyPem))
        {
            return Array.Empty<InstallationRepo>();
        }

        var token = await _tokenProvider.GetInstallationToken(installationId, ct);

        using var req = new HttpRequestMessage(HttpMethod.Get, $"{_options.ApiBaseUrl.TrimEnd('/')}/installation/repositories?per_page=100");
        req.Headers.Authorization = new AuthenticationHeaderValue("token", token);
        req.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        req.Headers.UserAgent.ParseAdd("PRTracker");
        req.Headers.Accept.ParseAdd("application/vnd.github+json");

        using var res = await _http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            throw new InvalidOperationException("Failed to list installation repositories.");
        }

        using var doc = JsonDocument.Parse(body);
        var repos = doc.RootElement.GetProperty("repositories")
            .EnumerateArray()
            .Select(r => new InstallationRepo(
                RepositoryId: r.GetProperty("id").GetInt64(),
                FullName: r.GetProperty("full_name").GetString() ?? "",
                Name: r.GetProperty("name").GetString() ?? "",
                OwnerLogin: r.GetProperty("owner").GetProperty("login").GetString() ?? "",
                IsPrivate: r.GetProperty("private").GetBoolean(),
                DefaultBranch: r.TryGetProperty("default_branch", out var db) ? db.GetString() ?? "" : "",
                Stars: r.TryGetProperty("stargazers_count", out var s) ? s.GetInt32() : 0
            ))
            .ToList();

        return repos;
    }

    public sealed record InstallationRepo(
        long RepositoryId,
        string FullName,
        string Name,
        string OwnerLogin,
        bool IsPrivate,
        string DefaultBranch,
        int Stars
    );
}

