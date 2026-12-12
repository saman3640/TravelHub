namespace BuildingBlocks.Contracts;

/// <summary>
/// Marker for messages published to the message broker and consumed by another service.
/// Every integration event is a versioned contract: never change a published event in a
/// breaking way, add a new version instead (for example WalletDebitedV2).
/// </summary>
public interface IIntegrationEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredOn { get; }

    /// <summary>Logical service that published the event, for example "wallet".</summary>
    string Source { get; }
}
