using System.Security.Claims;
using ChatBackend.V3.Models;
using ChatBackend.V3Ef.Filters;
using ChatBackend.V3Ef.Models;
using ChatBackend.V3Ef.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ChatBackend.V3Ef.Controllers;

[ApiController]
[Route("api/v3-ef/auth")]
[ServiceFilter(typeof(V3EfAntiforgeryFilter))]
public sealed class V3EfAuthenticationController(
    V3EfAuthStore authStore,
    IPasswordHasher<V3EfUser> passwordHasher,
    IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult GetCsrfToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { requestToken = tokens.RequestToken });
    }

    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = V3EfAuthenticationDefaults.Scheme)]
    public ActionResult<V3AuthUserResponse> GetCurrentUser()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = User.FindFirstValue(ClaimTypes.Email);
        return id is null || email is null
            ? Unauthorized()
            : Ok(new V3AuthUserResponse(id, email));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<V3AuthUserResponse>> Register(
        [FromBody] V3AuthRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var user = new V3EfUser
        {
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        if (!await authStore.CreateAsync(user, cancellationToken))
        {
            return Conflict(new { error = "An account with this email already exists." });
        }

        await SignInAsync(user);
        return Ok(new V3AuthUserResponse(user.Id, user.Email));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<V3AuthUserResponse>> Login(
        [FromBody] V3AuthRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await authStore.FindByEmailAsync(normalizedEmail, cancellationToken);
        if (user is null
            || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { error = "Invalid email or password." });
        }

        await SignInAsync(user);
        return Ok(new V3AuthUserResponse(user.Id, user.Email));
    }

    [HttpPost("logout")]
    [Authorize(AuthenticationSchemes = V3EfAuthenticationDefaults.Scheme)]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(V3EfAuthenticationDefaults.Scheme);
        return NoContent();
    }

    private Task SignInAsync(V3EfUser user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.Email, user.Email)
        };
        var identity = new ClaimsIdentity(claims, V3EfAuthenticationDefaults.Scheme);
        return HttpContext.SignInAsync(
            V3EfAuthenticationDefaults.Scheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false });
    }
}
