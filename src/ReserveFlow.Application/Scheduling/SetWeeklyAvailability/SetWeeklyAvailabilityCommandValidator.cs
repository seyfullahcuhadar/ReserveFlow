using FluentValidation;

namespace ReserveFlow.Application.Scheduling.SetWeeklyAvailability;

public sealed class SetWeeklyAvailabilityCommandValidator : AbstractValidator<SetWeeklyAvailabilityCommand>
{
    public SetWeeklyAvailabilityCommandValidator()
    {
        RuleFor(x => x.ProviderId).NotEmpty();
        RuleFor(x => x.Availability).NotNull();
        RuleForEach(x => x.Availability).NotNull().SetValidator(new WeeklyAvailabilityDtoValidator());
    }

    private sealed class WeeklyAvailabilityDtoValidator : AbstractValidator<WeeklyAvailabilityDto>
    {
        public WeeklyAvailabilityDtoValidator()
        {
            RuleFor(x => x.DayOfWeek).IsInEnum();
            RuleFor(x => x.StartTime).LessThan(x => x.EndTime);
        }
    }
}
