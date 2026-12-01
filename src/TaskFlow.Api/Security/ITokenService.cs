using TaskFlow.Application.Auth;

namespace TaskFlow.Api.Security;

public sealed record TokenResult(string AccessToken, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    TokenResult CreateToken(AuthUser user);
}
