using Microsoft.EntityFrameworkCore;
using NurBlog.Api.Data;
using NurBlog.Api.Models;

namespace NurBlog.Api.Services;

public class EntryService(BlogDb db, ContentStore store)
{
    private const int MaxImages = 12;

    private IQueryable<Entry> WithProjects => db.Entries.Include(e => e.Projects.OrderBy(p => p.Position));

    public Task<List<EntrySummary>> ListPublishedAsync() => db.Entries.AsNoTracking()
        .Where(e => e.IsPublished)
        .OrderByDescending(e => e.Date).ThenByDescending(e => e.Id)
        .Select(e => new EntrySummary(e.Id, e.Slug, e.Title, e.Summary, e.Kind, e.Date, e.EndDate, e.Subtitle,
            e.Tags, e.LaunchUrl, e.CoverUrl,
            e.Body != "" || e.Projects.Any() || (e.Kind == EntryKind.Job && e.Summary != ""),
            e.Projects.OrderBy(p => p.Position).Select(p => new ProjectSummary(p.Title, p.RepoUrl)).ToList(),
            e.Images, e.Development, e.RepoUrl))
        .ToListAsync();

    public Task<Entry?> FindPublishedAsync(string slug) =>
        WithProjects.AsNoTracking().SingleOrDefaultAsync(e => e.Slug == slug && e.IsPublished);

    public Task<List<Entry>> ListAllAsync() => WithProjects.AsNoTracking()
        .OrderByDescending(e => e.Date).ThenByDescending(e => e.Id).ToListAsync();

    public async Task<Entry> CreateAsync(EntryInput input)
    {
        Validate(input);
        var entry = new Entry { Slug = await UniqueSlugAsync(input.Title!) };
        Apply(entry, input);
        db.Entries.Add(entry);
        await db.SaveChangesAsync();
        return entry;
    }

    public async Task<Entry?> UpdateAsync(int id, EntryInput input)
    {
        Validate(input);
        if (await FindAsync(id) is not { } entry) return null;
        var oldLaunch = entry.LaunchUrl;
        Apply(entry, input); // Adres (slug) sabit kalır ki paylaşılmış bağlantılar bozulmasın.
        await db.SaveChangesAsync();
        if (oldLaunch != entry.LaunchUrl) store.Delete(oldLaunch);
        return entry;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        if (await db.Entries.FindAsync(id) is not { } entry) return false;
        db.Entries.Remove(entry);
        await db.SaveChangesAsync();
        store.Delete(entry.LaunchUrl);
        store.Delete(entry.CoverUrl);
        entry.Images.ForEach(store.Delete);
        return true;
    }

    public async Task<Entry?> SetPackageAsync(int id, IFormFile file, CancellationToken ct)
    {
        if (await FindAsync(id) is not { } entry) return null;
        await using var stream = file.OpenReadStream();
        var old = entry.LaunchUrl;
        entry.LaunchUrl = await store.SavePackageAsync(file.FileName, stream, ct);
        await db.SaveChangesAsync(ct);
        store.Delete(old);
        return entry;
    }

    public async Task<Entry?> SetCoverAsync(int id, IFormFile file, CancellationToken ct)
    {
        if (await FindAsync(id) is not { } entry) return null;
        await using var stream = file.OpenReadStream();
        var old = entry.CoverUrl;
        entry.CoverUrl = await store.SaveCoverAsync(file.FileName, stream, ct);
        await db.SaveChangesAsync(ct);
        store.Delete(old);
        return entry;
    }

    public async Task<Entry?> AddImagesAsync(int id, List<IFormFile> files, CancellationToken ct)
    {
        if (await FindAsync(id) is not { } entry) return null;
        if (entry.Images.Count + files.Count > MaxImages)
            throw new UserInputException($"Bir kayda en fazla {MaxImages} ek görsel eklenebilir.");
        var added = new List<string>();
        try
        {
            foreach (var file in files)
            {
                await using var stream = file.OpenReadStream();
                added.Add(await store.SaveCoverAsync(file.FileName, stream, ct));
            }
            entry.Images = [.. entry.Images, .. added];
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            added.ForEach(store.Delete);
            throw;
        }
        return entry;
    }

