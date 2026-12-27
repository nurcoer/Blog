using Microsoft.AspNetCore.Mvc;
using NurBlog.Api.Models;
using NurBlog.Api.Services;

namespace NurBlog.Api.Controllers;

/// <summary>Çizelge dışındaki bilgiler: yetkinlikler, GitHub adresleri ve CV.</summary>
[ApiController]
[Route("api")]
public class ProfileController(ProfileService profile) : ControllerBase
{
    [HttpGet("profile")]
    public Task<ProfileView> Get() => profile.GetAsync();

    // PDF, /content altındaki yalıtım başlığıyla tarayıcıda görüntülenemediği için buradan sunulur.
    [HttpGet("cv")]
    public async Task<IActionResult> Cv()
    {
        if (await profile.GetCvPathAsync() is not { } path) return NotFound();
        Response.Headers.ContentDisposition = "inline; filename=\"CV.pdf\"";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path, "application/pdf");
    }
}