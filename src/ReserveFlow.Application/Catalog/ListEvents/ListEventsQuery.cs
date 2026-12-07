using ReserveFlow.Application.Messaging;

namespace ReserveFlow.Application.Catalog.ListEvents;

public sealed record ListEventsQuery(int Page = 1, int PageSize = 20) : IQuery<ListEventsResponse>;
