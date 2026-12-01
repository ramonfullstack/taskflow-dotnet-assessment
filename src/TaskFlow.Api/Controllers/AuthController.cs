using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Security;
using TaskFlow.Application.Auth;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService auth, ITokenService tokens) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterBody body, CancellationToken cancellationToken)
    {
        var user = await auth.RegisterAsync(new RegisterRequest(body.Email, body.DisplayName, body.Password), cancellationToken);
        var response = CreateResponse(user);
        return CreatedAtAction(nameof(Me), response);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Login(LoginBody body, CancellationToken cancellationToken)
    {
        var user = await auth.LoginAsync(body.Email, body.Password, cancellationToken);
        return user is null ? Unauthorized(new ProblemDetails { Status = 401, Title = "Invalid credentials" }) : Ok(CreateResponse(user));
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<UserResponse> Me() => Ok(new UserResponse(
        User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value,
        User.FindFirst(System.Security.Claims.ClaimTypes.Email)!.Value,
        User.Identity?.Name ?? string.Empty));

    private AuthResponse CreateResponse(AuthUser user)
    {
        var token = tokens.CreateToken(user);
        return new AuthResponse(token.AccessToken, "Bearer", token.ExpiresAt, new UserResponse(user.Id, user.Email, user.DisplayName));
    }
}

public sealed record RegisterBody(
    [Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MinLength(2), MaxLength(80)] string DisplayName,
    [Required, MinLength(8), MaxLength(128)] string Password);

public sealed record LoginBody([Required, EmailAddress] string Email, [Required] string Password);
public sealed record UserResponse(string Id, string Email, string DisplayName);
public sealed record AuthResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAt, UserResponse User);
