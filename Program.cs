using System.CommandLine;
using Cb;

var bundle = new BundleCommand();

var root = new RootCommand("Packs source code files into a single bundle file.");
root.Subcommands.Add(bundle);
root.Subcommands.Add(new CreateRspCommand(bundle));

return root.Parse(args).Invoke();
