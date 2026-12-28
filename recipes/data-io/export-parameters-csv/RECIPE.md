---
id: export-parameters-csv
title: Export the parameters of the selected elements to a CSV file
status: draft                        # Compiles for 2024, 2025.5, 2026.5, 2027; installed with the .addin file and run on a small test model in Revit 2024.2 (24.2.10.64, 2026-12-25), 2025.5 (25.5.0.57), 2026.5 (26.5.10.38) and 2027.4 (27.4.0.31, all 2026-12-28). Verify steps not all done
topic: data-io
revit_products: [all]
risk: read-only                      # reads the model; writes one file at a path the user chooses
applies_to:
  - revit: "2025.5"
    runtime: ".NET 10"
    target_framework: net10.0-windows
  - revit: "2026.5"
    runtime: ".NET 10"
    target_framework: net10.0-windows
  - revit: "2027"
    runtime: ".NET 10"
    target_framework: net10.0-windows
verified_on:
  revit_build: ""                    # empty until the Verify steps below have been run in real Revit
  date: ""
  by: ""
last_checked: "2026-11-30"           # API statements below checked against the official pages listed in Sources
api_sources:
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/44f3f7b1-3229-3404-93c9-dc5e70337dd6.htm
  - https://blog.autodesk.io/whats-new-in-the-revit-2024-api/
  - https://help.autodesk.com/cloudhelp/2024/ENU/Revit-API/files/Revit_API_Developers_Guide/Basic_Interaction_with_Revit_Elements/Parameters/Revit_API_Revit_API_Developers_Guide_Basic_Interaction_with_Revit_Elements_Parameters_Parameter_html.html
  - https://help.autodesk.com/cloudhelp/2025/ENU/Revit-API/files/Revit_API_Developers_Guide/Basic_Interaction_with_Revit_Elements/Parameters/Revit_API_Revit_API_Developers_Guide_Basic_Interaction_with_Revit_Elements_Parameters_Walkthrough_Get_Selected_Element_Parameters_html.html
provenance:
  repo_path: legacy/revit2017-2018/2.2.ExportImport
  note: Modernised from sample 2.2 (originally Revit 2017/2018, .NET Framework 4.6).
---

# Export parameters to CSV

## 1. Task (when to use it)
You have selected some elements and want all their parameters in a spreadsheet (check data, hand it to someone,
compare). Not for importing values back into Revit: this recipe only exports.

## 2. Inputs and outputs
- Input: the current selection in the active document; a file path chosen in a Save dialog.
- Output: a UTF-8 (with BOM) CSV file. Columns: `Id`, `Name`, `CategoryName`, then one column per parameter name in the
  order each name was first seen. Missing cells are empty. The model is not changed.

## 3. Revit concepts the AI must know
- Element ids are 64-bit. `ElementId.Value` returns a 64-bit integer; `IntegerValue` was deprecated in the Revit 2024 API
  and throws if the id needs more than 32 bits. Use `Value`.
- An element id is only unique within one project and may change during a Revit session, so do not treat the exported
  `Id` as a permanent key. (Autodesk suggests storing your own identifier in a shared parameter for that.)
- A parameter's `StorageType` is `String`, `ElementId`, `Double`, `Integer` or `None`; read it with the matching accessor.
- `AsValueString()` applies to double/integer parameters that represent a measured quantity and returns the value as a
  string with its unit of measure; `AsDouble()` returns the bare number. For `Double` parameters this recipe exports the
  display string.

