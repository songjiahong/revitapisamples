# Revit AI Launcher

A small Windows program that gets a Revit user (no programming needed) from "I want a Revit add-in" to "my AI tool is
working in the right folder, and the add-in is installed in Revit".

**Status: draft. Tried once on one Windows 11 PC on 2026-12-28: the wizard created a project, built it and installed it for
Revit 2022 to 2027, and the add-in ran in all six.** The unticked items in the checklist below have not been tried.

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
dotnet publish src/Launcher.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist
dotnet publish src/Launcher.Cli -c Release -r win-x64 --self-contained false -o dist
```

Ship the `dist` folder as a zip: `RevitAiLauncher.exe` (self-contained, about 68 MB), the small `revitai.*` files and `Launcher.Core.dll`.
`revitai` needs a .NET runtime, which a user who builds add-ins has anyway (`RollForward=Major` lets it run on a newer one).
Windows SmartScreen will warn about an unsigned exe; sign it before wide distribution.

## Verify on Windows (ticked: done on 2026-12-28, Revit 2022.1, 2023.1, 2024.2, 2025.5, 2026.5 and 2027.4, .NET SDK 11.0.101)

- [x] Wizard starts; installed Revit versions are listed.
- [ ] "My Revit is somewhere else" works.
- [x] Project is created; `.revitai\revitai.cmd status` runs and reports the SDK and `RevitAPI.dll`.
- [x] `build` succeeds for each of: a .NET Framework year (<= 2024), 2025/2026, 2027. For 2025/2026 the installed
  `RevitAPI.runtimeconfig.json` decides between .NET 8 and .NET 10; `RevitRelease.For` and the template csproj hold the same
  rule, so change both together. The template compiles against 2022 to 2024, 2025.5, 2026.5 and 2027
  ([version matrix](../../docs/version-matrix.md)); 2025/2026 on .NET 8 are not tried.
- [x] A build targeting .NET 8 loads and runs on Revit 2025.5 / 2026.5 (.NET 10 runtime); see the version matrix.
- [x] `install`: the manifest lands in the folder Revit reads (the plain year, `Addins\2027`; see the version matrix); `uninstall` removes it.
- [x] After a restart Revit asks once per add-in ("Security - Unsigned Add-In": the publisher could not be verified); after Load Once the command
  is registered and runs (started by a test helper, not by a click in the menu).
- [ ] The command is visible under Add-Ins > External Tools.
- [x] Locked files: installing or removing while Revit runs is refused with a clear message.
- [x] "Use code from clipboard" with a code block and chat text around it.
- [ ] The same, copied from real chat websites; an AI tool that works in the project folder.
