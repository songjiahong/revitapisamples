---
id: parameters-csv-round-trip
title: Export parameters to CSV, edit in Excel, import back with a preview
status: draft                        # Compiles for 2024, 2025.5, 2026.5, 2027; installed with the .addin file and run on a small test model in Revit 2024.2 (24.2.10.64, 2026-12-25), 2025.5 (25.5.0.57), 2026.5 (26.5.10.38) and 2027.4 (27.4.0.31, all 2026-12-28). Verify steps not all done
topic: data-io
revit_products: [all]
risk: modifies-model
applies_to:
  - revit: "2024 and later (uses ElementId.Value)"
    runtime: ".NET 10 for 2027 (Autodesk: build with SDK 10.0.100)"
    target_framework: "net48 (2024), net10.0-windows (2025.5, 2026.5, 2027)"   # compiled and run
verified_on:
  revit_build: ""
  date: ""
  by: ""
last_checked: "2026-12-10"
api_sources:
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/4218a8dc-1102-1766-8491-66e461e77ee5.htm
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/44f3f7b1-3229-3404-93c9-dc5e70337dd6.htm
provenance:
  repo_path: ""
  note: Complete source for the guide https://www.revitapp.com/learn/parameters-excel-round-trip/
---

# Parameters CSV round trip

## 1. Task
Export values of chosen parameters for one category to `UniqueId,Parameter,Value`, edit the Value column in Excel, import back.
The import shows a preview first and writes only after you agree. Edit `src/ParametersCsv.Addin/Settings.cs` for category and parameter names.
Not for ElementId-type parameters (skipped).

## 2. Inputs and outputs
- Export (read-only): a CSV at a path you choose. Import (changes the model): the same CSV; one transaction = one Undo step.

## 3. Revit concepts
- Match by `UniqueId` (a string, unique across projects). `ElementId` values can change during a session.
- Measured values are exported with `AsValueString()` and imported with `Parameter.SetValueString(string)`, so units are Revit's own.
- Check `IsReadOnly` before setting; `Set` throws `InvalidOperationException` for read-only parameters.
- An element can have several parameters with the same name. The import uses `GetParameters(name)` and skips and reports such rows;
  the export uses `LookupParameter(name)`, which returns only one of them.
- The preview runs the same code inside a transaction that is rolled back.
- Workshared models: elements must be owned/checked out. This recipe does not check them out.

## 4. Code
- `src/ParametersCsv.Core`: CSV reading/writing and `ChangeRow` parsing (no Revit reference; 6 unit tests).
- `src/ParametersCsv.Addin`: `ExportCommand`, `ImportCommand`, `Applier`, `Settings`, csproj, `.addin` with two commands.

## Build and install
Prerequisites: Windows, Revit 2024 or later, the matching .NET SDK (Revit 2027: SDK 10.0.100).
1. From `src/ParametersCsv.Addin`: `dotnet build /p:RevitInstallDir="C:\Program Files\Autodesk\Revit 2027\"` (adjust path and year).
   For Revit 2024 also add `/p:RevitTargetFramework=net48`; for 2025 or 2026 without the .5 update `/p:RevitTargetFramework=net8.0-windows`.
   Without it the build succeeds, but Revit cannot load the DLL (see `docs/version-matrix.md`).
2. Edit the `.addin` file: set each `<Assembly>` to the full path of the built DLL (keep any `*.Core.dll` next to it),
   then copy the `.addin` to your per-user Addins folder (see `docs/local-setup.md`). Start Revit.
3. The command is under **Add-Ins > External Tools**.
If the build fails, start with the members listed under "Not confirmed" and fix them against the API reference for your version.

Installed and run this way on a small test model: Revit 2024.2 on 2026-12-25; 2025.5, 2026.5 and 2027.4 on 2026-12-28. Run it on a **copy** of a project first.
Revit asks about each unsigned add-in when it starts; check the location shown before you load it.

## Verify in Revit
1. Export a few doors with Mark and Comments. Change two marks in Excel, save as CSV (UTF-8).
2. Import: the preview must say it would change 2. Apply, check both doors, press Undo once: both revert together.
3. Try a read-only parameter and an unknown UniqueId: both must be reported, not applied.
4. Record whether `Document.GetElement(string)` compiled and behaved as expected.

A row whose parameter name exists more than once (a shared parameter also called `Mark`) is skipped and reported, and nothing is
changed: run in Revit 2025.5, 2026.5 and 2027.4 on 2026-12-28.

## Unit tests
`tests/ParametersCsv.Tests`: `dotnet test tests/ParametersCsv.Tests`. Last run: 6 passed, macOS, 2026-12-10. They do not cover the Revit-facing code.

## Not confirmed
- The reference page for `Document.GetElement(string)` was not read; the call compiles and finds the elements in all four versions.
- What `Set` does for a wrong storage type (not documented in pages read). `AsValueString()` for Yes/No integer parameters.
- Excel may alter long numbers and dates, and treat cells starting with `=`, `+`, `-`, `@` as formulas (general spreadsheet behaviour).

## Sources
- [Parameter.SetValueString, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/4218a8dc-1102-1766-8491-66e461e77ee5.htm)
- [ElementId, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/44f3f7b1-3229-3404-93c9-dc5e70337dd6.htm)
- [Developer's Guide: Editing Elements in Worksets](https://help.autodesk.com/cloudhelp/2024/ENU/Revit-API/Revit_API_Developers_Guide/Advanced_Topics/Worksharing/Revit_API_Revit_API_Developers_Guide_Advanced_Topics_Worksharing_Editing_Elements_in_Worksets_html.html)
