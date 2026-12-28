using Launcher.Core;

// revitai: the command an AI coding tool (or a person) runs inside a workspace.
//   revitai status | build [year...] | install [year...] | uninstall [year...]

string command = args.Length > 0 ? args[0].ToLowerInvariant() : "help";
var years = args.Skip(1).Where(a => int.TryParse(a, out _)).Select(int.Parse).ToList();

string? workspace = WorkspaceConfig.FindWorkspace(Directory.GetCurrentDirectory());
if (command == "help" || workspace == null)
{
    Console.WriteLine("revitai status | build [year...] | install [year...] | uninstall [year...]");
    if (workspace == null && command != "help") Console.Error.WriteLine("No " + WorkspaceConfig.FileName + " found here or in a parent folder.");
    return command == "help" ? 0 : 2;
}

WorkspaceConfig config = WorkspaceConfig.Load(workspace);

switch (command)
{
    case "status":
        Console.WriteLine($"Project: {config.ProjectName}  Folder: {workspace}");
        IReadOnlyList<int> sdks = await DotnetSdk.InstalledMajorsAsync();
        Console.WriteLine(".NET SDK majors found: " + (sdks.Count == 0 ? "none" : string.Join(", ", sdks)));
        foreach (ConfigVersion v in config.Versions)
        {
            RevitRelease r = RevitRelease.For(v.Year, v.InstallDir);
            bool api = File.Exists(Path.Combine(v.InstallDir, "RevitAPI.dll"));
            Console.WriteLine($"Revit {v.Year}: {r.TargetFramework}, needs SDK {r.RequiredSdkMajor}+, {(DotnetSdk.Satisfies(sdks, r) ? "SDK ok" : "SDK MISSING")}, {(api ? "RevitAPI.dll found" : "RevitAPI.dll MISSING")}");
        }
        Console.WriteLine("Revit running: " + (Operations.IsRevitRunning() ? "yes (close it before install)" : "no"));
        return 0;

    case "build":
    case "install":
        IReadOnlyList<OperationOutcome> outcomes = await Operations.RunAsync(workspace, config, years, install: command == "install", Console.WriteLine);
        return Report(outcomes, installed: command == "install");

    case "uninstall":
        return Report(Operations.Uninstall(config, years));

    default:
        Console.Error.WriteLine("Unknown command: " + command);
        return 2;
}

static int Report(IReadOnlyList<OperationOutcome> outcomes, bool installed = false)
{
    Console.WriteLine();
    foreach (OperationOutcome o in outcomes)
    {
        Console.WriteLine((o.Success ? "OK    " : "FAILED ") + (o.Year == 0 ? "" : "Revit " + o.Year + ": ") + o.Message);
    }
    if (installed && outcomes.All(o => o.Success)) Console.WriteLine("Next: restart Revit and look on the Add-Ins tab, under External Tools.");
    return outcomes.All(o => o.Success) ? 0 : 1;
}
