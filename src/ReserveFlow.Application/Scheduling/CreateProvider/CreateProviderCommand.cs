using ReserveFlow.Application.Messaging;

namespace ReserveFlow.Application.Scheduling.CreateProvider;

public sealed record CreateProviderCommand(Guid UserId, string DisplayName, string Specialty, int DefaultDurationMinutes) : ICommand<Guid>;