    public async Task<Entry?> RemoveImageAsync(int id, string url)
    {
        if (await FindAsync(id) is not { } entry || !entry.Images.Contains(url)) return null;
        entry.Images = entry.Images.Where(x => x != url).ToList();
        await db.SaveChangesAsync();
        store.Delete(url);
        return entry;
    }

    private Task<Entry?> FindAsync(int id) => WithProjects.SingleOrDefaultAsync(e => e.Id == id);
    private static void Validate(EntryInput i)
    {
        string? message = null;
        if (string.IsNullOrWhiteSpace(i.Title) || i.Title.Trim().Length > 140) message = "Başlık zorunlu ve en fazla 140 karakter.";
        else if (i.Summary?.Length > 400) message = "Özet en fazla 400 karakter olabilir.";
        else if (i.Tags?.Length > 200) message = "Etiketler en fazla 200 karakter olabilir.";
        else if (i.Subtitle?.Length > 140) message = "Görev, bölüm ya da düzenleyen en fazla 140 karakter olabilir.";
        else if (i.Date == default) message = "Tarih zorunlu.";
        else if (i.Kind.HasProjects() && i.EndDate < i.Date) message = "Bitiş tarihi başlangıçtan önce olamaz.";
        else if (i.Kind.HasProjects() && i.Projects?.Any(p => string.IsNullOrWhiteSpace(p.Title) || p.Title.Trim().Length > 140) == true)
            message = "Her projenin adı olmalı, en fazla 140 karakter.";
        else if (i.Projects?.Any(p => p.Technologies?.Length > 300) == true) message = "Teknolojiler en fazla 300 karakter olabilir.";
        else if (!string.IsNullOrWhiteSpace(i.ExternalUrl) &&
                 (i.ExternalUrl.Length > 600 || !Uri.TryCreate(i.ExternalUrl.Trim(), UriKind.Absolute, out var uri)
                  || (uri.Scheme != "http" && uri.Scheme != "https")))
            message = "Proje adresi http:// ya da https:// ile başlamalı.";
        if (message is not null) throw new UserInputException(message);
    }

    private static void Apply(Entry e, EntryInput i)
    {
        e.Title = i.Title!.Trim();
        e.Summary = i.Summary?.Trim() ?? "";
        e.Body = i.Body?.Trim() ?? "";
        e.Kind = i.Kind;
        e.Date = i.Date;
        e.Tags = NormalizeList(i.Tags);
        e.IsPublished = i.IsPublished;
        e.Subtitle = i.Kind.HasProjects() || i.Kind is EntryKind.School or EntryKind.Event ? i.Subtitle?.Trim() ?? "" : "";
        e.EndDate = i.Kind.HasProjects() ? i.EndDate : null;
        e.RepoUrl = i.Kind is EntryKind.Game or EntryKind.Project ? GitHubLink.Parse(i.RepoUrl) : null;
        e.Development = i.Kind is EntryKind.Game or EntryKind.Project ? i.Development : null;
        e.Projects.Clear();
        if (i.Kind.HasProjects())
            e.Projects.AddRange((i.Projects ?? []).Select((p, n) => new JobProject
            {
                Position = n,
                Title = p.Title!.Trim(),
                Technologies = NormalizeList(p.Technologies),
                RepoUrl = GitHubLink.Parse(p.RepoUrl),
                Description = p.Description?.Trim() ?? "",
            }));

        if (i.Kind is not (EntryKind.Game or EntryKind.Project)) e.LaunchUrl = null;
        else if (!string.IsNullOrWhiteSpace(i.ExternalUrl)) e.LaunchUrl = i.ExternalUrl.Trim();
        else if (e.LaunchUrl?.StartsWith("/content/") != true) e.LaunchUrl = null;
    }

    private static string NormalizeList(string? value) =>
        string.Join(",", (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private async Task<string> UniqueSlugAsync(string title)
    {
        var root = Slug.From(title);
        var slug = root;
        for (var n = 2; await db.Entries.AnyAsync(e => e.Slug == slug); n++) slug = $"{root}-{n}";
        return slug;
    }
}
