using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Launcher.Core;

public static class DotnetSdk
{
    /// <summary>Parses the output of "dotnet --list-sdks" into major versions.</summary>
    public static IReadOnlyList<int> ParseMajors(string listSdksOutput) =>
        Regex.Matches(listSdksOutput, @"^\s*(\d+)\.\d+\.\d+", RegexOptions.Multiline)
            .Select(m => int.Parse(m.Groups[1].Value)).Distinct().OrderBy(x => x).ToList();

    public static async Task<IReadOnlyList<int>> InstalledMajorsAsync()
    {
        try
        {
            var psi = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
            psi.ArgumentList.Add("--list-sdks");
            using Process p = Process.Start(psi)!;
            string output = await p.StandardOutput.ReadToEndAsync();
            await p.WaitForExitAsync();
            return ParseMajors(output);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return Array.Empty<int>(); // dotnet not on PATH
        }
    }

    public static bool Satisfies(IReadOnlyList<int> installedMajors, RevitRelease release) =>
        installedMajors.Any(m => m >= release.RequiredSdkMajor);
}

public sealed record BuildResult(bool Success, string OutDir, IReadOnlyList<string> ErrorLines);

public static class BuildRunner
{
    public static string OutDir(string workspace, int year) => Path.Combine(workspace, "out", year.ToString());

    /// <summary>Arguments for "dotnet build". Uses an argument list so a Windows path never needs shell quoting.</summary>
    public static IReadOnlyList<string> Arguments(string projectFile, int year, string revitInstallDir, string outDir) => new[]
    {
        "build", projectFile, "-c", "Release", "-nologo", "-v:minimal",
        "-p:RevitYear=" + year, "-p:RevitInstallDir=" + revitInstallDir.TrimEnd('\\', '/'), "-o", outDir,
    };

    public static async Task<BuildResult> BuildAsync(string workspace, WorkspaceConfig config, ConfigVersion version, Action<string> log, CancellationToken ct = default)
    {
        string project = Path.Combine(workspace, config.ProjectName + ".csproj");
        string outDir = OutDir(workspace, version.Year);
        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workspace, RedirectStandardOutput = true, RedirectStandardError = true,
            UseShellExecute = false, CreateNoWindow = true,
        };
        foreach (string a in Arguments(project, version.Year, version.InstallDir, outDir)) psi.ArgumentList.Add(a);

        var errors = new List<string>();
        void OnLine(string? line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            log(line);
            if (line.Contains(" error ", StringComparison.OrdinalIgnoreCase)) errors.Add(line.Trim());
        }

        using var p = new Process { StartInfo = psi };
        p.OutputDataReceived += (_, e) => OnLine(e.Data);
        p.ErrorDataReceived += (_, e) => OnLine(e.Data);
        try { p.Start(); }
        catch (System.ComponentModel.Win32Exception)
        {
            return new BuildResult(false, outDir, new[] { "The .NET SDK was not found. Install it from https://dotnet.microsoft.com/download" });
        }
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        await p.WaitForExitAsync(ct);
        return new BuildResult(p.ExitCode == 0, outDir, errors.Distinct().ToList());
    }
}
