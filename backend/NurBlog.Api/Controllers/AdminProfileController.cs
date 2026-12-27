using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NurBlog.Api.Models;
using NurBlog.Api.Services;

namespace NurBlog.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/profile")]
public class AdminProfileController(ProfileService profile) : ControllerBase
{
    [HttpPut]
    public Task<ProfileView> Update(ProfileInput input) => profile.UpdateAsync(input);

    [HttpPost("cv")]
    public Task<ProfileView> UploadCv(IFormFile file, CancellationToken ct) => profile.SetCvAsync(file, ct);

    [HttpDelete("cv")]
    public Task<ProfileView> RemoveCv() => profile.RemoveCvAsync();
}