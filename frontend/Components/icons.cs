namespace StudentTaskTracker.Ui;

public static class Icons
{
    private static readonly Dictionary<string, string> Paths = new()
    {
        ["plus"] = "<path d=\"M12 5v14M5 12h14\"/>",
        ["check"] = "<path d=\"M20 6 9 17l-5-5\"/>",
        ["check_circle"] = "<circle cx=\"12\" cy=\"12\" r=\"9\"/><path d=\"m8 12 3 3 5-6\"/>",
        ["circle"] = "<circle cx=\"12\" cy=\"12\" r=\"9\"/>",
        ["x"] = "<path d=\"M18 6 6 18M6 6l12 12\"/>",
        ["edit"] = "<path d=\"M12 20h9\"/><path d=\"M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4Z\"/>",
        ["trash"] = "<path d=\"M3 6h18\"/><path d=\"M8 6V4h8v2\"/><path d=\"M19 6l-1 14H6L5 6\"/><path d=\"M10 11v6M14 11v6\"/>",
        ["calendar"] = "<rect x=\"3\" y=\"4\" width=\"18\" height=\"18\" rx=\"2\"/><path d=\"M16 2v4M8 2v4M3 10h18\"/>",
        ["clock"] = "<circle cx=\"12\" cy=\"12\" r=\"9\"/><path d=\"M12 7v5l3 2\"/>",
        ["eye"] = "<path d=\"M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12Z\"/><circle cx=\"12\" cy=\"12\" r=\"3\"/>",
        ["eye_off"] = "<path d=\"M3 3l18 18\"/><path d=\"M10.6 6.1A9.9 9.9 0 0 1 12 6c6 0 10 6 10 6a17 17 0 0 1-3.2 3.9M6.6 6.7C3.9 8.4 2 12 2 12s4 7 10 7c1.7 0 3.2-.5 4.5-1.2\"/><path d=\"M9.9 9.9a3 3 0 0 0 4.2 4.2\"/>",
        ["help"] = "<circle cx=\"12\" cy=\"12\" r=\"9\"/><path d=\"M9.1 9a3 3 0 0 1 5.8 1c0 2-3 2.5-3 4.5\"/><path d=\"M12 17.5h.01\"/>",
        ["chevron_down"] = "<path d=\"m6 9 6 6 6-6\"/>",
        ["back"] = "<path d=\"m15 18-6-6 6-6\"/>",
        ["menu"] = "<path d=\"M4 6h16M4 12h16M4 18h16\"/>",
        ["image"] = "<rect x=\"3\" y=\"3\" width=\"18\" height=\"18\" rx=\"2\"/><circle cx=\"9\" cy=\"9\" r=\"2\"/><path d=\"m21 15-5-5L5 21\"/>",
        ["upload"] = "<path d=\"M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4\"/><path d=\"m17 8-5-5-5 5M12 3v12\"/>",
        ["next"] = "<path d=\"m9 18 6-6-6-6\"/>",
        ["sun"] = "<circle cx=\"12\" cy=\"12\" r=\"4\"/><path d=\"M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4\"/>",
        ["moon"] = "<path d=\"M21 12.8A9 9 0 1 1 11.2 3a7 7 0 0 0 9.8 9.8Z\"/>",
        ["tasks"] = "<path d=\"M9 6h12M9 12h12M9 18h12\"/><path d=\"m3 6 1 1 2-2M3 12l1 1 2-2M3 18l1 1 2-2\"/>",
        ["book"] = "<path d=\"M4 4.5A2.5 2.5 0 0 1 6.5 2H20v17H6.5A2.5 2.5 0 0 0 4 21.5Z\"/><path d=\"M4 19.5V4.5\"/>",
        ["home"] = "<path d=\"m3 11 9-8 9 8\"/><path d=\"M5 10v10h14V10\"/>",
        ["users"] = "<circle cx=\"9\" cy=\"8\" r=\"3.5\"/><path d=\"M2.5 20c.6-3.5 3.3-5.5 6.5-5.5s5.9 2 6.5 5.5\"/><path d=\"M16 4.6a3.5 3.5 0 0 1 0 6.8M18 14.7c2 .7 3.2 2.5 3.5 5.3\"/>",
        ["user"] = "<circle cx=\"12\" cy=\"8\" r=\"4\"/><path d=\"M4 21c.8-4 4-6 8-6s7.2 2 8 6\"/>",
        ["search"] = "<circle cx=\"11\" cy=\"11\" r=\"7\"/><path d=\"m21 21-4.3-4.3\"/>",
        ["filter"] = "<path d=\"M3 5h18l-7 8v6l-4-2v-4Z\"/>",
        ["logout"] = "<path d=\"M9 21H5V3h4\"/><path d=\"m16 17 5-5-5-5M21 12H9\"/>",
        ["alert"] = "<path d=\"M12 3 2 20h20Z\"/><path d=\"M12 10v5M12 18h.01\"/>",
        ["inbox"] = "<path d=\"M22 12h-6l-2 3h-4l-2-3H2\"/><path d=\"M5.5 5h13L22 12v7H2v-7Z\"/>",
        ["flag"] = "<path d=\"M5 21V4\"/><path d=\"M5 4h12l-2 4 2 4H5\"/>",
        ["activity"] = "<path d=\"M22 12h-4l-3 9L9 3l-3 9H2\"/>",
        ["send"] = "<path d=\"m22 2-7 20-4-9-9-4Z\"/><path d=\"M22 2 11 13\"/>",
        ["lock"] = "<rect x=\"4\" y=\"11\" width=\"16\" height=\"10\" rx=\"2\"/><path d=\"M8 11V7a4 4 0 0 1 8 0v4\"/>",
        ["layers"] = "<path d=\"m12 3 9 5-9 5-9-5Z\"/><path d=\"m3 13 9 5 9-5\"/>",
        ["map_pin"] = "<path d=\"M12 21s7-6.2 7-11a7 7 0 0 0-14 0c0 4.8 7 11 7 11Z\"/><circle cx=\"12\" cy=\"10\" r=\"2.5\"/>"
    };

    public static string Inner(string name) => Paths.TryGetValue(name, out var path) ? path : Paths["circle"];

    public static string Svg(string name, string extraClass = "")
    {
        var classes = string.IsNullOrWhiteSpace(extraClass) ? "icon" : $"icon {extraClass}";
        return $"<svg class=\"{classes}\" viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\">{Inner(name)}</svg>";
    }
}
