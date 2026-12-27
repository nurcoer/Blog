namespace NurBlog.Api.Models;

/// <summary>Çizelge dışında gösterilen bilgiler. Tek satırdır.</summary>
public class Profile
{
    public int Id { get; set; } = 1;
    /// <summary>Girişte gösterilen "Hakkımda" metni.</summary>
    public string About { get; set; } = "";
    /// <summary>Her satır bir grup: "Backend: C#, SQL Server".</summary>
    public string Skills { get; set; } = "";
    /// <summary>Her satırda bir GitHub adresi.</summary>
    public string GitHubLinks { get; set; } = "";
    /// <summary>İçerik klasöründeki PDF: "/content/cv/....pdf".</summary>
    public string? CvUrl { get; set; }
}
