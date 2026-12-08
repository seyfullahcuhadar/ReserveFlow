using ReserveFlow.Application.Scheduling.SetWeeklyAvailability;

namespace ReserveFlow.Api.Controllers.Scheduling.Dtos;

public sealed record SetWeeklyAvailabilityRequest(IReadOnlyList<WeeklyAvailabilityDto>? Availability);
