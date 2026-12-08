using ReserveFlow.Domain.Abstractions;

namespace ReserveFlow.Domain.Shared;

public sealed class Email : ValueObject
{
    private Email(string value)
    {
        Value = value;
    }

    // EF Core materialization
    private Email()
    {
        Value = null!;
    }

    public string Value { get; private set; }

    public static Result<Email> Create(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();

        return new Email(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

}
