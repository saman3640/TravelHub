namespace Organization.Application.Abstractions;

public sealed record TenantStatusFilter(Guid? GsaId, string? Status);
