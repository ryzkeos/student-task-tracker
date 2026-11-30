using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StudentTaskTracker.Ui;

[HtmlTargetElement("ui-button")]
public class UiButtonTagHelper : TagHelper
{
    public string Variant { get; set; } = "secondary";
    public string? Icon { get; set; }
    public string? Href { get; set; }
    public string? ShortLabel { get; set; }
    public bool IconOnly { get; set; }
    public string Type { get; set; } = "button";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var child = (await output.GetChildContentAsync()).GetContent();
        var label = TextFormat.Format(child);
        var encoder = HtmlEncoder.Default;
        var isLink = !string.IsNullOrEmpty(Href);

        output.TagName = isLink ? "a" : "button";
        output.TagMode = TagMode.StartTagAndEndTag;
        if (isLink) output.Attributes.SetAttribute("href", Href);
        else output.Attributes.SetAttribute("type", Type);

        output.AddClass(IconOnly ? $"btn btn_{Variant} btn_icon" : $"btn btn_{Variant}");

        if (IconOnly)
        {
            output.Attributes.SetAttribute("aria-label", label);
            output.Attributes.SetAttribute("title", label);
        }
        else if (!string.IsNullOrEmpty(ShortLabel))
        {
            output.Attributes.SetAttribute("aria-label", label);
        }

        var html = new StringBuilder();
        if (!string.IsNullOrEmpty(Icon)) html.Append(Icons.Svg(Icon));
        if (!IconOnly)
        {
            if (!string.IsNullOrEmpty(ShortLabel))
            {
                html.Append($"<span class=\"btn_label_long\">{encoder.Encode(label)}</span>");
                html.Append($"<span class=\"btn_label_short\">{encoder.Encode(TextFormat.Format(ShortLabel))}</span>");
            }
            else
            {
                html.Append($"<span class=\"btn_label\">{encoder.Encode(label)}</span>");
            }
        }
        output.Content.SetHtmlContent(html.ToString());
    }
}
