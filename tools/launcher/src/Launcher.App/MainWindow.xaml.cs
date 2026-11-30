using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Launcher.Core;
using Microsoft.Win32;

namespace Launcher.App;

public sealed class VersionItem
{
    public VersionItem(InstalledRevit revit) { Revit = revit; }
    public InstalledRevit Revit { get; }
    public bool IsChecked { get; set; }
    public bool Supported => Revit.Supported;
    public string Label => Revit.Supported ? Revit.Label : Revit.Label + " (older than 2021, not supported)";
}

public sealed record ToolInfo(string Name, string Tip, string? Url);

public partial class MainWindow : Window
{
    static readonly ToolInfo[] Tools =
    {
        new("Claude (desktop app or Claude Code)", "Open this project folder in Claude, then paste your first message. Claude can run the build and install for you.", "https://claude.ai/download"),
        new("Cursor", "Open this project folder in Cursor, open the AI chat in agent mode, and paste your first message.", "https://cursor.com"),
        new("Visual Studio Code with GitHub Copilot", "Open this folder in VS Code, switch Copilot chat to agent mode, and paste your first message.", "https://code.visualstudio.com"),
        new("OpenAI Codex", "Open a terminal in this project folder, start Codex, and paste your first message.", null),
        new("Gemini CLI", "Open a terminal in this project folder, start Gemini CLI, and paste your first message.", null),
        new("A chat website (ChatGPT, DeepSeek, Gemini, ...) or another tool", "Chat websites cannot see your files or run anything. Paste your first message, then copy the code the AI gives you and click \"Use code from clipboard\", then \"Build and install in Revit\" on the last page.", null),
    };

    readonly List<VersionItem> _versions = new();
    readonly CancellationTokenSource _cts = new();
    FrameworkElement[] _steps = Array.Empty<FrameworkElement>();
    int _step;
    string _workspace = "";
    string _projectName = "";
    ToolInfo? _tool;

