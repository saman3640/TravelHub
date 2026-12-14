using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Ids;

namespace Organization.Application.Abstractions;

public interface IGsaRepository
{
    Task AddAsync(Gsa gsa, CancellationToken cancellationToken);

    /// <summary>Throws <c>gsa.not_found</c> when the GSA does not exist.</summary>
    Task<Gsa> GetByIdAsync(GsaId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Gsa>> ListAllAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
