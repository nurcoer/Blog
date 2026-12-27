using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NurBlog.Api.Models;
using NurBlog.Api.Services;

namespace NurBlog.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth, IWebHostEnvironment env) : ControllerBase
{
    [HttpGet("me")]
    public async Task<SessionView> Me() =>
        new(User.Identity?.IsAuthenticated == true, NeedsSetup: !await auth.HasAdminAsync());

    /// <summary>
    /// İlk parola yalnızca geliştirme ortamında ekrandan belirlenir. Yayında Admin:Password
    /// ayarı kullanılır; yoksa siteyi ilk bulan kişi yönetici olabilirdi.
    /// </summary>
    [HttpPost("setup")]
    public async Task<IActionResult> Setup(PasswordInput input)
    {
        if (!env.IsDevelopment()) return NotFound();
        if (await auth.HasAdminAsync()) return Conflict(new { message = "Yönetici parolası zaten belirlenmiş." });
        await auth.CreateAdminAsync(input.Password);
        await SignInAdmin();
        return NoContent();
    }

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(PasswordInput input)
    {
        if (!await auth.VerifyAsync(input.Password)) return Unauthorized(new { message = "Parola yanlış." });
        await SignInAdmin();
        return NoContent();
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    private Task SignInAdmin() => HttpContext.SignInAsync(new ClaimsPrincipal(
        new ClaimsIdentity([new Claim(ClaimTypes.Name, "admin")], CookieAuthenticationDefaults.AuthenticationScheme)));
}