    public MainWindow()
    {
        InitializeComponent();
        _steps = new FrameworkElement[] { StepVersions, StepTool, StepFolder, StepWork, StepDone };
        foreach (InstalledRevit r in RevitDetector.DetectOnThisMachine()) _versions.Add(new VersionItem(r));
        VersionItem? newest = _versions.FirstOrDefault(v => v.Supported);
        if (newest != null) newest.IsChecked = true;
        RefreshVersions();

        ToolList.ItemsSource = Tools;
        ToolList.SelectedIndex = 0;
        FolderBox.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "RevitAI", "MyRevitTool");
        Closed += (_, _) => _cts.Cancel();
        ShowStep(0);
    }

    void RefreshVersions()
    {
        VersionList.ItemsSource = null;
        VersionList.ItemsSource = _versions;
        VersionNote.Text = _versions.Count == 0
            ? "No Revit was found in the usual place. If Revit is installed somewhere else, click the button below and pick its folder (for example C:\\Program Files\\Autodesk\\Revit 2026)."
            : "";
    }

    void ShowStep(int step)
    {
        _step = step;
        for (int i = 0; i < _steps.Length; i++) _steps[i].Visibility = i == step ? Visibility.Visible : Visibility.Collapsed;
        BackButton.IsEnabled = step is > 0 and < 3;
        NextButton.IsEnabled = step < 3;
        NextButton.Content = step == 2 ? "Create project" : "Next";
        NextButton.Visibility = step == 4 ? Visibility.Collapsed : Visibility.Visible;
        BackButton.Visibility = step == 4 ? Visibility.Collapsed : Visibility.Visible;
    }

    void BrowseRevit_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Pick the Revit folder (it contains Revit.exe)" };
        if (dialog.ShowDialog() != true) return;
        InstalledRevit? r = RevitDetector.FromFolder(dialog.FolderName, File.Exists);
        if (r == null)
        {
            MessageBox.Show(this, "That folder does not contain Revit.exe, or its name is not like \"Revit 2026\".", "Revit AI Launcher");
            return;
        }
        if (_versions.All(v => v.Revit.Year != r.Year)) _versions.Insert(0, new VersionItem(r) { IsChecked = r.Supported });
        RefreshVersions();
    }

    void ToolList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _tool = ToolList.SelectedItem as ToolInfo;
        ToolTipText.Text = _tool?.Tip ?? "";
        ToolLink.Visibility = _tool?.Url != null ? Visibility.Visible : Visibility.Collapsed;
    }

    void ToolLink_Click(object sender, RoutedEventArgs e)
    {
        if (_tool?.Url != null) Process.Start(new ProcessStartInfo(_tool.Url) { UseShellExecute = true });
    }

    void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Pick or create the project folder" };
        if (dialog.ShowDialog() == true) FolderBox.Text = dialog.FolderName;
    }

    void Back_Click(object sender, RoutedEventArgs e) => ShowStep(_step - 1);

    async void Next_Click(object sender, RoutedEventArgs e)
    {
        switch (_step)
        {
            case 0:
                if (!_versions.Any(v => v.IsChecked && v.Supported))
                {
                    VersionNote.Text = "Tick at least one Revit version.";
                    return;
                }
                ShowStep(1);
                break;
            case 1:
                ShowStep(2);
                break;
            case 2:
                FolderNote.Text = "";
                if (!ProjectName.IsValid(NameBox.Text))
                {
                    FolderNote.Text = "The name must start with a letter and use only letters, digits and _ (up to 40 characters).";
                    return;
                }
                if (string.IsNullOrWhiteSpace(FolderBox.Text))
                {
                    FolderNote.Text = "Pick a folder.";
                    return;
                }
                ShowStep(3);
                await SetUpAsync();
                break;
        }
    }

    void AppendLog(TextBox box, string line)
    {
        Dispatcher.Invoke(() => { box.AppendText(line + Environment.NewLine); box.ScrollToEnd(); });
    }

    async Task SetUpAsync()
    {
        _projectName = NameBox.Text.Trim();
        _workspace = FolderBox.Text.Trim();
        void Log(string s) => AppendLog(LogBox, s);
        try
        {
            List<InstalledRevit> chosen = _versions.Where(v => v.IsChecked && v.Supported).Select(v => v.Revit).ToList();
            TemplateLoad template = await TemplateSource.LoadAsync(TemplateSource.DefaultZipUrl, Log, _cts.Token);
            Log("Using AI instructions: " + template.Origin);

            string cliDir = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
            if (!File.Exists(Path.Combine(cliDir, "revitai.exe"))) Log("Note: revitai.exe was not found next to this program, so AI tools cannot run the build for you. Use the buttons on the last page instead.");

            WorkspaceResult result = WorkspaceBuilder.Create(_workspace, _projectName, chosen, template.Files, cliDir);
            Log($"Created {result.Written.Count} item(s) in {result.Folder}");
            foreach (string s in result.Skipped) Log("Kept your existing: " + s);

            IReadOnlyList<int> sdks = await DotnetSdk.InstalledMajorsAsync();
            var missing = chosen.Where(c => !DotnetSdk.Satisfies(sdks, c.Release)).ToList();
            string sdkNote = missing.Count == 0 ? "" :
                $"\n\nYou still need the .NET SDK {missing.Max(m => m.Release.RequiredSdkMajor)} (free) to build for Revit {string.Join(", ", missing.Select(m => m.Year))}: https://dotnet.microsoft.com/download";
            DoneText.Text = "Your project is ready in " + _workspace + "." + sdkNote +
                "\n\nThe project was not run in Revit by this launcher. Try new add-ins on a copy of your model.";
            ShowStep(4);
        }
        catch (Exception ex)
        {
            Log("Something went wrong: " + ex.Message);
            BackButton.IsEnabled = true;
        }
    }

    void OpenFolder_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(_workspace) { UseShellExecute = true });

    void CopyPrompt_Click(object sender, RoutedEventArgs e)
    {
        string file = Path.Combine(_workspace, "FIRST-PROMPT.md");
        if (!File.Exists(file)) { MessageBox.Show(this, "FIRST-PROMPT.md was not found in the project folder.", "Revit AI Launcher"); return; }
        string text = File.ReadAllText(file);
        string rules = Path.Combine(_workspace, "AGENTS.md");
        if (_tool == Tools[^1] && File.Exists(rules))
        {
            // A chat website cannot read the project folder, so send the rules along with the request.
            text += "\nThe code must be a single file, Command.cs, with namespace " + _projectName + " and a class named Command. Follow these project rules:\n\n" + File.ReadAllText(rules);
        }
        Clipboard.SetText(text);
        AppendLog(ActionLog, "Copied. Paste it into your AI tool.");
    }

    async void Install_Click(object sender, RoutedEventArgs e)
    {
        InstallButton.IsEnabled = false;
        try
        {
            WorkspaceConfig config = WorkspaceConfig.Load(_workspace);
            IReadOnlyList<OperationOutcome> outcomes = await Operations.RunAsync(_workspace, config, null, install: true, s => AppendLog(ActionLog, s), _cts.Token);
            foreach (OperationOutcome o in outcomes)
                AppendLog(ActionLog, (o.Success ? "OK: " : "FAILED: ") + (o.Year == 0 ? "" : "Revit " + o.Year + ": ") + o.Message);
            if (outcomes.All(o => o.Success)) AppendLog(ActionLog, "Restart Revit, then look on the Add-Ins tab under External Tools.");
        }
        catch (Exception ex) { AppendLog(ActionLog, "FAILED: " + ex.Message); }
        finally { InstallButton.IsEnabled = true; }
    }

    void Uninstall_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            foreach (OperationOutcome o in Operations.Uninstall(WorkspaceConfig.Load(_workspace), null))
                AppendLog(ActionLog, (o.Success ? "OK: " : "FAILED: ") + (o.Year == 0 ? "" : "Revit " + o.Year + ": ") + o.Message);
        }
        catch (Exception ex) { AppendLog(ActionLog, "FAILED: " + ex.Message); }
    }

    void PasteCode_Click(object sender, RoutedEventArgs e)
    {
        string text = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : "";
        // Chat tools wrap code in ``` fences; keep only what is inside.
        string[] lines = text.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        if (lines.Length > 1 && lines[0].StartsWith("```")) lines = lines.Skip(1).ToArray();
        if (lines.Length > 0 && lines[^1].StartsWith("```")) lines = lines.Take(lines.Length - 1).ToArray();
        string code = string.Join(Environment.NewLine, lines);
        if (!code.Contains("IExternalCommand"))
        {
            MessageBox.Show(this, "The clipboard does not look like a Revit command (no IExternalCommand). Copy the whole code block from the AI first.", "Revit AI Launcher");
            return;
        }
        if (!code.Contains("namespace " + _projectName) || !System.Text.RegularExpressions.Regex.IsMatch(code, @"class\s+Command\b"))
        {
            MessageBox.Show(this, "The code must use namespace " + _projectName + " and a class named Command. Ask the AI to fix that and copy it again.", "Revit AI Launcher");
            return;
        }
        string target = Path.Combine(_workspace, "Command.cs");
        if (File.Exists(target)) File.Copy(target, target + ".bak", overwrite: true);
        File.WriteAllText(target, code);
        AppendLog(ActionLog, "Command.cs replaced (previous version kept as Command.cs.bak). Now click \"Build and install in Revit\".");
    }
}
