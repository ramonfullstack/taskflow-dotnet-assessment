namespace TaskFlow.Domain.Users;

public sealed class UserAccount
{
    private UserAccount() { }

    public UserAccount(string email, string displayName, string passwordHash)
    {
        Id = Guid.NewGuid().ToString("N");
        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public string Id { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        if (!string.IsNullOrEmpty(PasswordHash)) throw new InvalidOperationException("Password hash has already been set.");
        PasswordHash = passwordHash;
    }
}
