using Microsoft.EntityFrameworkCore;
using NurBlog.Api.Models;
using NurBlog.Api.Services;

namespace NurBlog.Api.Data;

public static class Seeder
{
    public static async Task RunAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BlogDb>();

        // Örnekler yalnızca veritabanı ilk kez oluşurken eklenir; silinince geri gelmez.
        var firstRun = !(await db.Database.GetAppliedMigrationsAsync()).Any();
        var careerIsNew = (await db.Database.GetPendingMigrationsAsync()).Any(m => m.EndsWith("_Career"));
        await db.Database.MigrateAsync();

        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
        if (app.Configuration["Admin:Password"] is { Length: > 0 } password && !await auth.HasAdminAsync())
            await auth.CreateAdminAsync(password);

        if (!app.Configuration.GetValue("SeedSamples", true)) return;
        // Örnekleri silmiş birine yenileri de eklenmez.
        var wantsSamples = firstRun || await db.Entries.AnyAsync(e => e.Tags.Contains("örnek"));
        if (careerIsNew && wantsSamples) await AddCareerSamples(db);
        if (firstRun) await AddCourseSamples(db);
    }

    private static async Task AddCourseSamples(BlogDb db)
    {
        db.Entries.AddRange(
            new Entry
            {
                Slug = "ornek-kurs", Title = "Örnek Kurs", Subtitle = "Kursu veren kurum", Kind = EntryKind.Course,
                Date = new(2022, 3, 1), Tags = "örnek", IsPublished = true,
                Projects = [new() { Title = "Kurs projesi", Technologies = "Teknoloji 1", Description = "Kursta geliştirdiğiniz projeyi burada anlatın." }],
            },
            new Entry
            {
                Slug = "ornek-bootcamp", Title = "Örnek Bootcamp", Subtitle = "Düzenleyen kurum", Kind = EntryKind.Bootcamp,
                Date = new(2023, 2, 1), EndDate = new(2023, 5, 31), Tags = "örnek", IsPublished = true,
                Projects =
                [
                    new() { Position = 0, Title = "Bitirme projesi", Technologies = "Teknoloji 1,Teknoloji 2", Description = "Projenin amacını ve sizin katkınızı burada anlatın." },
                    new() { Position = 1, Title = "Takım projesi", Technologies = "Teknoloji 3", Description = "Takımda üstlendiğiniz görevi burada anlatın." },
                ],
            },
            new Entry
            {
                Slug = "ornek-etkinlik", Title = "Örnek Etkinlik", Subtitle = "Düzenleyen ya da yer", Kind = EntryKind.Event,
                Date = new(2025, 10, 18), Tags = "örnek", IsPublished = true,
                Summary = "Etkinliğe katılımcı mı, konuşmacı mı olduğunuzu burada anlatın.",
            });
        await db.SaveChangesAsync();
    }

    private static async Task AddCareerSamples(BlogDb db)
    {
        db.Entries.AddRange(
            new Entry
            {
                Slug = "ornek-universite", Title = "Örnek Üniversite", Subtitle = "Bölüm adı", Kind = EntryKind.School,
                Date = new(2020, 6, 30), Tags = "örnek", IsPublished = true,
            },
            new Entry
            {
                Slug = "ornek-firma", Title = "Örnek Firma", Subtitle = "Göreviniz", Kind = EntryKind.Job,
                Date = new(2021, 9, 1), EndDate = new(2024, 5, 31), Tags = "örnek", IsPublished = true,
                Summary = "Firmayı ve oradaki rolünüzü anlatan bir iki cümle buraya gelir.",
                Projects =
                [
                    new() { Position = 0, Title = "Birinci proje", Technologies = "Teknoloji 1,Teknoloji 2", Description = "Projenin ne işe yaradığını, sizin ne yaptığınızı ve sonucu buraya yazın." },
                    new() { Position = 1, Title = "İkinci proje", Technologies = "Teknoloji 3", Description = "Panelden istediğiniz kadar proje ekleyebilirsiniz." },
                ],
            });
        if (!await db.Profiles.AnyAsync())
            db.Profiles.Add(new Profile { Skills = "Örnek grup: Yetkinlik 1, Yetkinlik 2, Yetkinlik 3\nBaşka bir grup: Yetkinlik 4, Yetkinlik 5" });
        await db.SaveChangesAsync();
    }
}