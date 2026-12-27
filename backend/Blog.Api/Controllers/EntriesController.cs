using Microsoft.AspNetCore.Mvc;
using Blog.Api.Models;
using Blog.Api.Services;

namespace Blog.Api.Controllers;

/// <summary>Ziyaretçilere açık zaman çizelgesi.</summary>
[ApiController]
[Route("api/entries")]
public class EntriesController(EntryService entries) : ControllerBase
{
    [HttpGet]
    public Task<List<EntrySummary>> List() => entries.ListPublishedAsync();

    [HttpGet("{slug}")]
    public async Task<ActionResult<Entry>> Get(string slug) =>
        await entries.FindPublishedAsync(slug) is { } entry ? entry : NotFound();
}