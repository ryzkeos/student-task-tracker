using StudentTaskTracker.Domain;

namespace StudentTaskTracker.Services;

public static class PageHelpers
{
    public static string BackTo(HttpRequest request, string fallback)
    {
        var referer = request.Headers.Referer.ToString();
        if (Uri.TryCreate(referer, UriKind.Absolute, out var uri)
            && string.Equals(uri.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase))
        {
            return uri.PathAndQuery;
        }
        return fallback;
    }

    public static string Clip(string? value, int max) =>
        string.IsNullOrEmpty(value) ? "" : value.Length <= max ? value : value[..max];

    public static string? SafeUrl(string? value)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        if (!text.Contains("://")) text = "https://" + text;
        return Uri.TryCreate(text, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && !string.IsNullOrEmpty(uri.Host)
            ? uri.AbsoluteUri : null;
    }

    public static string SectionLabel(Section? section) =>
        section is null ? "All Sections" : $"{section.Program?.Code} {section.YearLevel}-{section.Name}".Trim();

    public static string? Clean(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
