using System.Text.RegularExpressions;

namespace Launcher.Core;

/// <summary>Build settings for one installed Revit (see docs/version-matrix.md). The workspace template's csproj applies the same rule.</summary>
public sealed record RevitRelease(int Year, string TargetFramework, int RequiredSdkMajor)
{
    public const int MinYear = 2021;

    public static bool IsSupported(int year) => year >= MinYear;

    /// <summary>
    /// Revit 2025 and 2026 started on .NET 8 and moved to .NET 10 with the 2025.5 and 2026.5 updates, so for those
    /// two the year alone does not decide: <paramref name="onNet10"/> says what the installed Revit runs on.
    /// </summary>
    public static RevitRelease For(int year, bool onNet10) => year switch
    {
        <= 2024 => new RevitRelease(year, "net48", 8),
        <= 2026 when !onNet10 => new RevitRelease(year, "net8.0-windows", 8),
        _ => new RevitRelease(year, "net10.0-windows", 10),
    };

    public static RevitRelease For(int year, string installDir) => For(year, RunsOnNet10(installDir));

    /// <summary>Reads RevitAPI.runtimeconfig.json, which Revit 2025 and later have next to RevitAPI.dll. False when it is missing.</summary>
    public static bool RunsOnNet10(string installDir)
    {
        string file = Path.Combine(installDir, "RevitAPI.runtimeconfig.json");
        return File.Exists(file) && File.ReadAllText(file).Contains("net10.0", StringComparison.Ordinal);
    }
}

/// <summary>A Revit installation found on this machine. <see cref="InstallDir"/> has no trailing separator.</summary>
public sealed record InstalledRevit(int Year, string InstallDir)
{
    public RevitRelease Release => RevitRelease.For(Year, InstallDir);
    public bool Supported => RevitRelease.IsSupported(Year);
    public string Label => $"Revit {Year}";
}

public static class RevitDetector
{
    /// <summary>Looks for Revit.exe in each root\Autodesk\Revit YYYY folder. Pure: the file check is injected.</summary>
    public static IReadOnlyList<InstalledRevit> Detect(IEnumerable<string> programFilesRoots, Func<string, bool> fileExists)
    {
        var found = new Dictionary<int, InstalledRevit>();
        foreach (string root in programFilesRoots)
        {
            for (int year = 2015; year <= 2035; year++)
            {
                string dir = Path.Combine(root, "Autodesk", "Revit " + year);
                if (!found.ContainsKey(year) && fileExists(Path.Combine(dir, "Revit.exe")))
                {
                    found[year] = new InstalledRevit(year, dir);
                }
            }
        }
        return found.Values.OrderByDescending(r => r.Year).ToList();
    }

    public static IReadOnlyList<InstalledRevit> DetectOnThisMachine()
    {
        var roots = new List<string>();
        void Add(string? p) { if (!string.IsNullOrEmpty(p) && !roots.Contains(p)) roots.Add(p); }
        Add(Environment.GetEnvironmentVariable("ProgramFiles"));
        Add(Environment.GetEnvironmentVariable("ProgramFiles(x86)"));
        foreach (DriveInfo d in DriveInfo.GetDrives())
        {
            if (d.DriveType == DriveType.Fixed) Add(Path.Combine(d.Name, "Program Files"));
        }
        return Detect(roots, File.Exists);
    }

    /// <summary>For a folder the user picked by hand. The year is read from a folder name like "Revit 2026".</summary>
    public static InstalledRevit? FromFolder(string folder, Func<string, bool> fileExists)
    {
        string trimmed = folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        Match m = Regex.Match(Path.GetFileName(trimmed), @"Revit\s+(\d{4})");
        if (!m.Success || !fileExists(Path.Combine(trimmed, "Revit.exe"))) return null;
        return new InstalledRevit(int.Parse(m.Groups[1].Value), trimmed);
    }
}
