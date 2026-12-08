using FluentValidation;

namespace ReserveFlow.Application.Scheduling.CreateProvider;

public sealed class CreateProviderCommandValidator : AbstractValidator<CreateProviderCommand>
{
    public CreateProviderCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Specialty).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DefaultDurationMinutes).InclusiveBetween(1, 1440);
    }
}
