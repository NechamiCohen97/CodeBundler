# CodeBundler (`cb`)

A .NET command-line tool that bundles source code files into a single file.

## Requirements

- .NET 9 SDK
- [System.CommandLine](https://www.nuget.org/packages/System.CommandLine) 2.0 (restored automatically on build)

## Installation

```
dotnet publish -c Release -o C:\Tools\cb
```

Add `C:\Tools\cb` to the `Path` environment variable, then open a new terminal. The `cb` command is now available from any folder.

## Commands

### `bundle`

Bundles the code files in the current folder and its subfolders into one file.

| Option | Alias | Description |
|---|---|---|
| `--language` | `-l` | **Required.** One or more languages, or `all`. |
| `--output` | `-o` | Bundle file name or full path. Default: `bundle.txt` in the current folder. Quote paths that contain spaces. |
| `--note` | `-n` | Writes each file's relative path as a comment before its code. |
| `--sort` | `-s` | `name` (alphabetical by file name, the default) or `type` (grouped by language). |
| `--remove-empty-lines` | `-r` | Removes empty lines from the code. |
| `--author` | `-a` | Writes the author's name as a comment at the top of the bundle. |

Examples:

```
cb bundle -l all
cb bundle -l csharp java -o "C:\my files\bundle.txt" -n -s type -r -a "Nechami Cohen"
```

### `create-rsp`

Asks for the value of each `bundle` option and saves the full command in a response file.

| Option | Alias | Description |
|---|---|---|
| `--file` | `-f` | Response file name or path. Default: `bundle.rsp`. |

```
cb create-rsp -f my.rsp
cb @my.rsp
```

## Supported languages

| Language | Extensions |
|---|---|
| `csharp` | `.cs` |
| `java` | `.java` |
| `python` | `.py` |
| `javascript` | `.js`, `.jsx` |
| `typescript` | `.ts`, `.tsx` |
| `c` | `.c`, `.h` |
| `cpp` | `.cpp`, `.hpp`, `.cc` |
| `sql` | `.sql` |
| `html` | `.html`, `.htm` |
| `css` | `.css` |

`all` includes every language in this table. To support a new language, add one line to the catalog in `CodeLanguages.cs`. Validation, help text and comment syntax update automatically.

## Behavior notes

- **Excluded folders:** `bin`, `obj`, `debug`, `release`, `node_modules`, `.git`, `.vs`, `.vscode`, `.idea`.
- **Comments:** comments are written in each file's own syntax (`//`, `#`, `--`, `<!-- -->`, `/* */`).
- **Safe output:** the bundle is written to a temporary file and replaces the target only on success, so a failure never leaves a partial file. The output file itself is never bundled.
- **Validation:** invalid input (unknown language, missing folder, invalid answers in `create-rsp`) produces a clear message and a non-zero exit code.

## System.CommandLine version

The project uses the stable 2.0 release of System.CommandLine rather than the earlier beta. In 2.0, `SetHandler` was replaced by `SetAction`, and option values are read with `ParseResult.GetValue`.
