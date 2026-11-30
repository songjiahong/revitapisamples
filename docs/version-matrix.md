# Version matrix

Every row is tagged **[official]** (read directly on an Autodesk page) or **[unverified]**.
Facts here follow [source-policy.md](source-policy.md). Last checked: 2026-11-30.

| Revit | Runtime | Source |
|---|---|---|
| 2024 and earlier | .NET Framework (for example 4.8) **[official]** | [Autodesk article on the .NET 10 transition](https://help.autodesk.com/view/NAV/2026/ENU/?caas=caas%2Fsfdcarticles%2Fsfdcarticles%2FRevit--Requirements-for-products-affected-by-the-Microsoft--NET-10-transition.html) |
| 2025 and 2026, initial releases | .NET 8 **[official]** | [Revit 2025 What's New: .NET 8 Upgrade](https://help.autodesk.com/cloudhelp/2025/ENU/Revit-WhatsNew/files/GUID-50024FD2-16BE-40BE-96E6-550294D9537D.htm), [APS blog](https://aps.autodesk.com/blog/call-preview-testing-revit-20262025-migration-net-10) |
| 2025.5 (2026-09-16), 2026.5.1 (2026-10-27) and later updates | .NET 10 runtime; updates cannot be uninstalled **[official]** | [2025.5 release notes](https://help.autodesk.com/view/RVT/2025/ENU/?guid=RevitReleaseNotes_2025updates_2025_5_html), [2026.5.1 release notes](https://help.autodesk.com/view/RVT/2026/ENU/?guid=RevitReleaseNotes_2026updates_2026_5_1_html) |
| 2027 | .NET 10; build add-ins with SDK 10.0.100 **[official]** | [Migrating Revit to .NET 10](https://help.autodesk.com/cloudhelp/2027/ENU/Revit-WhatsNew/files/GUID-8D7A4715-EAF8-4BD1-BE78-061F900D0BCE.htm) |

Autodesk's developer blog says the .NET 10 update for 2025/2026 has **no API changes** and that existing add-ins
"should continue to work" unless affected by .NET 10 breaking changes, in which case they must be recompiled and
retargeted ([source](https://blog.autodesk.io/autodesk-desktop-products-2025-2026-net-10-updates/)).

## Add-in manifest locations

| Revit | Locations | Source |
|---|---|---|
| 2026 and earlier | All users: `C:\ProgramData\Autodesk\Revit\Addins\Revit 2026\`; per user: `C:\Users\<user>\AppData\Roaming\Autodesk\Revit\Addins\Revit 2026\` (as printed for 2026) **[official]** | [Add-in Registration, Revit 2026](https://help.autodesk.com/view/RVT/2026/ENU/?guid=Revit_API_Revit_API_Developers_Guide_Introduction_Add_In_Integration_Add_in_Registration_html) |
| 2027 | All users moved to `C:\Program Files\Autodesk\Revit\Addins\20XX` and `C:\Program Files\Autodesk\ApplicationPlugins`; per-user locations "still supported" **[official]** | [Autodesk Developer Blog, 2026-04-10](https://blog.autodesk.io/revit-2027-sdk-net-10-api-changes-and-additions/) |

## Not yet verified (do not rely on these)

- The correct `TargetFramework` value for each version (Autodesk's pages do not spell it out).
- Whether an add-in built for .NET 8 loads on Revit 2025.5 / 2026.5 (Autodesk says "should continue to work"; no guarantee is stated).
- The per-user `.addin` folder for Revit 2027 (Autodesk says it is still supported but does not print the path).
- The exact spelling of the year folder (`Revit 2026` on Autodesk's 2026 page, `20XX` in the 2027 post, a `{{RelYear}}` placeholder in the Hello World walkthrough).
- Where the Revit 2027 SDK is officially distributed.
