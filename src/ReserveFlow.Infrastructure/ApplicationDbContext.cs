using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ReserveFlow.Domain.Abstractions;
using ReserveFlow.Domain.Catalog;
using ReserveFlow.Domain.Scheduling;
using ReserveFlow.Domain.Users;

namespace ReserveFlow.Infrastructure;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, TimeProvider timeProvider)
    : DbContext(options), IUnitOfWork
{
    public const string CreatedAtUtcPropertyName = "CreatedAtUtc";

    public DbSet<User> Users => Set<User>();

    public DbSet<OrganizerProfile> OrganizerProfiles => Set<OrganizerProfile>();

    public DbSet<Venue> Venues => Set<Venue>();

    public DbSet<Event> Events => Set<Event>();

    public DbSet<Provider> Providers => Set<Provider>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        base.OnModelCreating(modelBuilder);

        // Include owned entities, but exclude value objects sharing their owner's table.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(type => typeof(Entity).IsAssignableFrom(type.ClrType)))
        {
            var property = entityType.AddProperty(CreatedAtUtcPropertyName, typeof(DateTime));
            property.SetColumnName("created_at_utc");
            property.IsNullable = false;
            property.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetCreationTimes();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        SetCreationTimes();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void SetCreationTimes()
    {
        var addedEntries = ChangeTracker.Entries<Entity>()
            .Where(entry => entry.State == EntityState.Added)
            .ToList();

        if (addedEntries.Count == 0)
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var entry in addedEntries)
        {
            entry.Property<DateTime>(CreatedAtUtcPropertyName).CurrentValue = utcNow;
        }
    }
}
