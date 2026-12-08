using Microsoft.EntityFrameworkCore;
using ReserveFlow.Domain.Scheduling;

namespace ReserveFlow.Infrastructure.Repositories;

public sealed class ProviderRepository(ApplicationDbContext dbContext) : IProviderRepository
{
    public Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Providers.AnyAsync(p => p.UserId == userId, cancellationToken);

    public Task<Provider?> GetByIdAsync(Guid providerId, CancellationToken cancellationToken = default) =>
        dbContext.Providers.FirstOrDefaultAsync(p => p.Id == providerId, cancellationToken);

    public void Add(Provider provider) => dbContext.Providers.Add(provider);
}
