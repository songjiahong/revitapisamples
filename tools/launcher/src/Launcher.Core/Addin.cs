using System.Xml.Linq;

namespace Launcher.Core;

/// <summary>One external command the add-in exposes in Revit.</summary>
public sealed record AddinCommand(string ClassName, string Text, string Description, Guid AddInId);

public static class AddinFolders
{
    /// <summary>
    /// Per-user Addins folder for one Revit year. Autodesk's pages spell the year folder both "2026" and "Revit 2026"
    /// (UNVERIFIED which one Revit reads), so an existing folder wins; otherwise the plain year is created.
    /// </summary>
    public static string UserFolder(int year, string appData, Func<string, bool> directoryExists)
    {
        string baseDir = Path.Combine(appData, "Autodesk", "Revit", "Addins");
        foreach (string name in new[] { year.ToString(), "Revit " + year })
        {
            string candidate = Path.Combine(baseDir, name);
            if (directoryExists(candidate)) return candidate;
        }
        return Path.Combine(baseDir, year.ToString());
    }
}

public static class AddinManifest
{
    public static string Build(IEnumerable<AddinCommand> commands, string assemblyPath, string vendorId, string vendorDescription)
    {
        var root = new XElement("RevitAddIns");
        foreach (AddinCommand c in commands)
        {
            root.Add(new XElement("AddIn", new XAttribute("Type", "Command"),
                new XElement("Text", c.Text),
                new XElement("Description", c.Description),
                new XElement("Assembly", assemblyPath),
                new XElement("AddInId", c.AddInId.ToString()),
                new XElement("FullClassName", c.ClassName),
                new XElement("VendorId", vendorId),
                new XElement("VendorDescription", vendorDescription)));
        }
        return new XDocument(new XDeclaration("1.0", "utf-8", null), root).ToString();
    }
}

public sealed record InstallResult(string ManifestPath, string FilesFolder);

public static class AddinInstaller
{
    /// <summary>Copies the build output to userFolder\projectName and writes userFolder\projectName.addin.</summary>
    public static InstallResult Install(string projectName, IReadOnlyList<AddinCommand> commands, string outDir, string userFolder)
    {
        string filesFolder = Path.Combine(userFolder, projectName);
        Directory.CreateDirectory(filesFolder);
        foreach (string file in Directory.GetFiles(outDir, "*", SearchOption.AllDirectories))
        {
            string name = Path.GetFileName(file);
            // Revit supplies its own API assemblies; never copy them next to the add-in.
            if (name.StartsWith("RevitAPI", StringComparison.OrdinalIgnoreCase) || name.StartsWith("AdWindows", StringComparison.OrdinalIgnoreCase)) continue;
            string target = Path.Combine(filesFolder, Path.GetRelativePath(outDir, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
        string manifestPath = Path.Combine(userFolder, projectName + ".addin");
        File.WriteAllText(manifestPath, AddinManifest.Build(commands, Path.Combine(filesFolder, projectName + ".dll"), "RAPP", "revitapp.com"));
        return new InstallResult(manifestPath, filesFolder);
    }

    public static bool Uninstall(string projectName, string userFolder)
    {
        bool removed = false;
        string manifest = Path.Combine(userFolder, projectName + ".addin");
        if (File.Exists(manifest)) { File.Delete(manifest); removed = true; }
        string files = Path.Combine(userFolder, projectName);
        if (Directory.Exists(files)) { Directory.Delete(files, recursive: true); removed = true; }
        return removed;
    }
}
