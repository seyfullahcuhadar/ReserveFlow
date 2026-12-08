using ReserveFlow.Application.Scheduling.CreateProvider;
using ReserveFlow.Application.Scheduling.SetWeeklyAvailability;
using ReserveFlow.Domain.Abstractions;
using ReserveFlow.Domain.Scheduling;
using ReserveFlow.Domain.Shared;
using ReserveFlow.Domain.Users;

namespace ReserveFlow.Booking.Tests;

public class SchedulingHandlerTests
{
    [Fact]
    public async Task Create_ExistingUser_AddsActiveProviderAndSavesWithCancellation()
    {
        var store = new StubStore();
        var handler = CreateHandler(store);
        var userId = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();

        var result = await handler.HandleAsync(new CreateProviderCommand(userId, "Ayse", "Consulting", 30), cancellation.Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(result.Value, store.Provider!.Id);
        Assert.Equal(userId, store.Provider.UserId);
        Assert.Equal(1, store.SaveCount);
        Assert.Equal(cancellation.Token, store.Token);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task Create_MissingUserOrDuplicate_DoesNotSave(bool userExists, bool profileExists)
    {
        var store = new StubStore { UserExists = userExists, ProfileExists = profileExists };

        var result = await CreateHandler(store).HandleAsync(new CreateProviderCommand(Guid.NewGuid(), "Ayse", "Consulting", 30), CancellationToken.None);

        Assert.Equal(userExists ? SchedulingError.ProviderAlreadyExists : SchedulingError.UserNotFound, result.Error);
        Assert.Null(store.Provider);
        Assert.Equal(0, store.SaveCount);
    }

    [Theory]
    [InlineData("", "Consulting", 30)]
    [InlineData("Ayse", " ", 30)]
    [InlineData("Ayse", "Consulting", 0)]
    [InlineData("Ayse", "Consulting", 1441)]
    public async Task Create_InvalidProfile_DoesNotAccessPersistence(string name, string specialty, int duration)
    {
        var store = new StubStore();
        var result = await CreateHandler(store).HandleAsync(new CreateProviderCommand(Guid.NewGuid(), name, specialty, duration), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(0, store.ReadCount);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task SetAvailability_ValidReplacement_SavesNewScheduleWithCancellation()
    {
        var store = WithProvider();
        var command = new SetWeeklyAvailabilityCommand(store.Provider!.Id,
        [
            new(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 0)),
            new(DayOfWeek.Tuesday, new TimeOnly(14, 0), new TimeOnly(17, 0))
        ]);
        using var cancellation = new CancellationTokenSource();

        var result = await AvailabilityHandler(store).HandleAsync(command, cancellation.Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, store.Provider.WeeklyAvailability.Count);
        Assert.Equal(1, store.SaveCount);
        Assert.Equal(cancellation.Token, store.Token);
    }

    [Fact]
    public async Task SetAvailability_UnknownProvider_DoesNotSave()
    {
        var store = new StubStore();
        var result = await AvailabilityHandler(store).HandleAsync(new SetWeeklyAvailabilityCommand(Guid.NewGuid(), []), CancellationToken.None);

        Assert.Equal(SchedulingError.ProviderNotFound, result.Error);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task SetAvailability_Overlap_DoesNotSaveOrMutateExistingSchedule()
    {
        var store = WithProvider();
        var existing = WeeklyAvailability.Create(DayOfWeek.Friday, new TimeOnly(10, 0), new TimeOnly(12, 0), true).Value;
        store.Provider!.SetWeeklyAvailability([existing]);

        var result = await AvailabilityHandler(store).HandleAsync(new SetWeeklyAvailabilityCommand(store.Provider.Id,
        [
            new(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 0)),
            new(DayOfWeek.Monday, new TimeOnly(11, 0), new TimeOnly(13, 0))
        ]), CancellationToken.None);

        Assert.Equal(SchedulingError.AvailabilityOverlap, result.Error);
        Assert.Same(existing, Assert.Single(store.Provider.WeeklyAvailability));
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task SetAvailability_EmptyList_ClearsAndSaves()
    {
        var store = WithProvider();
        store.Provider!.SetWeeklyAvailability([WeeklyAvailability.Create(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 0), true).Value]);

        var result = await AvailabilityHandler(store).HandleAsync(new SetWeeklyAvailabilityCommand(store.Provider.Id, []), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(store.Provider.WeeklyAvailability);
        Assert.Equal(1, store.SaveCount);
    }

    public static IEnumerable<object?[]> InvalidAvailability =>
    [
        [null],
        [new WeeklyAvailabilityDto[] { null! }],
        [new[] { new WeeklyAvailabilityDto((DayOfWeek)7, new TimeOnly(9, 0), new TimeOnly(12, 0)) }],
        [new[] { new WeeklyAvailabilityDto(DayOfWeek.Monday, new TimeOnly(12, 0), new TimeOnly(12, 0)) }],
        [new[] { new WeeklyAvailabilityDto(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(9, 0)) }]
    ];

    [Theory]
    [MemberData(nameof(InvalidAvailability))]
    public async Task SetAvailability_InvalidInput_DoesNotAccessPersistence(IReadOnlyList<WeeklyAvailabilityDto>? availability)
    {
        var store = WithProvider();
        var result = await AvailabilityHandler(store).HandleAsync(new SetWeeklyAvailabilityCommand(store.Provider!.Id, availability), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(0, store.ReadCount);
        Assert.Equal(0, store.SaveCount);
    }

    private static StubStore WithProvider() => new()
    {
        Provider = Provider.Create(Guid.NewGuid(), "Ayse", "Consulting", 30).Value
    };

    private static CreateProviderCommandHandler CreateHandler(StubStore store) =>
        new(new CreateProviderCommandValidator(), store, store, store);

    private static SetWeeklyAvailabilityCommandHandler AvailabilityHandler(StubStore store) =>
        new(new SetWeeklyAvailabilityCommandValidator(), store, store);

    private sealed class StubStore : IProviderRepository, IUserRepository, IUnitOfWork
    {
        public bool UserExists { get; init; } = true;
        public bool ProfileExists { get; init; }
        public Provider? Provider { get; set; }
        public int ReadCount { get; private set; }
        public int SaveCount { get; private set; }
        public CancellationToken Token { get; private set; }

        public Task<bool> ExistsByIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            ReadCount++;
            return Task.FromResult(UserExists);
        }

        public Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            ReadCount++;
            return Task.FromResult(ProfileExists);
        }

        public Task<Provider?> GetByIdAsync(Guid providerId, CancellationToken cancellationToken = default)
        {
            ReadCount++;
            return Task.FromResult(Provider?.Id == providerId ? Provider : null);
        }

        public void Add(Provider provider) => Provider = provider;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            Token = cancellationToken;
            return Task.FromResult(1);
        }

        public Task<bool> ExistsByEmailAsync(Email email, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<User?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(User user) => throw new NotSupportedException();
    }
}
