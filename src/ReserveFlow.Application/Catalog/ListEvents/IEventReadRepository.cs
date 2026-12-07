namespace ReserveFlow.Application.Catalog.ListEvents;

public interface IEventReadRepository
{
    Task<ListEventsResponse> ListPublishedAsync(int page, int pageSize, CancellationToken cancellationToken);
}
