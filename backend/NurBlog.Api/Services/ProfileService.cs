using Microsoft.EntityFrameworkCore;
using NurBlog.Api.Data;
using NurBlog.Api.Models;

namespace NurBlog.Api.Services;

public class ProfileService(BlogDb db, ContentStore store)
{
    public async Task<ProfileView> GetAsync() => View(await db.Profiles.AsNoTracking().SingleOrDefaultAsync());

    /// <summary>CV dosyasının diskteki yolu; yüklenmemişse null.</summary>
    public async Task<string?> GetCvPathAsync()
    {
        var url = await db.Profiles.Select(p => p.CvUrl).SingleOrDefaultAsync();
        if (url is null) return null;
        var path = Path.Combine(store.Root, "cv", Path.GetFileName(url));
        return File.Exists(path) ? path : null;
    }

    public async Task<ProfileView> UpdateAsync(ProfileInput input)
    {
        if (input.About?.Length > 1000) throw new UserInputException("Hakkımda metni en fazla 1000 karakter olabilir.");
        var links = Lines(input.GitHubLinks).Select(GitHubLink.Parse).ToList();
        var profile = await GetOrAddAsync();
        profile.About = input.About?.Trim() ?? "";
        profile.Skills = string.Join('\n', Lines(input.Skills));
        profile.GitHubLinks = string.Join('\n', links);
        await db.SaveChangesAsync();
        return View(profile);
    }

    public async Task<ProfileView> SetCvAsync(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await ReplaceCvAsync(await store.SaveCvAsync(stream, ct));
    }

    public Task<ProfileView> RemoveCvAsync() => ReplaceCvAsync(null);

    private async Task<ProfileView> ReplaceCvAsync(string? url)
    {
        var profile = await GetOrAddAsync();
        var old = profile.CvUrl;
        profile.CvUrl = url;
        await db.SaveChangesAsync();
        store.Delete(old);
        return View(profile);
    }

    private static ProfileView View(Profile? p) => new(p?.About ?? "", p?.Skills ?? "", Lines(p?.GitHubLinks), p?.CvUrl is not null);

    private static string[] Lines(string? text) =>
        (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private async Task<Profile> GetOrAddAsync() =>
        await db.Profiles.SingleOrDefaultAsync() ?? db.Profiles.Add(new Profile()).Entity;
}