using ReserveFlow.Application.Messaging;

namespace ReserveFlow.Application.Scheduling.SetWeeklyAvailability;

public sealed record SetWeeklyAvailabilityCommand(Guid ProviderId, IReadOnlyList<WeeklyAvailabilityDto>? Availability) : ICommand;

public sealed record WeeklyAvailabilityDto(DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, bool IsActive = true);
