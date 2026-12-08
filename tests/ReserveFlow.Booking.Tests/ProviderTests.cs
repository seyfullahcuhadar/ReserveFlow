using ReserveFlow.Domain.Scheduling;

namespace ReserveFlow.Booking.Tests;

public class ProviderTests
{
    [Fact]
    public void Create_ValidProfile_TrimsFieldsAndStartsActiveWithoutAvailability()
    {
        var userId = Guid.NewGuid();
        var result = Provider.Create(userId, "  Ayse Yilmaz  ", "  Career consulting  ", 30);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.Equal(userId, result.Value.UserId);
        Assert.Equal("Ayse Yilmaz", result.Value.DisplayName);
        Assert.Equal("Career consulting", result.Value.Specialty);
        Assert.Equal(30, result.Value.DefaultDurationMinutes);
        Assert.Equal(ProviderStatus.Active, result.Value.Status);
        Assert.Empty(result.Value.WeeklyAvailability);
    }

    [Fact]
    public void SetAvailability_AllowsDifferentDaysSplitShiftsAndAdjacentRanges()
    {
        var provider = CreateProvider();
        var ranges = new[]
        {
            Range(DayOfWeek.Monday, 13, 17),
            Range(DayOfWeek.Tuesday, 14, 18),
            Range(DayOfWeek.Monday, 9, 12),
            Range(DayOfWeek.Monday, 12, 13)
        };

        Assert.True(provider.SetWeeklyAvailability(ranges).IsSuccess);
        Assert.Equal(4, provider.WeeklyAvailability.Count);
        Assert.Equal("Ayse", provider.DisplayName);
    }

    [Theory]
    [InlineData(9, 12)] // duplicate
    [InlineData(10, 11)] // contained
    [InlineData(8, 13)] // enclosing
    [InlineData(11, 14)] // partial overlap
    public void SetAvailability_OverlapIsRejectedWithoutChangingExistingSchedule(int start, int end)
    {
        var provider = CreateProvider();
        var existing = Range(DayOfWeek.Friday, 10, 15);
        provider.SetWeeklyAvailability([existing]);

        var result = provider.SetWeeklyAvailability([Range(DayOfWeek.Monday, start, end), Range(DayOfWeek.Monday, 9, 12)]);

        Assert.Equal(SchedulingError.AvailabilityOverlap, result.Error);
        Assert.Same(existing, Assert.Single(provider.WeeklyAvailability));
    }

    [Fact]
    public void SetAvailability_InactiveRangeDoesNotBlockActiveRange()
    {
        var provider = CreateProvider();

        var result = provider.SetWeeklyAvailability([Range(DayOfWeek.Monday, 9, 12), Range(DayOfWeek.Monday, 10, 11, false)]);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, provider.WeeklyAvailability.Count);
    }

    [Fact]
    public void SetAvailability_ReplacesAllDaysAndEmptyListClearsSchedule()
    {
        var provider = CreateProvider();
        provider.SetWeeklyAvailability([Range(DayOfWeek.Monday, 9, 12)]);
        var replacement = Range(DayOfWeek.Tuesday, 14, 17);

        Assert.True(provider.SetWeeklyAvailability([replacement]).IsSuccess);
        Assert.Same(replacement, Assert.Single(provider.WeeklyAvailability));
        Assert.True(provider.SetWeeklyAvailability([]).IsSuccess);
        Assert.Empty(provider.WeeklyAvailability);
    }

    [Fact]
    public void SetAvailability_CopiesInputAndExposesReadOnlyCollection()
    {
        var provider = CreateProvider();
        var ranges = new List<WeeklyAvailability> { Range(DayOfWeek.Monday, 9, 12) };
        provider.SetWeeklyAvailability(ranges);
        ranges.Clear();

        Assert.Single(provider.WeeklyAvailability);
        Assert.Throws<NotSupportedException>(() => ((IList<WeeklyAvailability>)provider.WeeklyAvailability).Clear());
    }

    [Theory]
    [InlineData(9, 9)]
    [InlineData(17, 9)]
    [InlineData(22, 2)]
    public void Availability_EmptyReversedOrOvernightRangeIsRejected(int start, int end)
    {
        var result = WeeklyAvailability.Create(DayOfWeek.Monday, new TimeOnly(start, 0), new TimeOnly(end, 0), true);
        Assert.Equal(SchedulingError.TimeRangeInvalid, result.Error);
    }

    private static Provider CreateProvider() => Provider.Create(Guid.NewGuid(), "Ayse", "Consulting", 30).Value;

    private static WeeklyAvailability Range(DayOfWeek day, int start, int end, bool active = true) =>
        WeeklyAvailability.Create(day, new TimeOnly(start, 0), new TimeOnly(end, 0), active).Value;
}
