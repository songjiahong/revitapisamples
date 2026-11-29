# Local setup

## Referencing the Revit API
Autodesk's `RevitAPI.dll` / `RevitAPIUI.dll` are **not** stored in this repository (see
[licensing-note.md](licensing-note.md)). Projects reference them from your local Revit installation through the
MSBuild property `RevitInstallDir`, defined in [`Directory.Build.props`](../Directory.Build.props)
(default: `C:\Program Files\Autodesk\Revit 2018\`, which is what the legacy samples target).

Override it without editing any project (note the trailing backslash):

    msbuild /p:RevitInstallDir="C:\Program Files\Autodesk\Revit 2026\"

> The legacy samples are old-style projects. Whether they pick up `Directory.Build.props` automatically has not
> been tested on Windows yet.

## Installing an add-in for yourself
Revit reads `.addin` manifests from two folders and loads both together in alphabetical order; if a per-user and
an all-users manifest share a file name, the all-users one is ignored. Locations below are from Autodesk's
Revit 2026 *Add-in Registration* page
([source](https://help.autodesk.com/view/RVT/2026/ENU/?guid=Revit_API_Revit_API_Developers_Guide_Introduction_Add_In_Integration_Add_in_Registration_html)):

- Current user only: `%APPDATA%\Autodesk\Revit\Addins\Revit <year>\`
- All users: `C:\ProgramData\Autodesk\Revit\Addins\Revit <year>\`

Each manifest needs `Assembly`, `FullClassName` and `AddInId`. **Not verified:** whether these locations changed
in Revit 2027.

## Giving an AI the Revit API
Autodesk's open-source [dll2llm](https://github.com/autodesk-platform-services/dll2llm) generates an Agent Skill
from a .NET assembly such as `RevitAPI.dll`. Per its README it needs the .NET 10 SDK on Windows x64, with the
target product installed on the same machine.
