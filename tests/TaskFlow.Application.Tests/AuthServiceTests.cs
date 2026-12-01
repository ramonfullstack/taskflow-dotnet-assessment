using TaskFlow.Application.Auth;
using TaskFlow.Domain.Users;

namespace TaskFlow.Application.Tests;

public sealed class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_normalizes_email_and_hashes_password()
    {
        var users = new InMemoryUserRepository();
        var passwords = new TestPasswordService();
        var service = new AuthService(users, passwords);

        var result = await service.RegisterAsync(new RegisterRequest("  PERSON@Example.COM ", " Person ", "Password7"), default);

        Assert.Equal("person@example.com", result.Email);
        Assert.Equal("Person", result.DisplayName);
        Assert.Equal("hashed:Password7", users.User!.PasswordHash);
        Assert.DoesNotContain("Password7", result.ToString());
    }

    [Theory]
    [InlineData("bad-email", "Valid Person", "Password7", "email")]
    [InlineData("Person <person@example.com>", "Valid Person", "Password7", "email")]
    [InlineData("person@example.com", "A", "Password7", "displayName")]
    [InlineData("person@example.com", "Valid Person", "short", "password")]
    public async Task RegisterAsync_rejects_invalid_input(string email, string displayName, string password, string field)
    {
        var service = new AuthService(new InMemoryUserRepository(), new TestPasswordService());

        var exception = await Assert.ThrowsAsync<AuthValidationException>(() =>
            service.RegisterAsync(new RegisterRequest(email, displayName, password), default));

        Assert.Equal(field, exception.Field);
    }

    [Fact]
    public async Task RegisterAsync_rejects_passwords_longer_than_128_characters()
    {
        var service = new AuthService(new InMemoryUserRepository(), new TestPasswordService());

        var exception = await Assert.ThrowsAsync<AuthValidationException>(() =>
            service.RegisterAsync(new RegisterRequest("person@example.com", "Valid Person", new string('a', 128) + "1"), default));

        Assert.Equal("password", exception.Field);
    }

    [Fact]
    public async Task LoginAsync_returns_null_for_an_incorrect_password()
    {
        var users = new InMemoryUserRepository();
        var service = new AuthService(users, new TestPasswordService());
        await service.RegisterAsync(new RegisterRequest("person@example.com", "Person", "Password7"), default);

        var result = await service.LoginAsync("person@example.com", "wrong-password", default);

        Assert.Null(result);
    }

    [Fact]
    public async Task RegisterAsync_rejects_duplicate_normalized_email()
    {
        var service = new AuthService(new InMemoryUserRepository(), new TestPasswordService());
        await service.RegisterAsync(new RegisterRequest("person@example.com", "Person", "Password7"), default);

        await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() =>
            service.RegisterAsync(new RegisterRequest("PERSON@example.com", "Another Person", "Password8"), default));
    }

    private sealed class InMemoryUserRepository : IUserRepository
    {
        public UserAccount? User { get; private set; }
        public Task<UserAccount?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
            Task.FromResult(User?.Email == normalizedEmail ? User : null);
        public Task AddAsync(UserAccount user, CancellationToken cancellationToken)
        {
            User = user;
            return Task.CompletedTask;
        }
    }

    private sealed class TestPasswordService : IPasswordService
    {
        public string Hash(UserAccount user, string password) => $"hashed:{password}";
        public bool Verify(UserAccount user, string password) => user.PasswordHash == Hash(user, password);
    }
}
