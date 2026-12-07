using FluentValidation;
using ReserveFlow.Application.Messaging;
using ReserveFlow.Application.Validation;
using ReserveFlow.Domain.Abstractions;

namespace ReserveFlow.Application.Catalog.ListEvents;

public sealed class ListEventsQueryHandler(
    IValidator<ListEventsQuery> validator,
    IEventReadRepository eventReadRepository) : IQueryHandler<ListEventsQuery, ListEventsResponse>
{
    public async Task<Result<ListEventsResponse>> Handle(ListEventsQuery query, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result.Failure<ListEventsResponse>(validation.ToError());
        }

        return await eventReadRepository.ListPublishedAsync(query.Page, query.PageSize, cancellationToken);
    }
}
