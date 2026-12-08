using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReserveFlow.Domain.Scheduling;

namespace ReserveFlow.Infrastructure.Configurations;

internal sealed class ProviderConfiguration : IEntityTypeConfiguration<Provider>
{
    public void Configure(EntityTypeBuilder<Provider> builder)
    {
        builder.ToTable("providers");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.UserId).HasColumnName("user_id").IsRequired();
        builder.HasIndex(p => p.UserId).IsUnique();
        builder.Property(p => p.DisplayName).HasColumnName("display_name").HasMaxLength(200).IsRequired();
        builder.Property(p => p.Specialty).HasColumnName("specialty").HasMaxLength(200).IsRequired();
        builder.Property(p => p.DefaultDurationMinutes).HasColumnName("default_duration_minutes").IsRequired();
        builder.Property(p => p.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32).IsRequired();

        builder.Ignore(p => p.WeeklyAvailability);
        builder.OwnsMany<WeeklyAvailability>("_weeklyAvailability", availability =>
        {
            availability.ToTable("weekly_availability");
            availability.WithOwner().HasForeignKey("provider_id");
            availability.HasKey(a => a.Id);
            availability.Property(a => a.Id).ValueGeneratedNever();
            availability.Property(a => a.DayOfWeek).HasColumnName("day_of_week").IsRequired();
            availability.Property(a => a.StartTime).HasColumnName("start_time").IsRequired();
            availability.Property(a => a.EndTime).HasColumnName("end_time").IsRequired();
            availability.Property(a => a.IsActive).HasColumnName("is_active").IsRequired();
        });
    }
}
