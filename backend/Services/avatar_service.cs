using System.Text.RegularExpressions;

namespace StudentTaskTracker.Services;

public partial class AvatarService
{
    public const long MaxBytes = 2 * 1024 * 1024;
    public const string Accept = "image/png,image/jpeg,image/webp";

    private readonly string root;

    public AvatarService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var basePath = configuration["Uploads:Path"];
        if (string.IsNullOrWhiteSpace(basePath)) basePath = Path.Combine(environment.ContentRootPath, "data", "uploads");
        root = Path.GetFullPath(Path.Combine(basePath, "avatars"));
        Directory.CreateDirectory(root);
    }

    [GeneratedRegex("^[a-f0-9]{32}\\.(jpg|png|webp)$")]
    private static partial Regex NamePattern();

    public string? PathFor(string? name) =>
        name is not null && NamePattern().IsMatch(name) ? Path.Combine(root, name) : null;

    public static string ContentType(string name) =>
        name.EndsWith(".png", StringComparison.Ordinal) ? "image/png"
        : name.EndsWith(".webp", StringComparison.Ordinal) ? "image/webp"
        : "image/jpeg";

    public async Task<(string? Error, string? FileName)> SaveAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return ("Choose an image to upload.", null);
        if (file.Length > MaxBytes) return ("Choose an image of 2 MB or less.", null);

        var header = new byte[12];
        int read;
        await using (var probe = file.OpenReadStream())
        {
            read = await probe.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        }

        var extension = Sniff(header, read);
        if (extension is null) return ("Choose a PNG, JPG or WebP image.", null);

        var name = Guid.NewGuid().ToString("N") + extension;
        await using (var input = file.OpenReadStream())
        await using (var output = File.Create(Path.Combine(root, name)))
        {
            await input.CopyToAsync(output);
        }
        return (null, name);
    }

    public void Clear()
    {
        foreach (var file in Directory.EnumerateFiles(root))
        {
            try { File.Delete(file); } catch (IOException) { }
        }
    }

    public void Delete(string? name)
    {
        var path = PathFor(name);
        if (path is null || !File.Exists(path)) return;
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
    }

    public static string SafeOriginalName(string? name)
    {
        var clean = new string((Path.GetFileName(name ?? "") ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (clean.Length == 0) return "photo";
        return clean.Length <= 120 ? clean : clean[..120];
    }

    public static string FormatSize(long? bytes)
    {
        if (bytes is null) return "Not Set";
        var kb = bytes.Value / 1024.0;
        return kb < 1024
            ? $"{kb.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} KB"
            : $"{(kb / 1024).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} MB";
    }

    private static string? Sniff(byte[] h, int n)
    {
        if (n >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A) return ".png";
        if (n >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
        if (n >= 12 && h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P') return ".webp";
        return null;
    }
}
