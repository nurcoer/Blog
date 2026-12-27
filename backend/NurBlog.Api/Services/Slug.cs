using System.Globalization;
using System.Text;

namespace NurBlog.Api.Services;

public static class Slug
{
    public static string From(string title)
    {
        var text = title.ToLower(CultureInfo.GetCultureInfo("tr-TR")).Replace('ı', 'i').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in text)
        {
            if (char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsAsciiLetterOrDigit(c)) sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        var slug = sb.ToString().Trim('-');
        return slug == "" ? "kayit" : slug;
    }
}