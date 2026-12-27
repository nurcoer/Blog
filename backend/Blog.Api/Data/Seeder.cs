using System.Text.Json;
using System.Text.Json.Serialization;
using Blog.Api.Models;
using Blog.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Blog.Api.Data;

/// <summary>Veritabanını hazırlar; ilk kurulumda Seed klasöründeki örnek içeriği yükler.</summary>
public static class Seeder
{
    private record SeedFile(ProfileInput Profile, List<SeedEntry> Entries);

    /// <summary>Package, Seed/packages altında bir klasör; Images, Seed/images altında dosyalardır (ilki kapak).</summary>
    private record SeedEntry(EntryInput Entry, string? Package, string[]? Images);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static async Task RunAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<BlogDb>();

        // Örnekler yalnızca veritabanı ilk kez oluşurken eklenir; silinince geri gelmez.
        var firstRun = !(await db.Database.GetAppliedMigrationsAsync()).Any();
        await db.Database.MigrateAsync();

        var auth = services.GetRequiredService<AuthService>();
        if (app.Configuration["Admin:Password"] is { Length: > 0 } password && !await auth.HasAdminAsync())
            await auth.CreateAdminAsync(password);

        if (firstRun && app.Configuration.GetValue("SeedSamples", true))
            await AddSamplesAsync(services, Path.Combine(app.Environment.ContentRootPath, "Seed"));
    }

    private static async Task AddSamplesAsync(IServiceProvider services, string folder)
    {
        await using var file = File.OpenRead(Path.Combine(folder, "seed.json"));
        var seed = (await JsonSerializer.DeserializeAsync<SeedFile>(file, Json))!;
        var entries = services.GetRequiredService<EntryService>();
        var store = services.GetRequiredService<ContentStore>();

        await services.GetRequiredService<ProfileService>().UpdateAsync(seed.Profile);
        foreach (var item in seed.Entries)
        {
            var entry = await entries.CreateAsync(item.Entry);
            if (item.Package is not null)
                entry.LaunchUrl = store.ImportFolder(Path.Combine(folder, "packages", item.Package));

            var images = new List<string>();
            foreach (var name in item.Images ?? [])
            {
                await using var image = File.OpenRead(Path.Combine(folder, "images", name));
                images.Add(await store.SaveCoverAsync(name, image));
            }
            entry.CoverUrl = images.FirstOrDefault();
            entry.Images = images.Skip(1).ToList();
        }
        await services.GetRequiredService<BlogDb>().SaveChangesAsync();
    }
}