## 4. Minimal code pattern
- `src/ExportParametersCsv.Addin/ElementTableBuilder.cs`: enumerates `element.Parameters`, reads `Definition.Name` and the
  value per `StorageType` (the same shape as Autodesk's "Get Selected Element Parameters" walkthrough).
- `src/ExportParametersCsv.Core/`: everything that does not need Revit: CSV escaping, column ordering, file-name
  sanitising, UTF-8 BOM writing.
- `src/ExportParametersCsv.Addin/ExportSelectionCommand.cs`: selection, Save dialog, error handling.
- `src/ExportParametersCsv.Addin/ExportParametersCsv.addin`: manifest template for installing it for yourself.

## 5. Known pitfalls
Fixed compared with the legacy sample:
- Output path and category were hard-coded (`C:\TempFiles\walls.csv`, walls only) -> now the selection and a Save dialog.
- The name said "ExportImport" but there was no import -> renamed; import is not implemented.
- The header and the `Id` / `Name` / `CategoryName` values were not escaped, so a comma in a name broke the file -> all
  fields are escaped.
- A carriage return in a value did not trigger quoting -> now it does.
- `ElementId.IntegerValue` -> `ElementId.Value`.
- Running it with nothing to export wrote nothing and said nothing -> now a message asks for a selection.

Still true:
- `Double` values are display strings in the project's units (for example with a unit suffix). They are not raw numbers
  and cannot be re-imported numerically. `AsValueString()` can return null; those cells are empty.
- If one element has two parameters with the same name, the first one wins; a parameter named `Id`, `Name` or
  `CategoryName` never replaces the fixed column.
- Excel may treat a cell that starts with `=`, `+`, `-` or `@` as a formula when it opens the CSV. This is general
  spreadsheet behaviour, not from Autodesk, and the recipe does not neutralise it.
- Autodesk's pages read for this recipe do not say whether `Element.Parameters` includes type parameters. See Verify.

## 6. Safety
- Read-only: no `Transaction`, nothing in the model changes.
- Writes exactly one file, at a path the user picks. Errors while writing (for example the file is open in another
  program) are caught and reported through Revit instead of crashing.
- Safe to try on any model, but still try on a copy first if it is a production file.

## 7. How to verify in Revit (repeatable)
Prerequisites: Windows, a Revit version listed in `applies_to`, the .NET 10 SDK (for Revit 2027 Autodesk says add-ins
are built with SDK 10.0.100).
1. Build: from `src/ExportParametersCsv.Addin`, run
   `dotnet build /p:RevitInstallDir="C:\Program Files\Autodesk\Revit 2027\"` (adjust the path and version).
   For Revit 2024 also add `/p:RevitTargetFramework=net48`; for 2025 or 2026 without the .5 update `/p:RevitTargetFramework=net8.0-windows`.
   Without it the build succeeds, but Revit cannot load the DLL (see `docs/version-matrix.md`).
2. Install: copy the `.addin` template to your per-user Addins folder (see `docs/local-setup.md`), set `Assembly` to the full
   path of `ExportParametersCsv.Addin.dll`, and keep `ExportParametersCsv.Core.dll` next to it. Start Revit.
3. Open a model that has walls and at least one element with a comma or a double quote in its name (rename one if needed).
4. Run the command with nothing selected. Expected: a message asking for a selection; no file is created.
5. Select three or more elements, including that element, run the command, save the file.
6. Open the CSV in a text editor and in Excel. Expected: header `Id,Name,CategoryName,...`; one row per selected
   element; the element with the comma or quote is quoted correctly; no shifted columns; Chinese or accented text
   is displayed correctly in Excel.
7. Compare a few `Double` values (for example a wall's length) with what the Properties palette shows.
8. Open the file in Excel and run the command again saving to the same path. Expected: a readable error message,
   not a Revit crash.
9. **Record in this file** whether type parameters appear in the output (Autodesk's pages do not say).
10. Fill in `verified_on` and set `status: verified-in-revit` only if everything above passes.

## 8. Unit tests
`tests/ExportParametersCsv.Tests` covers `CsvText.Escape`, `ParameterTable` (column order, missing cells, duplicates,
null values, escaping of header and fixed columns, CRLF endings, UTF-8 BOM) and `FileNameText.Sanitize`.
Run: `dotnet test tests/ExportParametersCsv.Tests`. Last run: 33 passed, .NET SDK 8.0.406 on macOS, 2026-11-30.
These tests do not need Revit and say nothing about the Revit-facing code.

## 9. Version notes
- `ElementId.Value` (64-bit) exists in the 2026 reference and is the replacement for `IntegerValue` from the Revit 2024 API.
- Not documented by Autodesk (in the pages read): the exact `TargetFramework` for each Revit version (what compiles is in
  `docs/version-matrix.md`), and whether `Element.Parameters` includes type parameters.
- Not checked against Autodesk's documentation for this recipe: `UIDocument.Selection.GetElementIds()` and
  `[Transaction(TransactionMode.Manual)]` on a read-only command. Both compile.
- Core targets `netstandard2.0` as an engineering choice; the add-in project defaults to `net10.0-windows` (compiles against 2025.5, 2026.5 and 2027; use `net48` for 2024).

## 10. Sources
Official:
- [ElementId class, Revit 2026 reference](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/44f3f7b1-3229-3404-93c9-dc5e70337dd6.htm)
- [What's New in the Revit 2024 API](https://blog.autodesk.io/whats-new-in-the-revit-2024-api/) (ElementId 64-bit change)
- [Parameter, Revit API Developer's Guide 2024](https://help.autodesk.com/cloudhelp/2024/ENU/Revit-API/files/Revit_API_Developers_Guide/Basic_Interaction_with_Revit_Elements/Parameters/Revit_API_Revit_API_Developers_Guide_Basic_Interaction_with_Revit_Elements_Parameters_Parameter_html.html)
- [Walkthrough: Get Selected Element Parameters, 2025](https://help.autodesk.com/cloudhelp/2025/ENU/Revit-API/files/Revit_API_Developers_Guide/Basic_Interaction_with_Revit_Elements/Parameters/Revit_API_Revit_API_Developers_Guide_Basic_Interaction_with_Revit_Elements_Parameters_Walkthrough_Get_Selected_Element_Parameters_html.html)

Unofficial: none used.

## 11. Provenance
- Source: `legacy/revit2017-2018/2.2.ExportImport` (`Exporter.cs`, `Csv.cs`, `Commands.cs`, `ElementSearch.cs`).
- 2026-11-30: restructured into Core (testable) and Addin (Revit-facing), behaviour fixes listed in section 5.
