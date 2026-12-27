namespace NurBlog.Api.Models;

public record PasswordInput(string? Password);

public record SessionView(bool Authenticated, bool NeedsSetup);

public record EntryInput(string? Title, string? Summary, string? Body, EntryKind Kind, DateOnly Date,
    string? Tags, bool IsPublished, string? ExternalUrl,
    string? Subtitle, DateOnly? EndDate, List<JobProjectInput>? Projects, Development? Development, string? RepoUrl);

public record JobProjectInput(string? Title, string? Technologies, string? Description, string? RepoUrl);

/// <summary>Zaman çizelgesindeki kart; yazının tamamını taşımaz.</summary>
public record EntrySummary(int Id, string Slug, string Title, string Summary, EntryKind Kind, DateOnly Date,
    DateOnly? EndDate, string Subtitle, string Tags, string? LaunchUrl, string? CoverUrl, bool HasBody, List<ProjectSummary> Projects, List<string> Images, Development? Development, string? RepoUrl);

public record ProjectSummary(string Title, string? RepoUrl);

public record ProfileInput(string? About, string? Skills, string? GitHubLinks);

public record ProfileView(string About, string Skills, string[] GitHubLinks, bool HasCv);