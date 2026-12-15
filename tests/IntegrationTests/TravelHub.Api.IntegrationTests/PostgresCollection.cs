namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// One database fixture for the whole test run. Without this, each class made its own
/// fixture and truncated the shared tables while another class was still working.
/// </summary>
[CollectionDefinition(Name)]
public sealed class PostgresTestGroup : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
