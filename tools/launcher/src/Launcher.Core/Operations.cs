using System.Diagnostics;

namespace Launcher.Core;

public sealed record OperationOutcome(int Year, bool Success, string Message);

/// <summary>Build / install / uninstall for a workspace. Shared by the command-line tool and the wizard.</summary>
public static class Operations
{
    static IReadOnlyList<ConfigVersion> Select(WorkspaceConfig config, IReadOnlyCollection<int>? years) =>
        years == null || years.Count == 0 ? config.Versions : config.Versions.Where(v => years.Contains(v.Year)).ToList();

    static IReadOnlyList<AddinCommand> Commands(WorkspaceConfig config) =>
        config.Commands.Select(c => new AddinCommand(c.ClassName, c.Text, c.Description, c.AddInId)).ToList();

    public static bool IsRevitRunning() => Process.GetProcessesByName("Revit").Length > 0;

    static string UserFolder(int year) => AddinFolders.UserFolder(year,
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Directory.Exists);

    public static async Task<IReadOnlyList<OperationOutcome>> RunAsync(string workspace, WorkspaceConfig config,
        IReadOnlyCollection<int>? years, bool install, Action<string> log, CancellationToken ct = default)
    {
        var results = new List<OperationOutcome>();
        IReadOnlyList<ConfigVersion> versions = Select(config, years);
        if (versions.Count == 0) return new[] { new OperationOutcome(0, false, "No matching Revit version in " + WorkspaceConfig.FileName) };

        if (install && IsRevitRunning())
        {
            return new[] { new OperationOutcome(0, false, "Revit is running. Close Revit, then try again (Revit locks add-in files while it runs).") };
        }

        IReadOnlyList<int> sdks = await DotnetSdk.InstalledMajorsAsync();
        foreach (ConfigVersion v in versions)
        {
            RevitRelease release = RevitRelease.For(v.Year, v.InstallDir);
            if (!DotnetSdk.Satisfies(sdks, release))
            {
                results.Add(new OperationOutcome(v.Year, false,
                    $".NET SDK {release.RequiredSdkMajor} or newer is needed for Revit {v.Year}. Install it from https://dotnet.microsoft.com/download"));
                continue;
            }
            if (!File.Exists(Path.Combine(v.InstallDir, "RevitAPI.dll")))
            {
                results.Add(new OperationOutcome(v.Year, false, $"RevitAPI.dll not found in {v.InstallDir}. Was Revit {v.Year} moved or uninstalled?"));
                continue;
            }

            log($"--- Revit {v.Year}: building ---");
            BuildResult build = await BuildRunner.BuildAsync(workspace, config, v, log, ct);
            if (!build.Success)
            {
                string detail = build.ErrorLines.Count > 0 ? string.Join("\n", build.ErrorLines.Take(15)) : "See the build output above.";
                results.Add(new OperationOutcome(v.Year, false, "Build failed:\n" + detail));
                continue;
            }
            if (!install)
            {
                results.Add(new OperationOutcome(v.Year, true, "Built: " + build.OutDir));
                continue;
            }
            try
            {
                InstallResult r = AddinInstaller.Install(config.ProjectName, Commands(config), build.OutDir, UserFolder(v.Year));
                results.Add(new OperationOutcome(v.Year, true, "Installed. Manifest: " + r.ManifestPath));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                results.Add(new OperationOutcome(v.Year, false, "Could not copy files (is Revit still open?): " + ex.Message));
            }
        }
        return results;
    }

    public static IReadOnlyList<OperationOutcome> Uninstall(WorkspaceConfig config, IReadOnlyCollection<int>? years)
    {
        if (IsRevitRunning()) return new[] { new OperationOutcome(0, false, "Revit is running. Close Revit, then try again.") };
        var results = new List<OperationOutcome>();
        foreach (ConfigVersion v in Select(config, years))
        {
            try
            {
                bool removed = AddinInstaller.Uninstall(config.ProjectName, UserFolder(v.Year));
                results.Add(new OperationOutcome(v.Year, true, removed ? "Removed from Revit." : "Was not installed."));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                results.Add(new OperationOutcome(v.Year, false, ex.Message));
            }
        }
        return results;
    }
}
