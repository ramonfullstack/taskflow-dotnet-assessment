using System.Net.Mail;
using TaskFlow.Domain.Users;

namespace TaskFlow.Application.Auth;

public interface IUserRepository
{
    Task<UserAccount?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task AddAsync(UserAccount user, CancellationToken cancellationToken);
}

public interface IPasswordService
{
    string Hash(UserAccount user, string password);
    bool Verify(UserAccount user, string password);
}

public sealed record AuthUser(string Id, string Email, string DisplayName);
public sealed record RegisterRequest(string Email, string DisplayName, string Password);
public sealed class AuthValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}
public sealed class EmailAlreadyRegisteredException() : Exception("An account with this email already exists.");

public sealed class AuthService(IUserRepository users, IPasswordService passwords)
{
    public async Task<AuthUser> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        try { _ = new MailAddress(email); }
        catch (FormatException) { throw new AuthValidationException("email", "Enter a valid email address."); }
        var displayName = request.DisplayName?.Trim() ?? string.Empty;
        if (displayName.Length is < 2 or > 80)
            throw new AuthValidationException("displayName", "Name must contain between 2 and 80 characters.");
        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < 8 || !request.Password.Any(char.IsDigit) || !request.Password.Any(char.IsLetter))
            throw new AuthValidationException("password", "Password must be at least 8 characters and include a letter and a number.");
        if (await users.FindByEmailAsync(email, cancellationToken) is not null)
            throw new EmailAlreadyRegisteredException();

        var user = new UserAccount(email, displayName, string.Empty);
        user.SetPasswordHash(passwords.Hash(user, request.Password));
        await users.AddAsync(user, cancellationToken);
        return ToAuthUser(user);
    }

    public async Task<AuthUser?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await users.FindByEmailAsync(normalizedEmail, cancellationToken);
        return user is not null && passwords.Verify(user, password) ? ToAuthUser(user) : null;
    }

    private static AuthUser ToAuthUser(UserAccount user) => new(user.Id, user.Email, user.DisplayName);
}
