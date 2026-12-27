namespace NurBlog.Api.Models;

public class JobProject
{
    public int Id { get; set; }
    public int EntryId { get; set; }
    public int Position { get; set; }
    public string Title { get; set; } = "";
    /// <summary>Virgülle ayrılmış teknolojiler.</summary>
    public string Technologies { get; set; } = "";
    /// <summary>Herkese açık GitHub deposu; yoksa null.</summary>
    public string? RepoUrl { get; set; }
    /// <summary>Markdown.</summary>
    public string Description { get; set; } = "";
}
