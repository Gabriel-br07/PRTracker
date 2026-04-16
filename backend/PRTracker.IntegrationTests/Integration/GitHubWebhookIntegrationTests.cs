using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using PRTracker.IntegrationTests.Infrastructure;

namespace PRTracker.IntegrationTests.Integration;

[Collection("Api")]
public sealed class GitHubWebhookIntegrationTests
{
    private const string WebhookSecret = "test-webhook-secret";
    private readonly PostgresApiFixture _fixture;

    public GitHubWebhookIntegrationTests(PostgresApiFixture fixture) => _fixture = fixture;

    [SkippableFact]
    public async Task Should_accept_signed_payload_and_return_duplicate_when_delivery_replayed()
    {
        Skip.If(_fixture.InfrastructureSkipReason is not null, _fixture.InfrastructureSkipReason!);
        var client = _fixture.Client!;
        const string body = """{"action":"opened","installation":{"id":42}}""";
        var bytes = Encoding.UTF8.GetBytes(body);
        var signature = ComputeGitHubSignature(WebhookSecret, bytes);
        var deliveryId = Guid.NewGuid().ToString();

        using (var first = CreateRequest(bytes, signature, deliveryId))
        {
            var accepted = await client.SendAsync(first);
            accepted.StatusCode.Should().Be(HttpStatusCode.OK);
            var acceptedJson = await JsonDocument.ParseAsync(await accepted.Content.ReadAsStreamAsync());
            acceptedJson.RootElement.GetProperty("status").GetString().Should().Be("accepted");
        }

        using (var second = CreateRequest(bytes, signature, deliveryId))
        {
            var duplicate = await client.SendAsync(second);
            duplicate.StatusCode.Should().Be(HttpStatusCode.OK);
            var dupJson = await JsonDocument.ParseAsync(await duplicate.Content.ReadAsStreamAsync());
            dupJson.RootElement.GetProperty("status").GetString().Should().Be("duplicate");
        }
    }

    [SkippableFact]
    public async Task Concurrent_requests_with_same_delivery_id_are_idempotent_without_500()
    {
        Skip.If(_fixture.InfrastructureSkipReason is not null, _fixture.InfrastructureSkipReason!);
        var client = _fixture.Client!;
        const string body = """{"action":"opened","installation":{"id":99}}""";
        var bytes = Encoding.UTF8.GetBytes(body);
        var signature = ComputeGitHubSignature(WebhookSecret, bytes);
        var deliveryId = Guid.NewGuid().ToString();

        using var first = CreateRequest(bytes, signature, deliveryId);
        using var second = CreateRequest(bytes, signature, deliveryId);

        var task1 = client.SendAsync(first);
        var task2 = client.SendAsync(second);
        var response1 = await task1;
        var response2 = await task2;

        response1.StatusCode.Should().Be(HttpStatusCode.OK);
        response2.StatusCode.Should().Be(HttpStatusCode.OK);

        async Task<string> ReadStatusAsync(HttpResponseMessage r)
        {
            var json = await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync());
            return json.RootElement.GetProperty("status").GetString() ?? "";
        }

        var status1 = await ReadStatusAsync(response1);
        var status2 = await ReadStatusAsync(response2);
        new[] { status1, status2 }.Should().BeEquivalentTo(new[] { "accepted", "duplicate" });
    }

    private static HttpRequestMessage CreateRequest(byte[] body, string signature, string deliveryId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/github/webhooks")
        {
            Content = new ByteArrayContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        request.Headers.Add("X-GitHub-Delivery", deliveryId);
        request.Headers.Add("X-GitHub-Event", "installation");
        request.Headers.Add("X-Hub-Signature-256", signature);
        return request;
    }

    private static string ComputeGitHubSignature(string secret, byte[] payload)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), payload);
        return "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
    }
}
