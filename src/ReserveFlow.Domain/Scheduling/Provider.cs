using ReserveFlow.Domain.Abstractions;

namespace ReserveFlow.Domain.Scheduling;

public sealed class Provider : AggregateRoot
{
    private readonly List<WeeklyAvailability> _weeklyAvailability = [];

    private Provider(Guid id, Guid userId, string displayName, string specialty, int defaultDurationMinutes)
        : base(id)
    {
        UserId = userId;
        DisplayName = displayName;
        Specialty = specialty;
        DefaultDurationMinutes = defaultDurationMinutes;
        Status = ProviderStatus.Active;
    }

    private Provider() { }

    public Guid UserId { get; private set; }
    public string DisplayName { get; private set; } = null!;
    public string Specialty { get; private set; } = null!;
    public int DefaultDurationMinutes { get; private set; }
    public ProviderStatus Status { get; private set; }
    public IReadOnlyList<WeeklyAvailability> WeeklyAvailability => _weeklyAvailability.AsReadOnly();

    public static Result<Provider> Create(Guid userId, string displayName, string specialty, int defaultDurationMinutes)
    {
        return new Provider(Guid.NewGuid(), userId, displayName.Trim(), specialty.Trim(), defaultDurationMinutes);
    }

    public Result SetWeeklyAvailability(IEnumerable<WeeklyAvailability>? availability)
    {
        var ranges = availability!.ToList();
        foreach (var day in ranges.Where(range => range.IsActive).GroupBy(range => range.DayOfWeek))
        {
            var ordered = day.OrderBy(range => range.StartTime).ToList();
            for (var i = 1; i < ordered.Count; i++)
            {
                if (ordered[i].StartTime < ordered[i - 1].EndTime)
                {
                    return Result.Failure(SchedulingError.AvailabilityOverlap);
                }
            }
        }

        // Validate the complete replacement before changing the existing schedule.
        _weeklyAvailability.Clear();
        _weeklyAvailability.AddRange(ranges);
        return Result.Success();
    }
}
