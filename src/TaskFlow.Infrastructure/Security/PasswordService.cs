using Microsoft.AspNetCore.Identity;
using TaskFlow.Application.Auth;
using TaskFlow.Domain.Users;

namespace TaskFlow.Infrastructure.Security;

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<UserAccount> _hasher = new();
    public string Hash(UserAccount user, string password) => _hasher.HashPassword(user, password);
    public bool Verify(UserAccount user, string password) =>
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
