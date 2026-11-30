using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StudentTaskTracker.Ui;

[HtmlTargetElement("ui-field")]
public class UiFieldTagHelper : TagHelper
{
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Default;

    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = default!;

    public string? Label { get; set; }
    public string Type { get; set; } = "text";
    public IEnumerable<SelectListItem>? Items { get; set; }
    public string? Autocomplete { get; set; }
    public int Rows { get; set; } = 4;
    public bool Required { get; set; }
    public bool PasswordHelp { get; set; }
    public string? Min { get; set; }
    public string? Max { get; set; }
    public string? Step { get; set; }
    public int? MaxLength { get; set; }
    public string? InputMode { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var name = For.Name;
        var id = name.Replace('.', '_').Replace('[', '_').Replace(']', '_');
        var type = Type.ToLowerInvariant();
        var label = TextFormat.Format(Label ?? For.Metadata.DisplayName ?? For.Metadata.PropertyName ?? name);

        ViewContext.ViewData.ModelState.TryGetValue(name, out var entry);
        var error = entry?.Errors.FirstOrDefault()?.ErrorMessage;
        var value = type == "password" ? "" : entry?.AttemptedValue ?? ValueText(For.Model, type);
        var invalid = !string.IsNullOrEmpty(error);

        var floatAlways = Items is not null;
        var kind = Items is not null ? "select" : type == "textarea" ? "textarea" : type;

        var attrs = new StringBuilder();
        attrs.Append($" id=\"{id}\" name=\"{Encoder.Encode(name)}\"");
        attrs.Append($" aria-describedby=\"{id}_error\"");
        if (invalid) attrs.Append(" aria-invalid=\"true\"");
        if (Required) attrs.Append(" required aria-required=\"true\"");
        if (!string.IsNullOrEmpty(Autocomplete)) attrs.Append($" autocomplete=\"{Encoder.Encode(Autocomplete)}\"");

        var control = new StringBuilder();
        if (Items is not null)
        {
            control.Append($"<select class=\"ui_field_input\"{attrs}>");
            foreach (var item in Items)
            {
                var selected = item.Selected || string.Equals(item.Value, value, StringComparison.Ordinal) ? " selected" : "";
                control.Append($"<option value=\"{Encoder.Encode(item.Value ?? "")}\"{selected}>{Encoder.Encode(item.Text)}</option>");
            }
            control.Append("</select>");
        }
        else if (type == "textarea")
        {
            if (MaxLength is not null) attrs.Append($" maxlength=\"{MaxLength}\"");
            control.Append($"<textarea class=\"ui_field_input\" rows=\"{Rows}\" placeholder=\" \"{attrs}>{Encoder.Encode(value)}</textarea>");
        }
        else
        {
            var htmlType = type == "search" ? "search" : type;
            if (Min is not null) attrs.Append($" min=\"{Encoder.Encode(Min)}\"");
            if (Max is not null) attrs.Append($" max=\"{Encoder.Encode(Max)}\"");
            if (Step is not null) attrs.Append($" step=\"{Encoder.Encode(Step)}\"");
            if (MaxLength is not null) attrs.Append($" maxlength=\"{MaxLength}\"");
            if (InputMode is not null) attrs.Append($" inputmode=\"{Encoder.Encode(InputMode)}\"");
            control.Append($"<input class=\"ui_field_input\" type=\"{htmlType}\" placeholder=\" \" value=\"{Encoder.Encode(value)}\"{attrs} />");
        }

        control.Append($"<label class=\"ui_field_label\" for=\"{id}\">{Encoder.Encode(label)}</label>");
        control.Append(Adornments(type, kind, id));

        var wrapper = new StringBuilder();
        wrapper.Append($"<div class=\"ui_field ui_field_{kind}{(floatAlways ? " ui_field_floated" : "")}{(invalid ? " ui_field_invalid" : "")}\">");
        wrapper.Append($"<div class=\"ui_field_control\">{control}</div>");
        wrapper.Append($"<p class=\"ui_field_error\" id=\"{id}_error\" aria-live=\"polite\">{Encoder.Encode(error ?? "")}</p>");
        wrapper.Append("</div>");

        output.TagName = null;
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Content.SetHtmlContent(wrapper.ToString());
    }

    private string Adornments(string type, string kind, string id)
    {
        if (kind == "select") return $"<span class=\"ui_field_icon\">{Icons.Svg("chevron_down")}</span>";
        if (type == "search")
        {
            return "<button type=\"submit\" class=\"ui_field_button\" aria-label=\"Search\" title=\"Search\">" + Icons.Svg("search") + "</button>";
        }
        if (type == "password")
        {
            var buttons = new StringBuilder("<span class=\"ui_field_buttons\">");
            if (PasswordHelp)
            {
                buttons.Append("<button type=\"button\" class=\"ui_field_button\" data-open-modal=\"password_help\" aria-label=\"Password Help\" title=\"Password Help\">" + Icons.Svg("help") + "</button>");
            }
            buttons.Append($"<button type=\"button\" class=\"ui_field_button\" data-toggle-password=\"{id}\" aria-label=\"Show Password\" title=\"Show Password\" aria-pressed=\"false\">" + Icons.Svg("eye") + "</button>");
            buttons.Append("</span>");
            return buttons.ToString();
        }
        return "";
    }

    private static string ValueText(object? value, string type) => value switch
    {
        null => "",
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? ""
    };
}
