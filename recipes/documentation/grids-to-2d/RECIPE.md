---
id: grids-to-2d
title: Switch all grid ends in the active view to 2D extents
status: draft                        # Compiles for 2024, 2025.5, 2026.5, 2027; installed with the .addin file and run on a small test model in Revit 2024.2 (24.2.10.64, 2026-12-25), 2025.5 (25.5.0.57), 2026.5 (26.5.10.38) and 2027.4 (27.4.0.31, all 2026-12-28). Verify steps not all done
topic: documentation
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
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/6509627e-dda7-4d3d-eddf-4ed462a1f68c.htm
  - https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/7a968bc3-1860-6a8b-6f3a-2b23b80a56a5.htm
provenance:
  repo_path: ""
  note: Complete source for the guide https://www.revitapp.com/learn/grids-to-2d/
---

# Grids to 2D in the active view

## 1. Task
Moving a grid end changes it in every view while it has 3D (model) extents. This command switches both ends of every grid
in the active plan, section or elevation view to 2D (view-specific) extents so the ends can be adjusted in that view only.
Not for levels, and not for 3D views.

## 2. Inputs and outputs
- Input: the active view. Output: grid ends in that view set to `DatumExtentType.ViewSpecific`; a message with counts.

## 3. Revit concepts
- `DatumPlane.SetDatumExtentType(DatumEnds, View, DatumExtentType)`; switching Model to ViewSpecific starts with the same extents.
- `CanBeVisibleInView` checks orientation only; it does not detect hidden elements.
- Changes need an open transaction (this command uses one, named "Grids to 2D in active view").

## 4. Code
`src/GridsTo2D/GridsTo2DCommand.cs`, `GridsTo2D.csproj`, `GridsTo2D.addin`.

## Build and install
Prerequisites: Windows, Revit 2024 or later, the matching .NET SDK (Revit 2027: SDK 10.0.100).
1. From `src/GridsTo2D`: `dotnet build /p:RevitInstallDir="C:\Program Files\Autodesk\Revit 2027\"` (adjust path and year).
   For Revit 2024 also add `/p:RevitTargetFramework=net48`; for 2025 or 2026 without the .5 update `/p:RevitTargetFramework=net8.0-windows`.
   Without it the build succeeds, but Revit cannot load the DLL (see `docs/version-matrix.md`).
2. Edit the `.addin` file: set each `<Assembly>` to the full path of the built DLL (keep any `*.Core.dll` next to it),
   then copy the `.addin` to your per-user Addins folder (see `docs/local-setup.md`). Start Revit.
3. The command is under **Add-Ins > External Tools**.
If the build fails, start with the members listed under "Not confirmed" and fix them against the API reference for your version.

Installed and run this way on a small test model: Revit 2024.2 on 2026-12-25; 2025.5, 2026.5 and 2027.4 on 2026-12-28. Run it on a **copy** of a project first.
Revit asks about each unsigned add-in when it starts; check the location shown before you load it.

## Verify in Revit
1. Open a copy with several levels and grids; open one plan view; run the command.
2. Drag a grid end in this view; check another view: the grid must not have moved there.
3. Undo: one step reverts everything. Record the result and Revit build below, then set `verified_on`.

## Not confirmed (Autodesk pages read)
- Whether 3D views are accepted (skipped here). Workshared behaviour (grids owned by others).
- Whether `OfClass(typeof(Grid))` returns the members of a multi-segment grid individually.
- The first Revit version of each member (the 2026 and 2027 pages show no "since" line).

## Sources
- [DatumPlane.SetDatumExtentType, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/6509627e-dda7-4d3d-eddf-4ed462a1f68c.htm)
- [DatumExtentType, Revit 2026](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/7a968bc3-1860-6a8b-6f3a-2b23b80a56a5.htm)
