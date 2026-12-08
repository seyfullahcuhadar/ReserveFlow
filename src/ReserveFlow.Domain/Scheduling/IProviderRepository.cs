namespace ReserveFlow.Domain.Scheduling;

public interface IProviderRepository
{
    Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Provider?> GetByIdAsync(Guid providerId, CancellationToken cancellationToken = default);
    void Add(Provider provider);
}
