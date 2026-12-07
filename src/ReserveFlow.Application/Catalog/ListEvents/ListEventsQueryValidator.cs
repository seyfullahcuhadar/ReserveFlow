using FluentValidation;

namespace ReserveFlow.Application.Catalog.ListEvents;

public sealed class ListEventsQueryValidator : AbstractValidator<ListEventsQuery>
{
    public ListEventsQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThan(0);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q).Must(q => (long)(q.Page - 1) * q.PageSize <= int.MaxValue)
            .When(q => q.Page > 0 && q.PageSize is >= 1 and <= 100)
            .WithMessage("The requested page offset is too large.");
    }
}
