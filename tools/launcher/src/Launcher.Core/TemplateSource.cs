using System.IO.Compression;
using System.Reflection;

namespace Launcher.Core;

public sealed record TemplateLoad(IReadOnlyDictionary<string, string> Files, string Origin);

public static class TemplateSource
{
    public const string DefaultZipUrl = "https://github.com/songjiahong/revitapisamples/archive/refs/heads/main.zip";
    const string Prefix = "ai/workspace-template/";

    /// <summary>Reads ai/workspace-template/ out of a GitHub-style source zip (one top-level folder).</summary>
    public static Dictionary<string, string> ReadFromZip(Stream zip)
    {
        var files = new Dictionary<string, string>();
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            if (entry.Name.Length == 0) continue; // directory
            int slash = entry.FullName.IndexOf('/');
            if (slash < 0) continue;
            string inner = entry.FullName[(slash + 1)..];
            if (!inner.StartsWith(Prefix, StringComparison.Ordinal)) continue;
            using var reader = new StreamReader(entry.Open());
            files[inner[Prefix.Length..]] = reader.ReadToEnd();
        }
        return files;
    }

    public static Dictionary<string, string> ReadEmbedded()
    {
        var files = new Dictionary<string, string>();
        Assembly asm = typeof(TemplateSource).Assembly;
        foreach (string name in asm.GetManifestResourceNames())
        {
            if (!name.StartsWith("template/", StringComparison.Ordinal)) continue;
            using var reader = new StreamReader(asm.GetManifestResourceStream(name)!);
            files[name["template/".Length..].Replace('\\', '/')] = reader.ReadToEnd();
        }
        return files;
    }

    /// <summary>Downloads the latest template from GitHub; falls back to the copy built into this program.</summary>
    public static async Task<TemplateLoad> LoadAsync(string zipUrl, Action<string> log, CancellationToken ct = default)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("revit-ai-launcher");
            log("Downloading the latest AI instructions from GitHub...");
            byte[] data = await http.GetByteArrayAsync(zipUrl, ct);
            Dictionary<string, string> files = ReadFromZip(new MemoryStream(data));
            if (files.Count > 0 && files.ContainsKey("AGENTS.md"))
            {
                return new TemplateLoad(files, "GitHub (latest)");
            }
            log("The download did not contain the template; using the built-in copy.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidDataException)
        {
            log("Could not download (" + ex.Message + "); using the built-in copy.");
        }
        return new TemplateLoad(ReadEmbedded(), "built into this program");
    }
}
