using System.IO.Compression;
using System.Text;
using Launcher.Core;
using Xunit;

namespace Launcher.Core.Tests;

public class RevitTests
{
    [Theory]
    [InlineData(2021, false, "net48", 8)]
    [InlineData(2024, false, "net48", 8)]
    [InlineData(2025, false, "net8.0-windows", 8)]
    [InlineData(2025, true, "net10.0-windows", 10)]
    [InlineData(2026, false, "net8.0-windows", 8)]
    [InlineData(2026, true, "net10.0-windows", 10)]
    [InlineData(2027, false, "net10.0-windows", 10)]
    [InlineData(2027, true, "net10.0-windows", 10)]
    public void Release_maps_year_and_runtime_to_framework(int year, bool onNet10, string tfm, int sdk)
    {
        RevitRelease r = RevitRelease.For(year, onNet10);
        Assert.Equal(tfm, r.TargetFramework);
        Assert.Equal(sdk, r.RequiredSdkMajor);
    }

    [Theory]
    [InlineData("net10.0", "net10.0-windows")]
    [InlineData("net8.0", "net8.0-windows")]
    [InlineData(null, "net8.0-windows")]   // no runtimeconfig file
    public void Release_reads_the_runtime_of_the_installed_revit(string? runtime, string tfm)
    {
        string dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            if (runtime != null)
            {
                File.WriteAllText(Path.Combine(dir, "RevitAPI.runtimeconfig.json"),
                    "{ \"runtimeOptions\": { \"tfm\": \"" + runtime + "\" } }");
            }
            Assert.Equal(tfm, new InstalledRevit(2026, dir).Release.TargetFramework);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Detect_finds_installs_newest_first_and_ignores_missing()
    {
        string root = Path.Combine("pf");
        var existing = new HashSet<string>
        {
            Path.Combine(root, "Autodesk", "Revit 2024", "Revit.exe"),
            Path.Combine(root, "Autodesk", "Revit 2026", "Revit.exe"),
        };
        var found = RevitDetector.Detect(new[] { root, root }, existing.Contains);
        Assert.Equal(new[] { 2026, 2024 }, found.Select(f => f.Year));
        Assert.True(found.All(f => f.Supported));
    }

    [Fact]
    public void Old_revit_is_found_but_unsupported()
    {
        var found = RevitDetector.Detect(new[] { "pf" }, p => p.Contains("Revit 2019"));
        Assert.Single(found);
        Assert.False(found[0].Supported);
    }

    [Fact]
    public void FromFolder_reads_year_from_name_and_requires_revit_exe()
    {
        string dir = Path.Combine("x", "Revit 2025");
        Assert.Equal(2025, RevitDetector.FromFolder(dir + Path.DirectorySeparatorChar, _ => true)?.Year);
        Assert.Null(RevitDetector.FromFolder(dir, _ => false));
        Assert.Null(RevitDetector.FromFolder(Path.Combine("x", "Elsewhere"), _ => true));
    }
}

public class AddinTests
{
    [Fact]
    public void UserFolder_is_the_plain_year() =>
        Assert.Equal(Path.Combine("ad", "Autodesk", "Revit", "Addins", "2026"), AddinFolders.UserFolder(2026, "ad"));

    [Theory]
    [InlineData("class A : IExternalCommand {}", "class A : IExternalCommand {}")]
    [InlineData("```csharp\nclass A : IExternalCommand {}\n```", "class A : IExternalCommand {}")]
    [InlineData("Here is the code:\r\n```csharp\r\nclass A : IExternalCommand {}\r\n```\r\nBuild it now.", "class A : IExternalCommand {}")]
    [InlineData("```\ndotnet build\n```\n```csharp\nclass A : IExternalCommand {}\n```", "class A : IExternalCommand {}")]
    [InlineData("```csharp\nclass A : IExternalCommand {}", "class A : IExternalCommand {}")]
    public void PastedCode_keeps_only_the_command(string text, string code) => Assert.Equal(code, PastedCode.Extract(text));

