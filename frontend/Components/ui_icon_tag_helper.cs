using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StudentTaskTracker.Ui;

[HtmlTargetElement("ui-icon")]
public class UiIconTagHelper : TagHelper
{
    public string Name { get; set; } = "circle";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("icon");
        output.Attributes.SetAttribute("viewBox", "0 0 24 24");
        output.Attributes.SetAttribute("aria-hidden", "true");
        output.Attributes.SetAttribute("focusable", "false");
        output.Content.SetHtmlContent(Icons.Inner(Name));
    }
}
