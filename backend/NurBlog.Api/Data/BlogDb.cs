using Microsoft.EntityFrameworkCore;
using NurBlog.Api.Models;

namespace NurBlog.Api.Data;

public class BlogDb(DbContextOptions<BlogDb> options) : DbContext(options)
{
    public DbSet<Entry> Entries => Set<Entry>();
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<AdminUser> Admins => Set<AdminUser>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Entry>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => new { x.IsPublished, x.Date });
            e.Property(x => x.Slug).HasMaxLength(160);
            e.Property(x => x.Title).HasMaxLength(140);
            e.Property(x => x.Summary).HasMaxLength(400);
            e.Property(x => x.Tags).HasMaxLength(200);
            e.Property(x => x.Development).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.RepoUrl).HasMaxLength(300);
            e.Property(x => x.Subtitle).HasMaxLength(140);
            e.HasMany(x => x.Projects).WithOne().HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.LaunchUrl).HasMaxLength(600);
            e.Property(x => x.CoverUrl).HasMaxLength(600);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<JobProject>(p =>
        {
            p.ToTable("JobProjects");
            p.Property(x => x.Title).HasMaxLength(140);
            p.Property(x => x.RepoUrl).HasMaxLength(300);
            p.Property(x => x.Technologies).HasMaxLength(300);
        });
        b.Entity<Profile>(p =>
        {
            p.Property(x => x.Id).ValueGeneratedNever();
            p.Property(x => x.About).HasMaxLength(1000);
            p.Property(x => x.CvUrl).HasMaxLength(600);
        });
        b.Entity<AdminUser>().Property(x => x.Id).ValueGeneratedNever();
    }
}