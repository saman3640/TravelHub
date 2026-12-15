namespace BuildingBlocks.Search;

public sealed class SearchOptions
{
    public const string SectionName = "Search";

    public bool Enabled { get; set; }

    public string Url { get; set; } = "http://localhost:9200";

    public string Index { get; set; } = "reservations";
}
