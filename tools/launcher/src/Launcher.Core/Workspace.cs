using System.Text.Json;
using System.Text.RegularExpressions;

namespace Launcher.Core;

public sealed class ConfigVersion
{
    public int Year { get; set; }
    public string InstallDir { get; set; } = "";
}

public sealed class ConfigCommand
{
    public string ClassName { get; set; } = "";
    public string Text { get; set; } = "";
    public string Description { get; set; } = "";
    public Guid AddInId { get; set; }
}

/// <summary>revitai.json in the workspace root. The AI may edit Commands to expose more buttons.</summary>
public sealed class WorkspaceConfig
{
    public const string FileName = "revitai.json";

    public string ProjectName { get; set; } = "";
    public List<ConfigVersion> Versions { get; set; } = new();
    public List<ConfigCommand> Commands { get; set; } = new();

    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public void Save(string workspaceDir) =>
        File.WriteAllText(Path.Combine(workspaceDir, FileName), JsonSerializer.Serialize(this, Options));

    public static WorkspaceConfig Load(string workspaceDir) =>
        JsonSerializer.Deserialize<WorkspaceConfig>(File.ReadAllText(Path.Combine(workspaceDir, FileName)), Options)
        ?? throw new InvalidDataException(FileName + " is empty.");

    /// <summary>Walks up from <paramref name="start"/> to find the folder that holds revitai.json.</summary>
    public static string? FindWorkspace(string start)
    {
        for (DirectoryInfo? d = new(start); d != null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, FileName))) return d.FullName;
        }
        return null;
    }
}

public static class ProjectName
{
    /// <summary>The name becomes a C# namespace and a file name, so it must be a plain identifier.</summary>
    public static bool IsValid(string? name) => name != null && Regex.IsMatch(name, @"^[A-Za-z][A-Za-z0-9_]{0,39}$");
}

public static class PastedCode
{
    /// <summary>The code from a chat answer: the first ``` block that holds a command, or the whole text when there are no fences.</summary>
    public static string Extract(string text)
    {
        var blocks = new List<string>();
        List<string>? block = null;
        foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                if (block != null) { blocks.Add(string.Join(Environment.NewLine, block)); block = null; }
                else block = new List<string>();
            }
            else block?.Add(line);
        }
        if (block != null) blocks.Add(string.Join(Environment.NewLine, block)); // copied without the closing fence
        return blocks.FirstOrDefault(b => b.Contains("IExternalCommand")) ?? blocks.FirstOrDefault() ?? text.Trim();
    }
}

public sealed record WorkspaceResult(string Folder, IReadOnlyList<string> Written, IReadOnlyList<string> Skipped);

public static class WorkspaceBuilder
{
    /// <summary>
    /// Writes the template into <paramref name="folder"/>. Existing files are never overwritten.
    /// Template keys are relative paths with '/' separators; "__NAME__" in a path and "{{NAME}}" in content are replaced.
    /// </summary>
    public static WorkspaceResult Create(string folder, string projectName, IReadOnlyList<InstalledRevit> versions,
        IReadOnlyDictionary<string, string> template, string? cliDirectory)
    {
        if (!ProjectName.IsValid(projectName)) throw new ArgumentException("Project name must start with a letter and use only letters, digits and _.");
        if (versions.Count == 0) throw new ArgumentException("Pick at least one Revit version.");

        if (File.Exists(Path.Combine(folder, WorkspaceConfig.FileName)) && WorkspaceConfig.Load(folder).ProjectName is var existing && existing != projectName)
            throw new ArgumentException($"This folder already holds the project {existing}. Use that name, or pick another folder.");

        Directory.CreateDirectory(folder);
        var written = new List<string>();
        var skipped = new List<string>();

        string versionLines = string.Join("\n", versions.Select(v =>
            $"- {v.Label}: `{v.Release.TargetFramework}`, installed at `{v.InstallDir}`"));

        foreach (var (rel, content) in template)
        {
            string target = Path.Combine(folder, rel.Replace("__NAME__", projectName).Replace('/', Path.DirectorySeparatorChar));
            string text = content.Replace("{{NAME}}", projectName).Replace("{{VERSIONS}}", versionLines);
            WriteIfNew(target, text, folder, written, skipped);
        }

        var config = new WorkspaceConfig
        {
            ProjectName = projectName,
            Versions = versions.Select(v => new ConfigVersion { Year = v.Year, InstallDir = v.InstallDir }).ToList(),
            Commands = new List<ConfigCommand>
            {
                new() { ClassName = projectName + ".Command", Text = projectName, Description = projectName + " (built with AI)", AddInId = Guid.NewGuid() },
            },
        };
        if (File.Exists(Path.Combine(folder, WorkspaceConfig.FileName)))
        {
            skipped.Add(WorkspaceConfig.FileName);
        }
        else
        {
            config.Save(folder);
            written.Add(WorkspaceConfig.FileName);
        }

        if (cliDirectory != null && File.Exists(Path.Combine(cliDirectory, "revitai.exe")))
        {
            string dir = Path.Combine(folder, ".revitai");
            Directory.CreateDirectory(dir);
            // revitai is framework-dependent: it needs its dll, deps/runtimeconfig files and Launcher.Core.dll beside it.
            foreach (string file in Directory.GetFiles(cliDirectory))
            {
                string name = Path.GetFileName(file);
                bool wanted = name.Equals("Launcher.Core.dll", StringComparison.OrdinalIgnoreCase)
                    || (name.StartsWith("revitai.", StringComparison.OrdinalIgnoreCase) && !name.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase));
                if (wanted) File.Copy(file, Path.Combine(dir, name), overwrite: true);
            }
            File.WriteAllText(Path.Combine(dir, "revitai.cmd"), "@echo off\r\n\"%~dp0revitai.exe\" %*\r\n");
            written.Add(".revitai");
        }
        return new WorkspaceResult(folder, written, skipped);
    }

    static void WriteIfNew(string target, string text, string root, List<string> written, List<string> skipped)
    {
        string rel = Path.GetRelativePath(root, target);
        if (File.Exists(target)) { skipped.Add(rel); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, text);
        written.Add(rel);
    }
}
