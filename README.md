# Revit API Samples and AI Recipes

Practical recipes for building Autodesk Revit add-ins, and the knowledge an AI assistant needs to write them well.
Covers **all Revit products** (Architecture, Structure, MEP), not only MEP.

> Status: restructuring in progress. The original samples are preserved in [`legacy/`](legacy). The recipes
> have been installed and run in Revit 2024.2, 2025.5, 2026.5 and 2027.4 on a small test model only; each `RECIPE.md` states what was tested.

## Layout

| Path | What it is |
|---|---|
| [`recipes/`](recipes) | One task per folder: code, explanation, tests. Grouped by Revit functional area |
| [`versions/`](versions) | Anything that depends on the Revit version (.NET Framework / .NET 8 / .NET 10) |
| [`ai/`](ai) | Skills, memory templates, prompts, harness, evals for AI assistants |
| [`shared/`](shared) | Shared source code |
| [`tests/`](tests) | Shared test infrastructure |
| [`docs/`](docs) | Version matrix, source policy, local setup, licensing note |
| [`legacy/`](legacy) | The original Revit 2017/2018 samples, kept as-is |

## Start here
- Versions and runtimes: [docs/version-matrix.md](docs/version-matrix.md)
- Build setup (the Revit API is referenced from your local install): [docs/local-setup.md](docs/local-setup.md)
- Contribute a recipe: [CONTRIBUTING.md](CONTRIBUTING.md)

Autodesk's binaries are never stored in this repository. License: MIT (code written here only).
