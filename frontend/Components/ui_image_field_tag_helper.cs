using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StudentTaskTracker.Ui;

[HtmlTargetElement("ui-image-field")]
public class UiImageFieldTagHelper : TagHelper
{
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Default;

    public string Name { get; set; } = "image";
    public string? Src { get; set; }
    public string? FileName { get; set; }
    public string? SizeText { get; set; }
    public string? PathText { get; set; }
    public string Accept { get; set; } = "image/png,image/jpeg,image/webp";
    public long MaxBytes { get; set; }
    public string Alt { get; set; } = "";
    public string EmptyText { get; set; } = "No photo yet. Choose an image to add one.";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var extra = (await output.GetChildContentAsync()).GetContent();
        var id = $"{Name}_input";
        var hasImage = !string.IsNullOrEmpty(Src);
        var html = new StringBuilder();

        html.Append("<div class=\"image_field\">");
        html.Append($"<input type=\"file\" id=\"{id}\" name=\"{Encoder.Encode(Name)}\" accept=\"{Encoder.Encode(Accept)}\" data-auto-submit data-max-bytes=\"{MaxBytes}\" tabindex=\"-1\" />");

        if (hasImage)
        {
            html.Append("<div class=\"image_field_card\">");
            html.Append($"<img class=\"image_field_preview\" src=\"{Encoder.Encode(Src!)}\" alt=\"{Encoder.Encode(Alt)}\" width=\"120\" height=\"120\" />");
            html.Append("<dl class=\"image_field_info\">");
            Row(html, "Name", FileName);
            Row(html, "Size", SizeText);
            Row(html, "Path", PathText);
            html.Append("</dl></div>");
            html.Append("<div class=\"row row_evenly\">");
            html.Append($"<button type=\"button\" class=\"btn btn_secondary\" data-file-trigger=\"{id}\">{Icons.Svg("upload")}<span class=\"btn_label\">Replace</span></button>");
            html.Append(extra);
            html.Append("</div>");
        }
        else
        {
            html.Append("<div class=\"image_field_empty\">");
            html.Append($"<span class=\"empty_state_badge\">{Icons.Svg("image")}</span>");
            html.Append($"<p class=\"empty_state_body\">{Encoder.Encode(EmptyText)}</p>");
            html.Append("</div>");
            html.Append("<div class=\"row row_evenly\">");
            html.Append($"<button type=\"button\" class=\"btn btn_primary\" data-file-trigger=\"{id}\">{Icons.Svg("upload")}<span class=\"btn_label\">Choose Photo</span></button>");
            html.Append("</div>");
        }

        html.Append("</div>");
        output.TagName = null;
        output.Content.SetHtmlContent(html.ToString());
    }

    private static void Row(StringBuilder html, string key, string? value)
    {
        var text = string.IsNullOrWhiteSpace(value) ? "Not Set" : value;
        html.Append($"<div class=\"image_field_row\" title=\"{Encoder.Encode(text)}\"><dt class=\"image_field_key\">{Encoder.Encode(key)}</dt><dd class=\"image_field_value\">{Encoder.Encode(text)}</dd></div>");
    }
}