    [Fact]
    public void Create_refuses_a_folder_that_holds_another_project()
    {
        string dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var revit = new[] { new InstalledRevit(2026, "none") };
            var template = new Dictionary<string, string> { ["__NAME__.csproj"] = "x" };
            WorkspaceBuilder.Create(dir, "First", revit, template, null);
            Assert.Contains("First", Assert.Throws<ArgumentException>(() => WorkspaceBuilder.Create(dir, "Second", revit, template, null)).Message);
            Assert.False(File.Exists(Path.Combine(dir, "Second.csproj")));
            Assert.Contains(WorkspaceConfig.FileName, WorkspaceBuilder.Create(dir, "First", revit, template, null).Skipped);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void Manifest_contains_command_fields_and_escapes_text()
    {
        var id = Guid.NewGuid();
        string xml = AddinManifest.Build(new[] { new AddinCommand("My.Command", "A & B", "d", id) }, @"C:\a\My.dll", "RAPP", "revitapp.com");
        Assert.Contains("<AddIn Type=\"Command\">", xml);
        Assert.Contains("<Text>A &amp; B</Text>", xml);
        Assert.Contains("<Assembly>C:\\a\\My.dll</Assembly>", xml);
        Assert.Contains("<FullClassName>My.Command</FullClassName>", xml);
        Assert.Contains(id.ToString(), xml);
    }

    [Fact]
    public void Install_copies_files_skips_revit_api_writes_manifest_and_uninstall_removes()
    {
        string tmp = Path.Combine(Path.GetTempPath(), "rai-" + Guid.NewGuid());
        string outDir = Path.Combine(tmp, "out"), user = Path.Combine(tmp, "user");
        Directory.CreateDirectory(outDir);
        File.WriteAllText(Path.Combine(outDir, "Tool.dll"), "x");
        File.WriteAllText(Path.Combine(outDir, "RevitAPI.dll"), "x");
        try
        {
            var cmds = new[] { new AddinCommand("Tool.Command", "Tool", "d", Guid.NewGuid()) };
            InstallResult r = AddinInstaller.Install("Tool", cmds, outDir, user);
            Assert.True(File.Exists(Path.Combine(r.FilesFolder, "Tool.dll")));
            Assert.False(File.Exists(Path.Combine(r.FilesFolder, "RevitAPI.dll")));
            Assert.Contains(Path.Combine(r.FilesFolder, "Tool.dll"), File.ReadAllText(r.ManifestPath));

            Assert.True(AddinInstaller.Uninstall("Tool", user));
            Assert.False(File.Exists(r.ManifestPath));
            Assert.False(Directory.Exists(r.FilesFolder));
            Assert.False(AddinInstaller.Uninstall("Tool", user));
        }
        finally { Directory.Delete(tmp, true); }
    }
}

public class WorkspaceTests
{
    static readonly IReadOnlyDictionary<string, string> Template = new Dictionary<string, string>
    {
        ["AGENTS.md"] = "# {{NAME}}\n{{VERSIONS}}",
        ["__NAME__.csproj"] = "<Project/>",
        ["sub/Command.cs"] = "namespace {{NAME}} {}",
    };

    [Theory]
    [InlineData("MyTool", true)]
    [InlineData("a_1", true)]
    [InlineData("1abc", false)]
    [InlineData("has space", false)]
    [InlineData("", false)]
    [InlineData("中文", false)]
    public void ProjectName_must_be_an_identifier(string name, bool ok) => Assert.Equal(ok, ProjectName.IsValid(name));

    [Fact]
    public void Create_renders_template_writes_config_and_never_overwrites()
    {
        string tmp = Path.Combine(Path.GetTempPath(), "rai-" + Guid.NewGuid());
        try
        {
            var versions = new[] { new InstalledRevit(2026, Path.Combine(tmp, "Revit 2026")) };
            WorkspaceResult r = WorkspaceBuilder.Create(tmp, "MyTool", versions, Template, null);

            Assert.Contains("# MyTool", File.ReadAllText(Path.Combine(tmp, "AGENTS.md")));
            Assert.Contains("Revit 2026", File.ReadAllText(Path.Combine(tmp, "AGENTS.md")));
            Assert.True(File.Exists(Path.Combine(tmp, "MyTool.csproj")));
            Assert.Contains("namespace MyTool", File.ReadAllText(Path.Combine(tmp, "sub", "Command.cs")));

            WorkspaceConfig cfg = WorkspaceConfig.Load(tmp);
            Assert.Equal("MyTool", cfg.ProjectName);
            Assert.Equal(2026, cfg.Versions.Single().Year);
            Assert.Equal("MyTool.Command", cfg.Commands.Single().ClassName);
            Assert.NotEqual(Guid.Empty, cfg.Commands.Single().AddInId);

            File.WriteAllText(Path.Combine(tmp, "AGENTS.md"), "edited");
            Guid id = cfg.Commands.Single().AddInId;
            WorkspaceResult again = WorkspaceBuilder.Create(tmp, "MyTool", versions, Template, null);
            Assert.Equal("edited", File.ReadAllText(Path.Combine(tmp, "AGENTS.md")));
            Assert.Contains("AGENTS.md", again.Skipped);
            Assert.Equal(id, WorkspaceConfig.Load(tmp).Commands.Single().AddInId);

            Assert.Equal(tmp, WorkspaceConfig.FindWorkspace(Path.Combine(tmp, "sub")));
        }
        finally { Directory.Delete(tmp, true); }
    }

