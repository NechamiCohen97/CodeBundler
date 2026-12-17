using System.CommandLine;

namespace Cb;

internal sealed class CreateRspCommand : Command
{
    private const StringComparison IgnoreCase = StringComparison.OrdinalIgnoreCase;

    private readonly BundleCommand _bundle;

    private readonly Option<FileInfo> _file = new("--file", "-f")
    {
        Description = "Name or path of the response file to create.",
        DefaultValueFactory = _ => new FileInfo("bundle.rsp")
    };

    public CreateRspCommand(BundleCommand bundle)
        : base("create-rsp", "Interactively create a response file for the bundle command.")
    {
        _bundle = bundle;
        Options.Add(_file);
        SetAction(Execute);
    }

    private int Execute(ParseResult parseResult)
    {
        var file = parseResult.GetValue(_file)!;
        try
        {
            File.WriteAllLines(file.FullName, AskForBundleLines());
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Input ended before all answers were given. No file was created.");
            return 1;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not create '{file.FullName}': {ex.Message}");
            return 1;
        }

        var app = parseResult.RootCommandResult.Command.Name;
        Console.WriteLine($"Created '{file.FullName}'. Run it with: {app} @\"{file.FullName}\"");
        return 0;
    }

    // Option names are taken from BundleCommand itself, so they are never duplicated or out of sync.
    private List<string> AskForBundleLines()
    {
        var lines = new List<string> { _bundle.Name };

        var languages = Ask($"Languages, separated by spaces ({CodeLanguages.Supported}): ",
            a => CodeLanguages.Validate(SplitWords(a)));
        lines.Add($"{_bundle.Language.Name} {string.Join(' ', SplitWords(languages))}");

        var output = Ask("Output file name or full path (Enter for bundle.txt): ", UnsafeTextError);
        if (output.Length > 0)
            lines.Add($"{_bundle.Output.Name} {Quote(output)}");

        if (AskYesNo("Add the source path of each file as a comment? (y/n): "))
            lines.Add(_bundle.Note.Name);

        var sort = Ask("Sort by 'name' or 'type' (Enter for name): ",
            a => a.Length == 0 || Enum.GetNames<SortBy>().Any(n => n.Equals(a, IgnoreCase))
                ? null
                : "Please type 'name' or 'type', or press Enter.");
        if (sort.Length > 0)
            lines.Add($"{_bundle.Sort.Name} {sort.ToLowerInvariant()}");

        if (AskYesNo("Remove empty lines? (y/n): "))
            lines.Add(_bundle.RemoveEmptyLines.Name);

        var author = Ask("Author name (Enter to skip): ", UnsafeTextError);
        if (author.Length > 0)
            lines.Add($"{_bundle.Author.Name} {Quote(author)}");

        return lines;
    }

    /// <summary>Asks until <paramref name="validate"/> returns null; otherwise prints the error it returns.</summary>
    private static string Ask(string prompt, Func<string, string?> validate)
    {
        while (true)
        {
            Console.Write(prompt);
            // Surrounding quotes are dropped (users are used to quoting paths); Quote() adds them back in the file.
            var answer = (Console.ReadLine() ?? throw new OperationCanceledException()).Trim().Trim('"').Trim();
            if (validate(answer) is not { } error)
                return answer;
            Console.WriteLine(error);
        }
    }

    private static bool AskYesNo(string prompt) =>
        Ask(prompt, a => a.Equals("y", IgnoreCase) || a.Equals("n", IgnoreCase) ? null : "Please type y or n.")
            .Equals("y", IgnoreCase);

    private static string[] SplitWords(string text) => text.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);

    // In a response file, '"' delimits tokens and '#' starts a comment, so free text may not contain them.
    private static string? UnsafeTextError(string text) =>
        text.IndexOfAny(['"', '#']) < 0 ? null : "The characters \" and # cannot be used here.";

    private static string Quote(string value) => $"\"{value}\"";
}
