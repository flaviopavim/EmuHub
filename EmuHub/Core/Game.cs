using System.Text.RegularExpressions;

namespace EmuHub.Core;

/// <summary>An indexed game. ArtName is the file name without extension (used to find the cover).</summary>
public sealed record Game(string Name, string Path, string SystemId, string ArtName = "", long Size = 0, long Mtime = 0)
{
    public string Initials
    {
        get
        {
            var words = Name.Split([' ', '-', '_', ':'], StringSplitOptions.RemoveEmptyEntries);
            return words.Length switch
            {
                0 => "?",
                1 => words[0][..Math.Min(2, words[0].Length)].ToUpperInvariant(),
                _ => (words[0][..1] + words[1][..1]).ToUpperInvariant(),
            };
        }
    }
}

public static partial class Names
{
    [GeneratedRegex(@"\s*[\(\[][^\)\]]*[\)\]]")]
    private static partial Regex Tags();

    /// <summary>"Super Mario World (USA) [!]" -> "Super Mario World".</summary>
    public static string Clean(string raw)
    {
        var s = Tags().Replace(raw, "").Trim();
        return s.Length > 0 ? s : raw;
    }
}
