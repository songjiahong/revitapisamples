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

## Revit 2025 and 2026: check the sub-version
The year is not enough for these two. Before the 2025.5 and 2026.5 updates they run on .NET 8 (`net8.0-windows`); from those
updates on they run on .NET 10 (`net10.0-windows`), and a `net8.0-windows` project stops with error CS1705. Look at the file
version of `Revit.exe` (Properties > Details): 25.5 / 26.5 or higher means .NET 10. Details: [version-matrix.md](version-matrix.md).

## Installing an add-in for yourself
Revit reads `.addin` manifests from two kinds of folder and loads both together in alphabetical order; if a per-user
and an all-users manifest share a file name, the all-users one is ignored
([source](https://help.autodesk.com/view/RVT/2026/ENU/?guid=Revit_API_Revit_API_Developers_Guide_Introduction_Add_In_Integration_Add_in_Registration_html)). For Revit 2026:

- Current user only: `C:\Users\<user>\AppData\Roaming\Autodesk\Revit\Addins\2026\`
- All users: `C:\ProgramData\Autodesk\Revit\Addins\2026\`

Replace `2026` with your Revit version. The folder name is the year alone. Autodesk's *Add-in Registration* page prints
`Revit 2026`, but the per-user folder that Revit 2024.2, 2025.5, 2026.5 and 2027.4 really read in our tests was the plain year.
`Application.CurrentUserAddinsLocation` and `Application.AllUsersAddinsLocation` return the folders on your machine.

**Revit 2027 moved the all-users locations (official).** Autodesk's developer blog
([Revit 2027 SDK: .NET 10 Migration and Key API Changes](https://blog.autodesk.io/revit-2027-sdk-net-10-api-changes-and-additions/),
2026-04-10) says all-user add-ins are now read from `C:\Program Files\Autodesk\Revit\Addins\20XX` and
`C:\Program Files\Autodesk\ApplicationPlugins` instead of `C:\ProgramData\Autodesk\Revit\Addins\20XX` and
`C:\ProgramData\Autodesk\ApplicationPlugins`, for "improved security", and that this changes the value of
`Application.AllUsersAddinsLocation`. Per-user locations are "still supported"; the post does not give their path, but
Revit 2027.4 read `C:\Users\<user>\AppData\Roaming\Autodesk\Revit\Addins\2027\` in our test.
The Revit 2027 *Add-in Registration* help page could not be read when we checked (Page Not Found), so the blog post
is the only source for this change.

Each manifest needs `Assembly`, `FullClassName` and `AddInId`.

## Giving an AI the Revit API
Autodesk's open-source [dll2llm](https://github.com/autodesk-platform-services/dll2llm) generates an Agent Skill
from a .NET assembly such as `RevitAPI.dll`. Per its README it needs the .NET 10 SDK on Windows x64, with the
target product installed on the same machine.
