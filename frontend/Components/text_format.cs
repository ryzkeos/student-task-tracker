using System.Text;
using System.Text.RegularExpressions;

namespace StudentTaskTracker.Ui;

public static class TextFormat
{
    private static readonly HashSet<string> MinorWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "to", "of", "for", "and", "or", "a", "the", "at", "in", "on", "by", "with"
    };

    public static string Format(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var value = text.Trim();
        return CountSentences(value) >= 3 ? Sentence(value) : Title(value);
    }

    private static int CountSentences(string value) => Regex.Matches(value, @"[.!?](\s|$)").Count;

    private static string Sentence(string value)
    {
        var builder = new StringBuilder(value.Length);
        var capitalize = true;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (capitalize && char.IsLetter(c))
            {
                builder.Append(char.ToUpperInvariant(c));
                capitalize = false;
                continue;
            }
            builder.Append(c);
            if ((c == '.' || c == '!' || c == '?') && (i + 1 == value.Length || char.IsWhiteSpace(value[i + 1])))
            {
                capitalize = true;
            }
        }
        return builder.ToString();
    }

    private static string Title(string value)
    {
        var words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++) words[i] = TitleWord(words[i], i == 0);
        return string.Join(' ', words);
    }

    private static string TitleWord(string word, bool first)
    {
        if (IsAllCaps(word)) return word;
        if (word.Any(c => char.IsDigit(c) || c == '@' || c == '_' || c == '/' || c == ':')) return word;
        if (!first && MinorWords.Contains(word)) return word.ToLowerInvariant();
        return char.ToUpperInvariant(word[0]) + word[1..];
    }

    private static bool IsAllCaps(string word)
    {
        var letters = word.Where(char.IsLetter).ToArray();
        return letters.Length >= 2 && letters.All(char.IsUpper);
    }
}
