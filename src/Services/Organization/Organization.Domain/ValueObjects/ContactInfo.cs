using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;

namespace TravelHub.Organization.Domain.ValueObjects;

/// <summary>How the platform reaches a tenant. Two contacts are equal when all three parts are equal.</summary>
public sealed class ContactInfo : ValueObject
{
    // Required by EF Core materialization.
    private ContactInfo()
    {
        Email = string.Empty;
        Phone = string.Empty;
        Address = string.Empty;
    }

    private ContactInfo(string email, string phone, string address)
    {
        Email = email;
        Phone = phone;
        Address = address;
    }

    public string Email { get; private set; }

    public string Phone { get; private set; }

    public string Address { get; private set; }

    public static ContactInfo Create(string? email, string? phone, string? address)
    {
        var normalizedEmail = email?.Trim().ToLowerInvariant();
        var normalizedPhone = phone?.Trim();
        var normalizedAddress = address?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedEmail)
            || normalizedEmail.Length > 256
            || normalizedEmail.IndexOf('@', StringComparison.Ordinal) <= 0
            || normalizedEmail.EndsWith('@'))
        {
            throw DomainException.Create(
                "contact.email_invalid",
                $"'{email}' is not a valid e-mail address.");
        }

        if (string.IsNullOrWhiteSpace(normalizedPhone)
            || normalizedPhone.Length is < 6 or > 32
            || !normalizedPhone.All(c => char.IsAsciiDigit(c) || c is '+' or '-' or ' '))
        {
            throw DomainException.Create(
                "contact.phone_invalid",
                $"'{phone}' is not a valid phone number.");
        }

        if (string.IsNullOrWhiteSpace(normalizedAddress) || normalizedAddress.Length > 256)
        {
            throw DomainException.Create("contact.address_invalid", "An address is required (max 256 characters).");
        }

        return new ContactInfo(normalizedEmail, normalizedPhone, normalizedAddress);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Email;
        yield return Phone;
        yield return Address;
    }
}
