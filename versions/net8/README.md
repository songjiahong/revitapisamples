# versions/net8

Applies to: Revit 2025 and 2026 initial releases
Runtime (per Autodesk): .NET 8

Target framework: `net8.0-windows` (the recipes compile against `RevitAPI.dll` 25.1 and 26.0; not run there, no Revit without the .5
update was available). It does not compile against 2025.5 or 2026.5; use [net10](../net10/README.md) there. Add-ins already built
for .NET 8 did load and run in 2025.5 and 2026.5 in our test.

Status: placeholder. Shared build props will be added here once verified.
See [docs/version-matrix.md](../../docs/version-matrix.md).
