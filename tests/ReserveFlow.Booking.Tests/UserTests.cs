using ReserveFlow.Application.Users.RegisterUser;
using ReserveFlow.Application.Users.LoginUser;
using ReserveFlow.Domain.Shared;
using ReserveFlow.Domain.Users;

namespace ReserveFlow.Booking.Tests;

public class UserTests
{
    [Fact]
    public void Email_Create_ShouldNormalize()
    {
        var result = Email.Create("  Admin@Example.COM ");

        Assert.True(result.IsSuccess);
        Assert.Equal("admin@example.com", result.Value.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("@missing-local.com")]
    public void UserCommands_ShouldRejectInvalidEmail(string value)
    {
        var register = new RegisterUserCommandValidator();
        var login = new LoginUserCommandValidator();

        Assert.False(register.Validate(new RegisterUserCommand(value, "password123")).IsValid);
        Assert.False(login.Validate(new LoginUserCommand(value, "password123")).IsValid);
    }

    [Fact]
    public void User_Register_ShouldCreateActiveCustomerWithHash()
    {
        var email = Email.Create("customer@example.com").Value;
        var createdAt = new DateTime(2026, 7, 12, 12, 0, 0, DateTimeKind.Utc);

        var result = User.Register(email, "hashed-password", createdAt);

        Assert.True(result.IsSuccess);
        var user = result.Value;
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Equal("hashed-password", user.PasswordHash);
        Assert.Contains(RoleName.Customer, user.Roles);
        Assert.Single(user.GetDomainEvents());
        Assert.Equal(createdAt, Assert.IsType<UserRegisteredDomainEvent>(user.GetDomainEvents()[0]).OccurredOnUtc);
    }

    [Fact]
    public void User_Register_ShouldRejectMissingPasswordHash()
    {
        var email = Email.Create("customer@example.com").Value;

        var result = User.Register(email, " ", DateTime.UtcNow);

        Assert.True(result.IsFailure);
        Assert.Equal(UserError.PasswordHashRequired, result.Error);
    }
}
