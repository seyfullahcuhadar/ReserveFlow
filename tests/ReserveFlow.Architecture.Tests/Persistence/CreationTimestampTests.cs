using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using ReserveFlow.Domain.Abstractions;
using ReserveFlow.Domain.Catalog;
using ReserveFlow.Domain.Scheduling;
using ReserveFlow.Domain.Shared;
using ReserveFlow.Domain.Users;
using ReserveFlow.Infrastructure;
using Event = ReserveFlow.Domain.Catalog.Event;

namespace ReserveFlow.Architecture.Tests.Persistence;

public class CreationTimestampTests
{
    private const string Timestamp = ApplicationDbContext.CreatedAtUtcPropertyName;

    [Fact]
    public void Model_MapsCreationTimeForEntitiesIncludingOwnedCollectionsButNotValueObjects()
    {
        using var context = CreateContext(new TestClock());
        var entities = context.Model.GetEntityTypes().Where(type => typeof(Entity).IsAssignableFrom(type.ClrType)).ToList();

        Assert.NotEmpty(entities);
        Assert.Contains(entities, entity => entity.ClrType == typeof(TicketType) && entity.IsOwned());
        Assert.Contains(entities, entity => entity.ClrType == typeof(WeeklyAvailability) && entity.IsOwned());
        Assert.All(entities, entity =>
        {
            var property = Assert.IsAssignableFrom<IProperty>(entity.FindProperty(Timestamp));
            Assert.True(property.IsShadowProperty());
            Assert.Equal(typeof(DateTime), property.ClrType);
            Assert.False(property.IsNullable);
            Assert.Equal("created_at_utc", property.GetColumnName());
            Assert.Equal(PropertySaveBehavior.Ignore, property.GetAfterSaveBehavior());
        });
        Assert.All(context.Model.GetEntityTypes().Where(type => typeof(ValueObject).IsAssignableFrom(type.ClrType)),
            type => Assert.Null(type.FindProperty(Timestamp)));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task SaveChanges_AllOverloads_AssignOneUtcTimeToNewRootsAndOwnedEntities(bool async, bool explicitAcceptFlag)
    {
        var clock = new TestClock();
        await using var context = CreateContext(clock);
        var occurredOnUtc = clock.Now.UtcDateTime.AddMinutes(-5);
        var user = User.Register(Email.Create("audit@example.com").Value, "hashed", occurredOnUtc).Value;
        var organizer = OrganizerProfile.Create(user.Id, "Organizer", null, occurredOnUtc);
        var venue = Venue.Create("Hall", Address.Create("Street", "City", "TR").Value, 100, "Europe/Istanbul", occurredOnUtc).Value;
        var @event = Event.CreateDraft(organizer.Id, venue.Id, "Event", "Description", occurredOnUtc.AddDays(1), occurredOnUtc.AddDays(2), occurredOnUtc).Value;
        @event.AddTicketType("General", Money.Create(100m).Value, 10, occurredOnUtc, occurredOnUtc.AddHours(1));
        var provider = Provider.Create(user.Id, "Provider", "Consulting", 30).Value;
        provider.SetWeeklyAvailability([WeeklyAvailability.Create(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 0), true).Value]);
        context.AddRange(user, organizer, venue, @event, provider);

        Assert.All(context.ChangeTracker.Entries<Entity>(), entry => Assert.Equal(default, entry.Property<DateTime>(Timestamp).CurrentValue));
        if (async)
        {
            if (explicitAcceptFlag)
                await context.SaveChangesAsync(false, CancellationToken.None);
            else
                await context.SaveChangesAsync(CancellationToken.None);
        }
        else
        {
            if (explicitAcceptFlag)
                context.SaveChanges(false);
            else
                context.SaveChanges();
        }

        Assert.Equal(1, clock.ReadCount);
        Assert.Equal(7, context.ChangeTracker.Entries<Entity>().Count());
        Assert.All(context.ChangeTracker.Entries<Entity>(), entry =>
        {
            var timestamp = entry.Property<DateTime>(Timestamp).CurrentValue;
            Assert.Equal(clock.Now.UtcDateTime, timestamp);
            Assert.Equal(DateTimeKind.Utc, timestamp.Kind);
        });
        Assert.Equal(occurredOnUtc, Assert.Single(user.GetDomainEvents()).OccurredOnUtc);
    }

    [Fact]
    public async Task SaveChanges_ExistingRootKeepsOriginalTimeWhileNewOwnedRowsGetCurrentTime()
    {
        var clock = new TestClock();
        await using var context = CreateContext(clock);
        var provider = Provider.Create(Guid.NewGuid(), "Provider", "Consulting", 30).Value;
        provider.SetWeeklyAvailability([WeeklyAvailability.Create(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 0), true).Value]);
        context.Add(provider);
        await context.SaveChangesAsync();
        var original = context.Entry(provider).Property<DateTime>(Timestamp).CurrentValue;
        context.ChangeTracker.AcceptAllChanges();

        clock.Now = clock.Now.AddDays(1);
        provider.SetWeeklyAvailability([WeeklyAvailability.Create(DayOfWeek.Tuesday, new TimeOnly(13, 0), new TimeOnly(17, 0), true).Value]);
        await context.SaveChangesAsync();

        Assert.Equal(original, context.Entry(provider).Property<DateTime>(Timestamp).CurrentValue);
        Assert.Equal(clock.Now.UtcDateTime, context.Entry(Assert.Single(provider.WeeklyAvailability)).Property<DateTime>(Timestamp).CurrentValue);
    }

    [Fact]
    public async Task SaveChanges_ModifiedOrUnchangedEntitiesAreNotRestamped()
    {
        var clock = new TestClock();
        await using var context = CreateContext(clock);
        var occurredOnUtc = clock.Now.UtcDateTime;
        var @event = Event.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), "Event", "Description", occurredOnUtc.AddDays(7), occurredOnUtc.AddDays(8), occurredOnUtc).Value;
        context.Add(@event);
        await context.SaveChangesAsync();
        var original = context.Entry(@event).Property<DateTime>(Timestamp).CurrentValue;
        context.ChangeTracker.AcceptAllChanges();

        clock.Now = clock.Now.AddHours(1);
        @event.Cancel(clock.Now.UtcDateTime);
        await context.SaveChangesAsync();

        Assert.Equal(original, context.Entry(@event).Property<DateTime>(Timestamp).CurrentValue);
        Assert.Equal(1, clock.ReadCount);
        context.ChangeTracker.AcceptAllChanges();
        await context.SaveChangesAsync();
        Assert.Equal(original, context.Entry(@event).Property<DateTime>(Timestamp).CurrentValue);
        Assert.Equal(1, clock.ReadCount);
    }

    private static ApplicationDbContext CreateContext(TimeProvider clock)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=unused_creation_timestamp_test")
            .AddInterceptors(new SuppressDatabaseWrites())
            .Options;
        return new ApplicationDbContext(options, clock);
    }

    // Exercise the complete SaveChanges entry paths without a database dependency in CI.
    private sealed class SuppressDatabaseWrites : SaveChangesInterceptor
    {
        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result) =>
            InterceptionResult<int>.SuppressWithResult(0);

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 7, 15, 0, 0, TimeSpan.FromHours(3));
        public int ReadCount { get; private set; }

        public override DateTimeOffset GetUtcNow()
        {
            ReadCount++;
            return Now;
        }
    }
}
