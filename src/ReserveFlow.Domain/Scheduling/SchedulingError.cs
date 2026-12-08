using ReserveFlow.Domain.Abstractions;

namespace ReserveFlow.Domain.Scheduling;

public static class SchedulingError
{
    public static readonly Error UserRequired = new("Scheduling.UserRequired", "UserId is required.", ErrorType.Validation);
    public static readonly Error UserNotFound = new("Scheduling.UserNotFound", "User was not found.", ErrorType.Validation);
    public static readonly Error ProviderNotFound = new("Scheduling.ProviderNotFound", "Provider was not found.", ErrorType.Validation);
    public static readonly Error ProviderAlreadyExists = new("Scheduling.ProviderAlreadyExists", "Provider profile already exists for this user.", ErrorType.Conflict);
    public static readonly Error DisplayNameInvalid = new("Scheduling.DisplayNameInvalid", "Display name is required and must not exceed 200 characters.", ErrorType.Validation);
    public static readonly Error SpecialtyInvalid = new("Scheduling.SpecialtyInvalid", "Specialty is required and must not exceed 200 characters.", ErrorType.Validation);
    public static readonly Error DurationInvalid = new("Scheduling.DurationInvalid", "Default duration must be between 1 and 1440 minutes.", ErrorType.Validation);
    public static readonly Error DayInvalid = new("Scheduling.DayInvalid", "DayOfWeek must be between Sunday (0) and Saturday (6).", ErrorType.Validation);
    public static readonly Error TimeRangeInvalid = new("Scheduling.TimeRangeInvalid", "StartTime must be earlier than EndTime within the same day.", ErrorType.Validation);
    public static readonly Error AvailabilityRequired = new("Scheduling.AvailabilityRequired", "Availability must be a list; use an empty list to clear the schedule.", ErrorType.Validation);
    public static readonly Error AvailabilityOverlap = new("Scheduling.AvailabilityOverlap", "Active availability ranges must not overlap on the same day.", ErrorType.Validation);
}
