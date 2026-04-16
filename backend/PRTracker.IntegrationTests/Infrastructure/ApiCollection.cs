namespace PRTracker.IntegrationTests.Infrastructure;

[CollectionDefinition("Api")]
public sealed class ApiCollection : ICollectionFixture<PostgresApiFixture>;
