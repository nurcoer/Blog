using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NurBlog.Api.Models;
using NurBlog.Api.Services;

namespace NurBlog.Api.Controllers;

// Oturum çerezi SameSite=Strict olduğundan başka siteden istek gönderilemez.
[ApiController]
[Authorize]
[Route("api/admin/entries")]
public class AdminEntriesController(EntryService entries) : ControllerBase
{
    [HttpGet]
    public Task<List<Entry>> List() => entries.ListAllAsync();

    [HttpPost]
    public async Task<ActionResult<Entry>> Create(EntryInput input) => await entries.CreateAsync(input);

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Entry>> Update(int id, EntryInput input) =>
        OrNotFound(await entries.UpdateAsync(id, input));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => await entries.DeleteAsync(id) ? NoContent() : NotFound();

    [HttpPost("{id:int}/package")]
    public async Task<ActionResult<Entry>> UploadPackage(int id, IFormFile file, CancellationToken ct) =>
        OrNotFound(await entries.SetPackageAsync(id, file, ct));

    [HttpPost("{id:int}/cover")]
    public async Task<ActionResult<Entry>> UploadCover(int id, IFormFile file, CancellationToken ct) =>
        OrNotFound(await entries.SetCoverAsync(id, file, ct));

    [HttpPost("{id:int}/images")]
    public async Task<ActionResult<Entry>> AddImages(int id, List<IFormFile> files, CancellationToken ct) =>
        OrNotFound(await entries.AddImagesAsync(id, files, ct));

    [HttpDelete("{id:int}/images")]
    public async Task<ActionResult<Entry>> RemoveImage(int id, [FromQuery] string url) =>
        OrNotFound(await entries.RemoveImageAsync(id, url));

    private ActionResult<Entry> OrNotFound(Entry? entry) => entry is null ? NotFound() : entry;
}