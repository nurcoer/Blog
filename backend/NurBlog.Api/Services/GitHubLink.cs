namespace NurBlog.Api.Services;

public static class GitHubLink
{
    /// <summary>Boşsa null, geçerliyse tam adres döndürür; GitHub dışındaki adresleri reddeder.</summary>
    public static string? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        var url = text.Contains("://") ? text : "https://" + text;
        if (url.Length > 300 || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https"
            || uri.Host is not ("github.com" or "www.github.com" or "gist.github.com") || uri.AbsolutePath == "/")
            throw new UserInputException($"Geçerli bir GitHub adresi değil: {text}");
        return uri.AbsoluteUri;
    }
}