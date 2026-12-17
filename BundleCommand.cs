using System.CommandLine;

namespace Cb;

internal enum SortBy { Name, Type }

internal sealed class BundleCommand : Command
{
    private static readonly StringComparer PathComparer = StringComparer.OrdinalIgnoreCase;

    private static readonly HashSet<string> ExcludedDirectories = new(PathComparer)
    {
        "bin", "obj", "debug", "release", "node_modules", ".git", ".vs", ".vscode", ".idea"
    };

    // Skips symbolic links / junctions (prevents endless loops) and folders we may not read.
    private static readonly EnumerationOptions Enumeration = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System
    };

    public Option<string[]> Language { get; } = new("--language", "-l")
    {
        Description = $"Languages to include, or 'all' ({CodeLanguages.Supported}).",
        Required = true,
        AllowMultipleArgumentsPerToken = true
    };

    public Option<FileInfo> Output { get; } = new("--output", "-o")
    {
        Description = "Bundle file name or full path.",
        DefaultValueFactory = _ => new FileInfo("bundle.txt")
    };

    public Option<bool> Note { get; } = new("--note", "-n")
    {
        Description = "Write the source file's relative path as a comment before its code."
    };

    public Option<SortBy> Sort { get; } = new("--sort", "-s")
    {
        Description = "Copy order: by file name or by code type.",
        DefaultValueFactory = _ => SortBy.Name
    };

    public Option<bool> RemoveEmptyLines { get; } = new("--remove-empty-lines", "-r")
    {
        Description = "Remove empty lines from the source code."
    };

    public Option<string> Author { get; } = new("--author", "-a")
    {
        Description = "Author name, written as a comment at the top of the bundle."
    };

    public BundleCommand() : base("bundle", "Bundle the code files in the current directory into one file.")
    {
        Language.Validators.Add(result =>
        {
            if (CodeLanguages.Validate(result.Tokens.Select(t => t.Value).ToList()) is { } error)
                result.AddError(error);
        });

        Author.Validators.Add(result =>
        {
            if (result.Tokens.Any(t => string.IsNullOrWhiteSpace(t.Value)))
                result.AddError("Author name cannot be empty.");
        });

        Options.Add(Language);
        Options.Add(Output);
        Options.Add(Note);
        Options.Add(Sort);
        Options.Add(RemoveEmptyLines);
        Options.Add(Author);

        SetAction(Execute);
    }

    private int Execute(ParseResult parseResult)
    {
        var output = parseResult.GetValue(Output)!;
        if (Directory.Exists(output.FullName))
            return Fail($"'{output.FullName}' is a directory. Please specify a file name.");
        if (output.Directory is { Exists: false })
            return Fail($"Directory '{output.DirectoryName}' does not exist.");

        var root = Directory.GetCurrentDirectory();
        var extensions = CodeLanguages.Resolve(parseResult.GetValue(Language)!)
                                      .SelectMany(l => l.Extensions)
                                      .ToHashSet(PathComparer);

        try
        {
            var files = OrderFiles(
                    EnumerateSourceFiles(root, extensions).Where(f => !PathComparer.Equals(f, output.FullName)),
                    parseResult.GetValue(Sort))
                .ToList();

            if (files.Count == 0)
                return Fail("No matching code files were found in the current directory.");

            WriteBundle(output.FullName, root, files,
                parseResult.GetValue(Note), parseResult.GetValue(RemoveEmptyLines), parseResult.GetValue(Author));

            Console.WriteLine($"Bundled {files.Count} file(s) into '{output.FullName}'.");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The system message names the exact file at fault: a source file or the output file.
            return Fail($"Could not create the bundle: {ex.Message}");
        }
    }

    private static IEnumerable<string> EnumerateSourceFiles(string root, HashSet<string> extensions)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.TryPop(out var directory))
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*", Enumeration))
                if (extensions.Contains(Path.GetExtension(file)))
                    yield return file;

            foreach (var sub in Directory.EnumerateDirectories(directory, "*", Enumeration))
                if (!ExcludedDirectories.Contains(Path.GetFileName(sub)))
                    pending.Push(sub);
        }
    }

    private static IEnumerable<string> OrderFiles(IEnumerable<string> files, SortBy sortBy) =>
        (sortBy == SortBy.Type
            ? files.OrderBy(f => CodeLanguages.LanguageOf(f), PathComparer).ThenBy(f => Path.GetFileName(f), PathComparer)
            : files.OrderBy(f => Path.GetFileName(f), PathComparer))
        .ThenBy(f => f, PathComparer);

    private static void WriteBundle(string path, string root, List<string> files,
        bool note, bool removeEmptyLines, string? author)
    {
        // Writes to a temporary file first, so a failure never leaves a half-written bundle
        // and never destroys a previous bundle with the same name.
        var temp = path + ".tmp";
        try
        {
            using (var writer = new StreamWriter(temp))
            {
                if (author is not null)
                    writer.WriteLine(CodeLanguages.Comment(files[0], $"Author: {author}"));

                foreach (var file in files)
                {
                    if (note)
                        writer.WriteLine(CodeLanguages.Comment(file, $"Source: {Path.GetRelativePath(root, file)}"));

                    // Streams line by line, so even large files are not loaded into memory at once.
                    foreach (var line in File.ReadLines(file))
                        if (!removeEmptyLines || !string.IsNullOrWhiteSpace(line))
                            writer.WriteLine(line);

                    writer.WriteLine();
                }
            }

            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            File.Delete(temp);
            throw;
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}
