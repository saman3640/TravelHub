using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;

namespace TravelHub.Organization.Domain.ValueObjects;

/// <summary>
/// Short public identifier of a tenant, for example "TEHRAN-01".
/// It is immutable after creation: business documents refer to it.
/// </summary>
public sealed partial class TenantCode : ValueObject
{
    // Required by EF Core materialization.
    private TenantCode() => Value = string.Empty;

    private TenantCode(string value) => Value = value;

    public string Value { get; private set; }

    public static TenantCode Create(string? value)
    {
        var normalized = value?.Trim().ToUpperInvariant();

        if (normalized is null || !Pattern().IsMatch(normalized))
        {
            throw DomainException.Create(
                "tenant_code.invalid",
                "A tenant code must have 3 to 20 characters: A-Z, 0-9 and '-'.");
        }

        return new TenantCode(normalized);
    }

    public override string ToString() => Value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    [GeneratedRegex("^[A-Z0-9][A-Z0-9-]{2,19}$")]
    private static partial Regex Pattern();
}
