using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StudentTaskTracker.Ui;

internal static class TagHelperExtensions
{
    public static void AddClass(this TagHelperOutput output, string classes)
    {
        var existing = output.Attributes.TryGetAttribute("class", out var attribute)
            ? attribute.Value?.ToString()
            : null;
        output.Attributes.SetAttribute("class", string.IsNullOrEmpty(existing) ? classes : $"{classes} {existing}");
    }
}
