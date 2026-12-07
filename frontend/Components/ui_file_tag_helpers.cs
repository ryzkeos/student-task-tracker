using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StudentTaskTracker.Ui;

[HtmlTargetElement("ui-file-drop")]
public class UiFileDropTagHelper : TagHelper
{
    public string Id { get; set; } = "file_input";
    public string Name { get; set; } = "file";
    public string Title { get; set; } = "Choose A File";
    public string? Hint { get; set; }
    public string? Accept { get; set; }
    public bool Optional { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        var id = encoder.Encode(Id);
        var hint = string.IsNullOrWhiteSpace(Hint) ? "" : $"<span class=\"file_drop_hint\">{encoder.Encode(Hint)}</span>";

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("file_drop");
        output.Attributes.SetAttribute("data-file-drop", "true");
        if (Optional) output.Attributes.SetAttribute("data-file-optional", "true");
        output.Content.SetHtmlContent(
            $"<input id=\"{id}\" type=\"file\" name=\"{encoder.Encode(Name)}\" accept=\"{encoder.Encode(Accept ?? "")}\" tabindex=\"-1\" />" +
            $"<div class=\"file_drop_area\" role=\"button\" tabindex=\"0\" data-file-trigger=\"{id}\">" +
            $"<span class=\"file_drop_badge\">{Icons.Svg("upload")}</span>" +
            $"<span class=\"file_drop_title\">{encoder.Encode(TextFormat.Format(Title))}</span>" +
            $"<span class=\"file_drop_hint\">Click to browse or drop a file here</span>" +
            hint +
            "<span class=\"file_drop_name\" data-file-name hidden></span>" +
            "</div>" +
            $"<button type=\"button\" class=\"file_drop_clear\" data-file-clear aria-label=\"Clear File\" title=\"Clear File\" hidden>{Icons.Svg("x")}</button>");
    }
}

[HtmlTargetElement("ui-file-item")]
public class UiFileItemTagHelper : TagHelper
{
    public string Name { get; set; } = "";
    public string Href { get; set; } = "#";
    public string? Meta { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        var actions = (await output.GetChildContentAsync()).GetContent();
        var ext = Path.GetExtension(Name).TrimStart('.').ToUpperInvariant();
        if (ext.Length == 0) ext = "FILE";
        if (ext.Length > 4) ext = ext[..4];
        var kind = ext == "PDF" ? "error" : ext is "DOCX" or "DOC" ? "info" : "neutral";
        var meta = string.IsNullOrWhiteSpace(Meta) ? "" : $"<span class=\"file_item_meta\">{encoder.Encode(Meta)}</span>";
        var actionHtml = string.IsNullOrWhiteSpace(actions) ? "" : $"<div class=\"file_item_actions\">{actions}</div>";

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("file_item");
        output.Content.SetHtmlContent(
            $"<span class=\"file_item_badge file_item_{kind}\" aria-hidden=\"true\">{encoder.Encode(ext)}</span>" +
            $"<div class=\"file_item_body\"><a class=\"file_item_name\" href=\"{encoder.Encode(Href)}\" target=\"_blank\" rel=\"noopener noreferrer\" title=\"{encoder.Encode(Name)}\">{encoder.Encode(Name)}</a>{meta}</div>" +
            actionHtml);
    }
}
