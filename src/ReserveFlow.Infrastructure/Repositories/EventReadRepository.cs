using Microsoft.EntityFrameworkCore;
using ReserveFlow.Application.Catalog.ListEvents;
using ReserveFlow.Domain.Catalog;

namespace ReserveFlow.Infrastructure.Repositories;

public sealed class EventReadRepository(ApplicationDbContext dbContext) : IEventReadRepository
{
    public async Task<ListEventsResponse> ListPublishedAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var events = dbContext.Events.AsNoTracking().Where(e => e.Status == EventStatus.Published);
        var totalCount = await events.CountAsync(cancellationToken);
        var items = await events
            .OrderBy(e => e.StartAtUtc)
            .ThenBy(e => e.Id)
            .Skip(checked((page - 1) * pageSize))
            .Take(pageSize)
            .Select(e => new EventListItem(
                e.Id, e.OrganizerId, e.VenueId, e.Title, e.Description, e.StartAtUtc, e.EndAtUtc))
            .ToListAsync(cancellationToken);

        return new ListEventsResponse(items, page, pageSize, totalCount);
    }
}
