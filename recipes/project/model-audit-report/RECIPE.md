---
id: model-audit-report
title: Read-only model audit: warnings, empty parameters, family naming, as one CSV
status: draft                        # Compiles for 2024, 2025.5, 2026.5, 2027; installed with the .addin file and run on a small test model in Revit 2024.2 (24.2.10.64, 2026-12-25), 2025.5 (25.5.0.57), 2026.5 (26.5.10.38) and 2027.4 (27.4.0.31, all 2026-12-28). Verify steps not all done
topic: project
revit_products: [all]
risk: read-only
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
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/4774613d-600a-e1b5-b5aa-f1ee3b14394c.htm
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/d0795bd6-f092-90f2-5c2c-3876e616454c.htm
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/4400b9f8-3787-0947-5113-2522ff5e5de2.htm
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/263cf06b-98be-6f91-c4da-fb47d01688f3.htm
provenance:
  repo_path: ""
  note: Complete source for the guide https://www.revitapp.com/learn/model-audit-tool/
---

# Model audit report

## 1. Task
One read-only command that writes a CSV with (1) every warning, (2) elements of one category whose parameter is missing or empty,
(3) types of that category whose family name breaks a prefix rule. Edit the three constants in `AuditModelCommand.cs`.

## 2. Inputs and outputs
- Input: the open project. Output: `Documents\RevitAudit-<timestamp>.csv` (UTF-8 with BOM). The model is not changed.

## 3. Revit concepts
- `[Transaction(TransactionMode.ReadOnly)]`: Autodesk's guide says no transaction is created and starting one throws.
- `Document.GetWarnings()` returns the same list as Review Warnings; editing the list does not change the document.
- `Element.LookupParameter` matches the localized name and returns one match chosen at random if several exist; Autodesk recommends `GetParameters`, `get_Parameter(Guid)` or `get_Parameter(BuiltInParameter)`. The code uses `GetParameters`.
- Use native collector filters (`OfCategory`, `WhereElementIsNotElementType`) before LINQ.

## 4. Code
`src/ModelAudit/AuditModelCommand.cs`, `ModelAudit.csproj`, `ModelAudit.addin`.

## Build and install
Prerequisites: Windows, Revit 2024 or later, the matching .NET SDK (Revit 2027: SDK 10.0.100).
1. From `src/ModelAudit`: `dotnet build /p:RevitInstallDir="C:\Program Files\Autodesk\Revit 2027\"` (adjust path and year).
   For Revit 2024 also add `/p:RevitTargetFramework=net48`; for 2025 or 2026 without the .5 update `/p:RevitTargetFramework=net8.0-windows`.
   Without it the build succeeds, but Revit cannot load the DLL (see `docs/version-matrix.md`).
2. Edit the `.addin` file: set each `<Assembly>` to the full path of the built DLL (keep any `*.Core.dll` next to it),
   then copy the `.addin` to your per-user Addins folder (see `docs/local-setup.md`). Start Revit.
3. The command is under **Add-Ins > External Tools**.
If the build fails, start with the members listed under "Not confirmed" and fix them against the API reference for your version.

Installed and run this way on a small test model: Revit 2024.2 on 2026-12-25; 2025.5, 2026.5 and 2027.4 on 2026-12-28. Run it on a **copy** of a project first.
Revit asks about each unsigned add-in when it starts; check the location shown before you load it.

## Verify in Revit
1. Open a copy with known warnings and some doors without a Mark. Run the command and open the CSV.
2. The warning count must match Review Warnings. Remove a door's Mark and run again: it appears as "Empty value".
3. Confirm nothing changed in the model and Undo has no new entry.

## Not confirmed
- What `GetParameters`/`As...` return for empty or missing parameters (code checks `HasValue` and strings explicitly).
- Whether `GetWarnings()` needs a transaction (no Autodesk page says).
- Autodesk's own `Element.Name` page and any pitfall with it (the code uses `FamilyName`).

## Sources
- [Document.GetWarnings, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/4774613d-600a-e1b5-b5aa-f1ee3b14394c.htm)
- [FailureMessage, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/d0795bd6-f092-90f2-5c2c-3876e616454c.htm)
- [Element.LookupParameter, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/4400b9f8-3787-0947-5113-2522ff5e5de2.htm)
- [FilteredElementCollector, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/263cf06b-98be-6f91-c4da-fb47d01688f3.htm)
