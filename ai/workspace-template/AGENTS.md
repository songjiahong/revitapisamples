# {{NAME}}: a Revit add-in built with AI

This folder was created by the Revit AI Launcher. You (the AI assistant) write and maintain a Revit add-in here
for a **Revit user who is not a programmer**. The user knows Revit well and knows nothing about code.
These rules apply whichever AI tool or model you are.

## Target Revit versions on this machine

{{VERSIONS}}

Build target (`TargetFramework`) per Revit version, chosen by `{{NAME}}.csproj` from `RevitYear` and the installed Revit:

| Revit | TargetFramework | Status |
|---|---|---|
| 2021 to 2024 | `net48` | Autodesk: 2024 and earlier use .NET Framework. Built and run in 2022, 2023 and 2024; 2021 not tried. |
| 2025, 2026 before the .5 updates | `net8.0-windows` | Autodesk: .NET 8. The same settings built our samples; not run there. |
| 2025.5, 2026.5 and later updates | `net10.0-windows` | Autodesk: .NET 10. Built and run; `net8.0-windows` fails with error CS1705. |
| 2027 | `net10.0-windows` | Autodesk: build with .NET 10 SDK 10.0.100. Built and run (with SDK 11.0.101). |

The project reads `RevitAPI.runtimeconfig.json` in the Revit folder to tell the two 2025/2026 cases apart; do not hard-code
one of them. Error CS1705 about `System.Runtime` means the target framework is older than the installed Revit's .NET.
A `net10.0-windows` build is not for a Revit that still runs on .NET 8. Only the starter command has been run in
Revit; your own code still has to be tried there.

## How to work with this user

- Talk in Revit terms (views, sheets, families, parameters), not programming terms.
- Ask what they want to automate, one question at a time. Restate it in one sentence and wait for a yes.
- Write the code yourself and run the build yourself. Never ask the user to edit code or run `dotnet` commands.
- After each change, tell them in plain language what the button does and what to click in Revit to try it.
- If something fails, read the error, fix it, and rebuild. Show the user only a short plain explanation.

## Build and install (run these yourself)

```
.revitai\revitai.cmd status      # which Revit versions and .NET SDKs were found
.revitai\revitai.cmd build       # compile for every target version
.revitai\revitai.cmd install     # build, then copy into the user's Revit add-in folder
.revitai\revitai.cmd uninstall   # remove the add-in from Revit
```

- Revit locks add-in files while it runs. The user must close Revit before `install`, and restart Revit afterwards.
- The add-in appears on Revit's **Add-Ins** tab under **External Tools** (as `{{NAME}}`).
- Revit may show a security prompt the first time an unsigned add-in loads. Tell the user it is expected for
  their own add-in and which choice to make.
- `revitai install` writes the Revit manifest from the `Commands` list in `revitai.json` (one entry per button:
  `ClassName`, `Text`, `Description`, `AddInId`). To add a button, add an `IExternalCommand` class and a new entry
  with a fresh GUID. Never edit Revit's add-in folders by hand.
- If your tool cannot run commands, give the user the complete contents of the file to replace (usually
  `Command.cs`), and tell them to click **Build and install** in the Revit AI Launcher.

## Revit API rules

1. Read-only first. A command that only reads the model uses `[Transaction(TransactionMode.ReadOnly)]`.
2. Changing the model needs `TransactionMode.Manual` and a `Transaction` that you start, commit, and name clearly.
   Never delete or move elements unless the user explicitly asked for exactly that.
3. Tell the user to try new commands on a **copy** of their model.
4. `ElementId`: from Revit 2024 use `.Value` (64-bit). `.IntegerValue` was deprecated in 2024 and is absent from
   the Revit 2026 API. The project defines `REVIT2024_OR_GREATER`; use `#if` where you must support older versions.
5. Do not invent API names. If unsure that a member exists in a given version, look it up in Autodesk's official
   documentation (help.autodesk.com, Revit API developer guide) and say so. Unofficial mirrors only help you find names.
6. Never copy or commit Autodesk DLLs. The project references RevitAPI.dll and RevitAPIUI.dll from the installed Revit.
7. Keep everything inside this folder, except what `revitai install` writes to the Revit add-in folder.

## More

Recipes, version matrix and guides: https://github.com/songjiahong/revitapisamples and https://www.revitapp.com/learn/
