using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StudentTaskTracker.Ui;

[HtmlTargetElement("ui-page-head")]
public class UiPageHeadTagHelper : TagHelper
{
    public string Title { get; set; } = "";
    public string? Subtitle { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        var actions = (await output.GetChildContentAsync()).GetContent();
        var subtitle = string.IsNullOrWhiteSpace(Subtitle) ? "" : $"<p class=\"page_head_sub\">{encoder.Encode(TextFormat.Format(Subtitle))}</p>";
        var actionHtml = string.IsNullOrWhiteSpace(actions) ? "" : $"<div class=\"row row_evenly page_head_actions\">{actions}</div>";

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("page_head");
        output.Content.SetHtmlContent(
            $"<div class=\"page_head_text\"><h1 class=\"page_head_title\">{encoder.Encode(TextFormat.Format(Title))}</h1>{subtitle}</div>{actionHtml}");
    }
}

[HtmlTargetElement("ui-section-head")]
public class UiSectionHeadTagHelper : TagHelper
{
    public string Title { get; set; } = "";
    public string Level { get; set; } = "h2";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        var note = (await output.GetChildContentAsync()).GetContent();
        var level = Level == "h3" ? "h3" : "h2";
        var noteHtml = string.IsNullOrWhiteSpace(note) ? "" : $"<div class=\"section_head_note\">{note}</div>";

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("section_head");
        output.Content.SetHtmlContent($"<{level} class=\"section_head_title\">{encoder.Encode(TextFormat.Format(Title))}</{level}>{noteHtml}");
    }
}

[HtmlTargetElement("ui-table-wrapper")]
public class UiTableWrapperTagHelper : TagHelper
{
    public string Label { get; set; } = "Table";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("table_wrapper");
        output.Attributes.SetAttribute("role", "region");
        output.Attributes.SetAttribute("tabindex", "0");
        output.Attributes.SetAttribute("aria-label", TextFormat.Format(Label));
    }
}

[HtmlTargetElement("ui-empty-state")]
public class UiEmptyStateTagHelper : TagHelper
{
    public string Icon { get; set; } = "inbox";
    public string Title { get; set; } = "";
    public string? Body { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        var action = (await output.GetChildContentAsync()).GetContent();
        var body = string.IsNullOrWhiteSpace(Body) ? "" : $"<p class=\"empty_state_body\">{encoder.Encode(TextFormat.Format(Body))}</p>";
        var actionHtml = string.IsNullOrWhiteSpace(action) ? "" : $"<div class=\"empty_state_action\">{action}</div>";

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("empty_state");
        output.Content.SetHtmlContent(
            $"<span class=\"empty_state_badge\">{Icons.Svg(Icon)}</span><h3 class=\"empty_state_title\">{encoder.Encode(TextFormat.Format(Title))}</h3>{body}{actionHtml}");
    }
}

[HtmlTargetElement("ui-chip")]
public class UiChipTagHelper : TagHelper
{
    public string Kind { get; set; } = "neutral";
    public string? Icon { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        var text = (await output.GetChildContentAsync()).GetContent().Trim();
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass($"chip chip_{Kind}");
        var icon = string.IsNullOrEmpty(Icon) ? "" : Icons.Svg(Icon);
        output.Content.SetHtmlContent($"{icon}<span class=\"chip_text\">{encoder.Encode(TextFormat.Format(text))}</span>");
    }
}

[HtmlTargetElement("ui-modal")]
public class UiModalTagHelper : TagHelper
{
    public string Title { get; set; } = "";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        var body = (await output.GetChildContentAsync()).GetContent();
        var id = output.Attributes.TryGetAttribute("id", out var attribute) ? attribute.Value?.ToString() ?? "modal" : "modal";

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("modal");
        output.Attributes.SetAttribute("hidden", "hidden");
        output.Attributes.SetAttribute("role", "dialog");
        output.Attributes.SetAttribute("aria-modal", "true");
        output.Attributes.SetAttribute("aria-labelledby", $"{id}_title");
        output.Content.SetHtmlContent(
            "<div class=\"modal_panel\">" +
            $"<div class=\"modal_header\"><h2 class=\"modal_title\" id=\"{id}_title\">{encoder.Encode(TextFormat.Format(Title))}</h2>" +
            $"<button type=\"button\" class=\"btn btn_ghost btn_icon\" data-close-modal aria-label=\"Close\" title=\"Close\">{Icons.Svg("x")}</button></div>" +
            $"<div class=\"modal_body\">{body}</div></div>");
    }
}
