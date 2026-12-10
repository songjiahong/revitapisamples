---
id: export-sheets-dwg-pdf
title: Export all printable sheets to DWG (saved setup) and PDF
status: draft                        # Revit-facing code has NOT been built or run
topic: documentation
revit_products: [all]
risk: modifies-files
applies_to:
  - revit: "2024 and later (uses ElementId.Value)"
    runtime: ".NET 10 for 2027 (Autodesk: build with SDK 10.0.100)"
    target_framework: unknown        # net10.0-windows is the project default, UNVERIFIED
verified_on:
  revit_build: ""
  date: ""
  by: ""
last_checked: "2026-12-10"
api_sources:
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/2f535342-ee41-86f9-0022-92ba1f65112d.htm
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/e4236fc8-f8e7-fc74-1b81-9e3a4d9e966b.htm
provenance:
  repo_path: ""
  note: Complete source for the guide https://www.revitapp.com/learn/batch-export-dwg-pdf-ifc/
---

# Export sheets to DWG and PDF

## 1. Task
Export every printable sheet to DWG using a DWG export setup you saved in Revit, and to PDF, into a new time-stamped folder
under Documents\RevitExports. Does not change the model. IFC is not included (see below).

## 2. Inputs and outputs
- Input: the open project; the setup name in `DwgSetupName` (edit the constant). Output: DWG and PDF files in a new folder.

## 3. Revit concepts
- `Document.Export(folder, name, ICollection<ElementId> views, DWGExportOptions)`: folder must exist; empty name = automatic naming; null is not allowed; every view must be printable.
- `Document.Export(folder, IList<ElementId> viewIds, PDFExportOptions)` (PDF API since Revit 2022): returns true only if every view exported; `FileName`/`Combine` control naming.
- `DWGExportOptions.GetPredefinedOptions(doc, name)` returns null if no setup has that name; `BaseExportOptions.GetPredefinedSetupNames(doc)` lists them.
- DWG, DXF and DGN export modules are optional features.

## 4. Code
`src/ExportSheets/ExportSheetsCommand.cs`, `ExportSheets.csproj`, `ExportSheets.addin`.

## Build and install
Prerequisites: Windows, Revit 2024 or later, the matching .NET SDK (Revit 2027: SDK 10.0.100).
1. From `src/ExportSheets`: `dotnet build /p:RevitInstallDir="C:\Program Files\Autodesk\Revit 2027\"` (adjust path and year).
2. Edit the `.addin` file: set each `<Assembly>` to the full path of the built DLL (keep any `*.Core.dll` next to it),
   then copy the `.addin` to your per-user Addins folder (see `docs/local-setup.md`). Start Revit.
3. The command is under **Add-Ins > External Tools**.
If the build fails, start with the members listed under "Not confirmed" and fix them against the API reference for your version.

Nothing here has been built or run in Revit. Run it on a **copy** of a project first.

## Verify in Revit
1. Save a DWG setup in Revit with your layer mapping; put its exact name in `DwgSetupName`.
2. Run on a copy with several sheets. Open one DWG and check layers against the setup; open the PDF and check page size.
3. Run again: a new folder is created each time. Try a wrong setup name: the available names are listed.

## IFC
Not included. Autodesk's page says the IFC `Document.Export` needs a modifiable document (an open transaction) and cannot run
during a dynamic update; `IFCExportOptions` has no saved-setup member (non-default settings are applied with `AddOption`).

## Not confirmed
- Whether DWG/DXF export needs a transaction (no requirement is stated). File-name collision behaviour.
- Changes to these members in Revit 2026 and 2027 (no English "What's New" post found for 2026).

## Sources
- [Document.Export overloads, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/2f535342-ee41-86f9-0022-92ba1f65112d.htm)
- [PDFExportOptions, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/e4236fc8-f8e7-fc74-1b81-9e3a4d9e966b.htm)
- [Developer's Guide: Export](https://help.autodesk.com/cloudhelp/2024/ENU/Revit-API/files/Revit_API_Developers_Guide/Advanced_Topics/Revit_API_Revit_API_Developers_Guide_Advanced_Topics_Export_html.html)
