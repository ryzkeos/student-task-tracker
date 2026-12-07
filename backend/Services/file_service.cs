using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace StudentTaskTracker.Services;

public partial class FileService
{
    public const long MaxBytes = 10 * 1024 * 1024;
    public const string Accept = ".pdf,.docx,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public const string Hint = "PDF or DOCX, 10 MB max";

    private readonly string root;

    public FileService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var basePath = configuration["Uploads:Path"];
        if (string.IsNullOrWhiteSpace(basePath)) basePath = Path.Combine(environment.ContentRootPath, "data", "uploads");
        root = Path.GetFullPath(Path.Combine(basePath, "files"));
        Directory.CreateDirectory(root);
    }

    [GeneratedRegex("^[a-f0-9]{32}\\.(pdf|docx)$")]
    private static partial Regex NamePattern();

    public string? PathFor(string? name) =>
        name is not null && NamePattern().IsMatch(name) ? Path.Combine(root, name) : null;

    public static bool IsPdf(string name) => name.EndsWith(".pdf", StringComparison.Ordinal);

    public static string ContentType(string name) => IsPdf(name)
        ? "application/pdf"
        : "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public async Task<(string? Error, string? StoredName, string? OriginalName, long Size)> SaveAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return ("Choose a PDF or DOCX file.", null, null, 0);
        if (file.Length > MaxBytes) return ("Choose a file of 10 MB or less.", null, null, 0);

        var original = SafeOriginalName(file.FileName);
        var wanted = Path.GetExtension(original).ToLowerInvariant();
        if (wanted != ".pdf" && wanted != ".docx") return ("Choose a PDF or DOCX file.", null, null, 0);

        var name = Guid.NewGuid().ToString("N") + wanted;
        var path = Path.Combine(root, name);
        await using (var input = file.OpenReadStream())
        await using (var output = File.Create(path))
        {
            await input.CopyToAsync(output);
        }

        if (!Looks(path, wanted))
        {
            DeleteQuietly(path);
            return ($"This file is not a real {wanted[1..].ToUpperInvariant()} document.", null, null, 0);
        }
        return (null, name, original, file.Length);
    }

    public void Delete(string? name)
    {
        var path = PathFor(name);
        if (path is not null) DeleteQuietly(path);
    }

    public static string SafeOriginalName(string? name)
    {
        var clean = new string(Path.GetFileName(name ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (clean.Length == 0) return "file";
        if (clean.Length <= 120) return clean;
        var extension = Path.GetExtension(clean);
        return clean[..(120 - extension.Length)] + extension;
    }

    public static string FormatSize(long bytes)
    {
        var kb = bytes / 1024.0;
        return kb < 1024
            ? $"{kb.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} KB"
            : $"{(kb / 1024).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} MB";
    }

    private static bool Looks(string path, string extension)
    {
        try
        {
            if (extension == ".pdf")
            {
                using var stream = File.OpenRead(path);
                var head = new byte[1024];
                var read = stream.Read(head, 0, head.Length);
                return Encoding.Latin1.GetString(head, 0, read).Contains("%PDF-", StringComparison.Ordinal);
            }
            using var zip = ZipFile.OpenRead(path);
            return zip.GetEntry("word/document.xml") is not null;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or NotSupportedException)
        {
            return false;
        }
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException)
        {
        }
    }
}