    [Fact]
    public void Create_copies_the_command_line_tool_files_but_not_pdbs()
    {
        string tmp = Path.Combine(Path.GetTempPath(), "rai-" + Guid.NewGuid());
        string cli = Path.Combine(tmp, "cli"), ws = Path.Combine(tmp, "ws");
        Directory.CreateDirectory(cli);
        foreach (string n in new[] { "revitai.exe", "revitai.dll", "revitai.runtimeconfig.json", "revitai.pdb", "Launcher.Core.dll", "RevitAiLauncher.exe" })
            File.WriteAllText(Path.Combine(cli, n), "x");
        try
        {
            WorkspaceBuilder.Create(ws, "MyTool", new[] { new InstalledRevit(2026, "x") }, Template, cli);
            string dest = Path.Combine(ws, ".revitai");
            Assert.True(File.Exists(Path.Combine(dest, "revitai.exe")));
            Assert.True(File.Exists(Path.Combine(dest, "revitai.dll")));
            Assert.True(File.Exists(Path.Combine(dest, "Launcher.Core.dll")));
            Assert.True(File.Exists(Path.Combine(dest, "revitai.cmd")));
            Assert.False(File.Exists(Path.Combine(dest, "revitai.pdb")));
            Assert.False(File.Exists(Path.Combine(dest, "RevitAiLauncher.exe")));
        }
        finally { Directory.Delete(tmp, true); }
    }

    [Fact]
    public void Create_rejects_bad_name_and_empty_versions()
    {
        string tmp = Path.Combine(Path.GetTempPath(), "rai-" + Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => WorkspaceBuilder.Create(tmp, "bad name", new[] { new InstalledRevit(2026, "x") }, Template, null));
        Assert.Throws<ArgumentException>(() => WorkspaceBuilder.Create(tmp, "Ok", Array.Empty<InstalledRevit>(), Template, null));
    }
}

public class TemplateTests
{
    [Fact]
    public void ReadFromZip_extracts_only_the_template_folder_without_the_repo_prefix()
    {
        var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Add(string name, string body) { using var w = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false)); w.Write(body); }
            Add("revitapisamples-main/ai/workspace-template/AGENTS.md", "rules");
            Add("revitapisamples-main/ai/workspace-template/.cursor/rules/revit.mdc", "cursor");
            Add("revitapisamples-main/README.md", "nope");
            Add("revitapisamples-main/ai/skills/README.md", "nope");
        }
        ms.Position = 0;
        Dictionary<string, string> files = TemplateSource.ReadFromZip(ms);
        Assert.Equal(2, files.Count);
        Assert.Equal("rules", files["AGENTS.md"]);
        Assert.Equal("cursor", files[".cursor/rules/revit.mdc"]);
    }

    [Fact]
    public void Embedded_template_has_the_expected_files()
    {
        Dictionary<string, string> files = TemplateSource.ReadEmbedded();
        foreach (string key in new[] { "AGENTS.md", "CLAUDE.md", "GEMINI.md", "FIRST-PROMPT.md", "__NAME__.csproj", "Command.cs", ".github/copilot-instructions.md", ".cursor/rules/revit.mdc" })
        {
            Assert.True(files.ContainsKey(key), "missing " + key);
        }
    }

    [Fact]
    public async Task LoadAsync_falls_back_to_embedded_when_the_download_fails()
    {
        var log = new List<string>();
        TemplateLoad load = await TemplateSource.LoadAsync("http://127.0.0.1:1/none.zip", log.Add);
        Assert.Contains("built into", load.Origin);
        Assert.True(load.Files.ContainsKey("AGENTS.md"));
    }
}

public class BuildTests
{
    [Fact]
    public void ParseMajors_reads_dotnet_list_sdks()
    {
        const string output = "8.0.406 [C:\\Program Files\\dotnet\\sdk]\r\n10.0.100 [C:\\Program Files\\dotnet\\sdk]\r\n";
        Assert.Equal(new[] { 8, 10 }, DotnetSdk.ParseMajors(output));
        Assert.True(DotnetSdk.Satisfies(new[] { 8 }, RevitRelease.For(2026, onNet10: false)));
        Assert.False(DotnetSdk.Satisfies(new[] { 8 }, RevitRelease.For(2026, onNet10: true)));
        Assert.False(DotnetSdk.Satisfies(new[] { 8 }, RevitRelease.For(2027, onNet10: true)));
    }

    [Fact]
    public void Arguments_pass_the_install_dir_without_a_trailing_separator()
    {
        var args = BuildRunner.Arguments("p.csproj", 2026, @"C:\Program Files\Autodesk\Revit 2026\", "out");
        Assert.Contains(@"-p:RevitInstallDir=C:\Program Files\Autodesk\Revit 2026", args);
        Assert.Contains("-p:RevitYear=2026", args);
    }
}
