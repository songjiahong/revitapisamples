# Recipes

A recipe is one self-contained task: code (`src/`), explanation (`RECIPE.md`) and tests (`tests/`) side by side.
Recipes are grouped by **Revit functional area**, not by Revit product, because Architecture, Structure and MEP
share most capabilities. Which products a recipe is relevant to is declared in `revit_products`.

- Template: [`_template/RECIPE.md`](_template/RECIPE.md)
- Validation levels: `draft` (written, not checked) -> `reviewed` (checked against Autodesk's official
  documentation) -> `verified-in-revit` (run in real Revit following the recipe's Verify steps; build number recorded).
- The AI knowledge packs in [`ai/skills`](../ai/skills) only reference recipes at `reviewed` or above.

## Topics

| Topic | Scope |
|---|---|
| [core](core) | Collectors, transactions, parameters, units, selection, geometry basics |
| [ui](ui) | Ribbon, WPF, modeless windows, ExternalEvent, dockable panes |
| [architecture](architecture) | Rooms, walls, floors, doors/windows, levels, grids, views and sheets |
| [structure](structure) | Framing, foundations, rebar, analytical model |
| [mep](mep) | Systems, ducts/pipes/trays/conduits, connectors, hangers, openings |
| [families](families) | Load, edit, export families; types and parameters |
| [documentation](documentation) | Dimensions, tags, annotations, schedules |
| [data-io](data-io) | Parameter export/import, CSV/Excel, FBX/IFC |
| [project](project) | Worksharing, links, batch processing of external files |

## Migration backlog (from `legacy/revit2017-2018`)

None of these has been modernised or verified yet. Order is a suggestion: short, read-only or low-impact first.

| Legacy sample | Planned recipe | Notes |
|---|---|---|
| 2.2.ExportImport | [`data-io/export-parameters-csv`](data-io/export-parameters-csv/RECIPE.md) | **First recipe, status `draft`**: core logic unit-tested, Revit side not built or run yet |
| 1.9.RoomNumbering | `architecture/room-numbering-by-level` | Numbering logic is unit-testable |
| 2.3.FamilyLoader | `families/load-family-symbol` | Remove hard-coded path and type name |
| 1.7.GridCreation | `architecture/create-grids` | Units, grid naming, culture-safe parsing |
| 1.8.BatchFamilyExport | `families/export-families` | File-name sanitising, accurate counts |
| 1.5 / 1.10 BatchUpgrader | `project/batch-upgrade-files` + `ui/ribbon-button` | 1.10 differs from 1.5 only by the ribbon |
| 1.6.FBXExporter | `data-io/batch-export-fbx` | Check the export result |
| 2.1.ElementSearch | `ui/modeless-search` | Modeless window and returning to the main thread |

Not covered by any legacy sample and worth adding: MEP curves and connectors, writing parameters, unit conversion,
ExternalEvent, failure handling, worksharing and links, dimensions/tags, openings, hanger placement, selection
filters, dockable panes, schedules.
