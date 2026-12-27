namespace NurBlog.Api.Models;

/// <summary>Zaman çizelgesindeki tek bir kayıt: yazı, oyun, proje, firma, okul, kurs, bootcamp ya da etkinlik.</summary>
public class Entry
{
    public int Id { get; set; }
    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    /// <summary>Markdown.</summary>
    public string Body { get; set; } = "";
    public EntryKind Kind { get; set; }
    /// <summary>Firma ve kursta başlangıç, okulda mezuniyet, diğerlerinde olayın ya da yayının tarihi.</summary>
    public DateOnly Date { get; set; }
    /// <summary>Firma, kurs ve bootcamp: bitiş tarihi. Firmada boşsa çalışma sürüyor demektir.</summary>
    public DateOnly? EndDate { get; set; }
    /// <summary>Firmada görev, okulda bölüm, kurs ve etkinlikte düzenleyen.</summary>
    public string Subtitle { get; set; } = "";
    /// <summary>Firma, kurs ve bootcamp: orada geliştirilen projeler.</summary>
    public List<JobProject> Projects { get; set; } = [];
    /// <summary>Virgülle ayrılmış etiketler.</summary>
    public string Tags { get; set; } = "";
    /// <summary>Yalnızca oyun ve proje: kendi geliştirmesi mi, yapay zekâ destekli mi.</summary>
    public Development? Development { get; set; }
    public bool IsPublished { get; set; }
    /// <summary>Yüklenen sayfa için "/content/..." yolu, dış proje için http(s) adresi.</summary>
    public string? LaunchUrl { get; set; }
    /// <summary>Herkese açık GitHub deposu; yoksa null.</summary>
    public string? RepoUrl { get; set; }
    public string? CoverUrl { get; set; }
    /// <summary>Kapaktan sonra gösterilen ek görseller.</summary>
    public List<string> Images { get; set; } = [];
}
