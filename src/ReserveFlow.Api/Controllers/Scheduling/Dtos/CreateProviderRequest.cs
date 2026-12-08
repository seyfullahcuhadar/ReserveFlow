namespace ReserveFlow.Api.Controllers.Scheduling.Dtos;

public sealed record CreateProviderRequest(Guid UserId, string DisplayName, string Specialty, int DefaultDurationMinutes);
