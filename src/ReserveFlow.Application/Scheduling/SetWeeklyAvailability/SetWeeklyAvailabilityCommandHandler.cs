using FluentValidation;
using ReserveFlow.Application.Messaging;
using ReserveFlow.Application.Validation;
using ReserveFlow.Domain.Abstractions;
using ReserveFlow.Domain.Scheduling;

namespace ReserveFlow.Application.Scheduling.SetWeeklyAvailability;

public sealed class SetWeeklyAvailabilityCommandHandler(
    IValidator<SetWeeklyAvailabilityCommand> validator,
    IProviderRepository providerRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<SetWeeklyAvailabilityCommand>
{
    public async Task<Result> HandleAsync(SetWeeklyAvailabilityCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result.Failure(validation.ToError());
        }

        var provider = await providerRepository.GetByIdAsync(command.ProviderId, cancellationToken);
        if (provider is null)
        {
            return Result.Failure(SchedulingError.ProviderNotFound);
        }

        var availability = new List<WeeklyAvailability>();
        foreach (var range in command.Availability!)
        {
            var result = WeeklyAvailability.Create(range.DayOfWeek, range.StartTime, range.EndTime, range.IsActive);
            if (result.IsFailure)
            {
                return Result.Failure(result.Error);
            }

            availability.Add(result.Value);
        }

        var replacement = provider.SetWeeklyAvailability(availability);
        if (replacement.IsFailure)
        {
            return replacement;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
