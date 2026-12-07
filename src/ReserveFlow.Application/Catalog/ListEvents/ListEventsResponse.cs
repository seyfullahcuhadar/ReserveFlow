namespace ReserveFlow.Application.Catalog.ListEvents;

public sealed record EventListItem(
    Guid Id, Guid OrganizerId, Guid VenueId, string Title, string Description,
    DateTime StartAtUtc, DateTime EndAtUtc);

public sealed record ListEventsResponse(
    IReadOnlyList<EventListItem> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
