# Revit AI Launcher

A small Windows program that gets a Revit user (no programming needed) from "I want a Revit add-in" to "my AI tool is
working in the right folder, and the add-in is installed in Revit".

**Status: draft. Compiled and unit-tested on a Mac (Core logic only). The wizard has never been started, and nothing here
has been run against a real Revit.** Verify on Windows with the checklist below before telling anyone it works.

## What it does

1. Finds installed Revit versions (looks for `Revit.exe` under `Program Files\Autodesk\Revit 20XX`; a button lets the user pick another folder).
2. The user ticks the versions to target (2021 and later) and picks an AI tool. **Any tool works**: the project holds
   `AGENTS.md` plus thin pointers for Claude (`CLAUDE.md`), Cursor, Copilot and Gemini. For chat-only websites it offers
   "Use code from clipboard".
3. Downloads `ai/workspace-template/` from this repository (falls back to the copy built into the program when offline)
   and creates the project folder: instructions for the AI, a starter read-only command, `revitai.json`, and `.revitai\revitai.cmd`.
4. Afterwards the AI (or the wizard's buttons) runs `build`, `install`, `uninstall`: build with `dotnet` against the
   user's own Revit DLLs, copy to `%APPDATA%\Autodesk\Revit\Addins\<year>\<name>\`, write `<name>.addin`.

No Autodesk file is bundled or downloaded. No AI account or key is asked for or stored.

## Layout

| Path | What |
|---|---|
| `src/Launcher.Core` | Detection, manifest, install, workspace creation, template download, build runner (plain .NET 8, tested) |
| `src/Launcher.Cli` | `revitai.exe`: `status`, `build [year]`, `install [year]`, `uninstall [year]` |
| `src/Launcher.App` | WPF wizard `RevitAiLauncher.exe` (Windows only) |
| `tests/Launcher.Core.Tests` | xunit tests; run anywhere: `dotnet test tests/Launcher.Core.Tests` |
| `../../ai/workspace-template` | What gets written into the user's project |

## Build the release (from `tools/launcher`)

```bash
dotnet publish src/Launcher.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o dist
dotnet publish src/Launcher.Cli -c Release -r win-x64 --self-contained false -o dist
```

Ship the `dist` folder as a zip: `RevitAiLauncher.exe` (self-contained, about 68 MB) and the small `revitai.*` files next to it.
`revitai` needs a .NET runtime, which a user who builds add-ins has anyway (`RollForward=Major` lets it run on a newer one).
Windows SmartScreen will warn about an unsigned exe; sign it before wide distribution.

## Verify on Windows (nothing below is confirmed yet)

- [ ] Wizard starts; installed Revit versions are listed; "somewhere else" works.
- [ ] Project is created; `.revitai\revitai.cmd status` runs and reports the SDK and `RevitAPI.dll`.
- [ ] `build` succeeds for each of: a .NET Framework year (<= 2024), 2025/2026, 2027. For 2025/2026 the installed
  `RevitAPI.runtimeconfig.json` decides between .NET 8 and .NET 10; `RevitRelease.For` and the template csproj hold the same
  rule, so change both together. The template compiles against 2024, 2025.5, 2026.5 and 2027
  ([version matrix](../../docs/version-matrix.md)); 2025/2026 on .NET 8 are not tried.
- [ ] Does a build targeting .NET 8 load on Revit 2025.5 / 2026.5 (.NET 10 runtime)?
- [ ] `install`: which per-user folder does Revit read, `Addins\2026` or `Addins\Revit 2026` (and the 2027 path)? The installer uses an existing folder, else the plain year.
- [ ] After a restart the command appears under Add-Ins > External Tools; Revit's first-load security prompt wording.
- [ ] Locked files: installing while Revit runs is refused with a clear message.
- [ ] "Use code from clipboard" with a code block copied from a chat website.
