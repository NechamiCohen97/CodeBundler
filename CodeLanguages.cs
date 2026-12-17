namespace Cb;

internal sealed record CodeLanguage(string Name, string CommentFormat, string[] Extensions);

internal static class CodeLanguages
{
    public const string All = "all";

    private static readonly CodeLanguage[] Catalog =
    [
        new("csharp", "// {0}", [".cs"]),
        new("java", "// {0}", [".java"]),
        new("python", "# {0}", [".py"]),
        new("javascript", "// {0}", [".js", ".jsx"]),
        new("typescript", "// {0}", [".ts", ".tsx"]),
        new("c", "// {0}", [".c", ".h"]),
        new("cpp", "// {0}", [".cpp", ".hpp", ".cc"]),
        new("sql", "-- {0}", [".sql"]),
        new("html", "<!-- {0} -->", [".html", ".htm"]),
        new("css", "/* {0} */", [".css"]),
    ];

    private static readonly Dictionary<string, CodeLanguage> ByName =
        Catalog.ToDictionary(l => l.Name, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, CodeLanguage> ByExtension =
        Catalog.SelectMany(l => l.Extensions, (language, extension) => (language, extension))
               .ToDictionary(p => p.extension, p => p.language, StringComparer.OrdinalIgnoreCase);

    public static string Supported { get; } = string.Join(", ", Catalog.Select(l => l.Name).Append(All));

    /// <summary>Returns an error message for unknown or missing languages, or null if all are valid.</summary>
    public static string? Validate(IReadOnlyCollection<string> names)
    {
        if (names.Count == 0)
            return "Please enter at least one language.";

        var unknown = names.Where(n => !n.Equals(All, StringComparison.OrdinalIgnoreCase) && !ByName.ContainsKey(n)).ToList();
        return unknown.Count == 0
            ? null
            : $"Unknown language(s): {string.Join(", ", unknown)}. Supported: {Supported}.";
    }

    public static IEnumerable<CodeLanguage> Resolve(string[] names) =>
        names.Any(n => n.Equals(All, StringComparison.OrdinalIgnoreCase))
            ? Catalog
            : names.Select(n => ByName[n]).Distinct();

    /// <summary>The language name of a file, used for sorting by code type.</summary>
    public static string LanguageOf(string file) => Of(file).Name;

    /// <summary>Wraps text in the comment syntax of the file's language.</summary>
    public static string Comment(string file, string text) => string.Format(Of(file).CommentFormat, text);

    private static CodeLanguage Of(string file) => ByExtension[Path.GetExtension(file)];
}
