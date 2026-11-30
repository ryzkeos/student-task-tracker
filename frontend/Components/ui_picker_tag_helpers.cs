using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StudentTaskTracker.Ui;

internal static class PickerMarkup
{
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Default;
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public static string DateStored(object? model) => model switch
    {
        DateTime d => d.ToString("yyyy-MM-dd", Culture),
        DateOnly d => d.ToString("yyyy-MM-dd", Culture),
        _ => ""
    };

    public static string TimeStored(object? model) => model switch
    {
        DateTime d => d.ToString("HH:mm", Culture),
        TimeOnly t => t.ToString("HH:mm", Culture),
        _ => ""
    };

    public static string DateTimeStored(object? model) =>
        model is DateTime d ? d.ToString("yyyy-MM-ddTHH:mm", Culture) : "";

    public static string DateDisplay(string stored) =>
        DateOnly.TryParseExact(stored, "yyyy-MM-dd", Culture, DateTimeStyles.None, out var d) ? d.ToString("MMM d, yyyy", Culture) : "";

    public static string TimeDisplay(string stored) =>
        TimeOnly.TryParseExact(stored, "HH:mm", Culture, DateTimeStyles.None, out var t) ? t.ToString("h:mm tt", Culture) : "";

    public static string Id(string name) => name.Replace('.', '_').Replace('[', '_').Replace(']', '_');

    public static string? Error(ViewContext context, string name, out string? attempted)
    {
        context.ViewData.ModelState.TryGetValue(name, out var entry);
        attempted = entry?.AttemptedValue;
        return entry?.Errors.FirstOrDefault()?.ErrorMessage;
    }

    public static string Part(string kind, string id, string? name, string describedBy, string label, string stored, string display, string defaultTime, bool invalid, bool required)
    {
        var icon = kind == "time" ? "clock" : "calendar";
        var filled = display.Length > 0 ? " ui_field_filled" : "";
        var sb = new StringBuilder();
        sb.Append($"<div class=\"ui_field ui_field_picker{filled}\" data-picker-field=\"{kind}\">");
        sb.Append("<div class=\"ui_field_control\">");
        var nameAttr = name is null ? "" : $" name=\"{Encoder.Encode(name)}\"";
        sb.Append($"<input type=\"hidden\" id=\"{id}\"{nameAttr} value=\"{Encoder.Encode(stored)}\" data-picker-value />");
        sb.Append($"<button type=\"button\" class=\"ui_field_input ui_picker_trigger\" id=\"{id}_trigger\" data-picker=\"{kind}\" data-default-time=\"{Encoder.Encode(defaultTime)}\" aria-haspopup=\"dialog\" aria-expanded=\"false\" aria-describedby=\"{describedBy}_error\"{(invalid ? " aria-invalid=\"true\"" : "")}{(required ? " aria-required=\"true\"" : "")}>");
        sb.Append($"<span class=\"ui_picker_text\" data-picker-text>{Encoder.Encode(display)}</span></button>");
        sb.Append($"<label class=\"ui_field_label\" for=\"{id}_trigger\">{Encoder.Encode(label)}</label>");
        sb.Append($"<span class=\"ui_field_icon\">{Icons.Svg(icon)}</span>");
        sb.Append("</div></div>");
        return sb.ToString();
    }

    public static string Wrapper(string kind, string inner, string id, string? error, bool invalid)
    {
        var sb = new StringBuilder();
        sb.Append($"<div class=\"ui_field_group{(invalid ? " ui_field_invalid" : "")}\" data-picker-group=\"{kind}\">");
        sb.Append(inner);
        sb.Append($"<p class=\"ui_field_error\" id=\"{id}_error\" aria-live=\"polite\">{Encoder.Encode(error ?? "")}</p>");
        sb.Append("</div>");
        return sb.ToString();
    }
}

[HtmlTargetElement("ui-date-field")]
public class UiDateFieldTagHelper : TagHelper
{
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = default!;

    public string? Label { get; set; }
    public bool Required { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var name = For.Name;
        var id = PickerMarkup.Id(name);
        var error = PickerMarkup.Error(ViewContext, name, out var attempted);
        var stored = attempted ?? PickerMarkup.DateStored(For.Model);
        var label = TextFormat.Format(Label ?? For.Metadata.DisplayName ?? name);

        var inner = PickerMarkup.Part("date", id, name, id, label, stored, PickerMarkup.DateDisplay(stored), "", !string.IsNullOrEmpty(error), Required);

        output.TagName = null;
        output.Content.SetHtmlContent(PickerMarkup.Wrapper("date", inner, id, error, !string.IsNullOrEmpty(error)));
    }
}

[HtmlTargetElement("ui-time-field")]
public class UiTimeFieldTagHelper : TagHelper
{
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = default!;

    public string? Label { get; set; }
    public bool Required { get; set; }
    public string DefaultTime { get; set; } = "09:00";

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var name = For.Name;
        var id = PickerMarkup.Id(name);
        var error = PickerMarkup.Error(ViewContext, name, out var attempted);
        var stored = attempted ?? PickerMarkup.TimeStored(For.Model);
        var label = TextFormat.Format(Label ?? For.Metadata.DisplayName ?? name);

        var inner = PickerMarkup.Part("time", id, name, id, label, stored, PickerMarkup.TimeDisplay(stored), DefaultTime, !string.IsNullOrEmpty(error), Required);

        output.TagName = null;
        output.Content.SetHtmlContent(PickerMarkup.Wrapper("time", inner, id, error, !string.IsNullOrEmpty(error)));
    }
}

[HtmlTargetElement("ui-date-time-field")]
public class UiDateTimeFieldTagHelper : TagHelper
{
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = default!;

    public string? Label { get; set; }
    public bool Required { get; set; }
    public string DefaultTime { get; set; } = "09:00";

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var name = For.Name;
        var id = PickerMarkup.Id(name);
        var error = PickerMarkup.Error(ViewContext, name, out var attempted);
        var stored = attempted ?? PickerMarkup.DateTimeStored(For.Model);
        var label = TextFormat.Format(Label ?? For.Metadata.DisplayName ?? name);

        var datePart = stored.Length >= 10 ? stored[..10] : "";
        var timePart = stored.Length >= 16 ? stored.Substring(11, 5) : "";
        var invalid = !string.IsNullOrEmpty(error);

        var inner = new StringBuilder();
        inner.Append($"<input type=\"hidden\" id=\"{id}\" name=\"{HtmlEncoder.Default.Encode(name)}\" value=\"{HtmlEncoder.Default.Encode(stored)}\" data-datetime-value />");
        inner.Append("<div class=\"row row_evenly ui_datetime_row\">");
        inner.Append(PickerMarkup.Part("date", $"{id}_date", null, id, $"{label} Date", datePart, PickerMarkup.DateDisplay(datePart), "", invalid, Required));
        inner.Append(PickerMarkup.Part("time", $"{id}_time", null, id, $"{label} Time", timePart, PickerMarkup.TimeDisplay(timePart), DefaultTime, invalid, Required));
        inner.Append("</div>");

        output.TagName = null;
        output.Content.SetHtmlContent(PickerMarkup.Wrapper("datetime", inner.ToString(), id, error, invalid));
    }
}
