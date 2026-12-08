using FluentValidation;
using ReserveFlow.Application.Messaging;
using ReserveFlow.Application.Validation;
using ReserveFlow.Domain.Abstractions;
using ReserveFlow.Domain.Scheduling;
using ReserveFlow.Domain.Users;

namespace ReserveFlow.Application.Scheduling.CreateProvider;

public sealed class CreateProviderCommandHandler(
    IValidator<CreateProviderCommand> validator,
    IUserRepository userRepository,
    IProviderRepository providerRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<CreateProviderCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreateProviderCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result.Failure<Guid>(validation.ToError());
        }

        if (!await userRepository.ExistsByIdAsync(command.UserId, cancellationToken))
        {
            return Result.Failure<Guid>(SchedulingError.UserNotFound);
        }

        if (await providerRepository.ExistsByUserIdAsync(command.UserId, cancellationToken))
        {
            return Result.Failure<Guid>(SchedulingError.ProviderAlreadyExists);
        }

        var result = Provider.Create(command.UserId, command.DisplayName, command.Specialty,
            command.DefaultDurationMinutes);
        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        providerRepository.Add(result.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return result.Value.Id;
    }
}
