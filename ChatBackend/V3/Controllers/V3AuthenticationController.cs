using System.Security.Claims;
using ChatBackend.V3.Models;
using ChatBackend.V3.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ChatBackend.V3.Controllers;

[ApiController]
[Route("api/v3/auth")]
[AutoValidateAntiforgeryToken]
public sealed class V3AuthenticationController(
    V3AuthStore authStore,
    IPasswordHasher<V3AuthUser> passwordHasher,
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
    [Authorize]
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
        var normalizedEmail = email.ToUpperInvariant();
        var user = new V3AuthUser(
            Guid.NewGuid().ToString("N"),
            email,
            normalizedEmail,
            string.Empty);
        user = user with { PasswordHash = passwordHasher.HashPassword(user, request.Password) };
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
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    private Task SignInAsync(V3AuthUser user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.Email, user.Email)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false });
    }
}
