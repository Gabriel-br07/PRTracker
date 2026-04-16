using System.Net;
using System.Text.Json;
using FluentAssertions;
using PRTracker.IntegrationTests.Infrastructure;

namespace PRTracker.IntegrationTests.Integration;

[Collection("Api")]
public sealed class MetaAndHealthTests
{
    private readonly PostgresApiFixture _fixture;

    public MetaAndHealthTests(PostgresApiFixture fixture) => _fixture = fixture;

    [SkippableFact]
    public async Task Should_return_meta_on_root()
    {
        Skip.If(_fixture.InfrastructureSkipReason is not null, _fixture.InfrastructureSkipReason!);
        var client = _fixture.Client!;
        var response = await client.GetAsync("/");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        doc.RootElement.GetProperty("name").GetString().Should().Be("PRTracker");
        doc.RootElement.GetProperty("status").GetString().Should().Be("running");
    }

    [SkippableFact]
    public async Task Should_return_ok_on_healthz()
    {
        Skip.If(_fixture.InfrastructureSkipReason is not null, _fixture.InfrastructureSkipReason!);
        var client = _fixture.Client!;
        var response = await client.GetAsync("/healthz");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        doc.RootElement.GetProperty("status").GetString().Should().Be("ok");
    }
}
