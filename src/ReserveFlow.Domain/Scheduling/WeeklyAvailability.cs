using ReserveFlow.Domain.Abstractions;

namespace ReserveFlow.Domain.Scheduling;

public sealed class WeeklyAvailability : Entity
{
    private WeeklyAvailability(Guid id, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, bool isActive)
        : base(id)
    {
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
        IsActive = isActive;
    }

    private WeeklyAvailability() { }

    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public bool IsActive { get; private set; }

    public static Result<WeeklyAvailability> Create(DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, bool isActive)
    {
        if (startTime >= endTime)
        {
            return Result.Failure<WeeklyAvailability>(SchedulingError.TimeRangeInvalid);
        }

        return new WeeklyAvailability(Guid.NewGuid(), dayOfWeek, startTime, endTime, isActive);
    }
}
