# Legacy samples

`revit2017-2018/` contains the original nine samples, kept as they were for history and attribution. They were
written for Revit 2017/2018 (.NET Framework 4.6, old-style projects) as companions to a Revit API book.

They are **not** recommended patterns for current Revit versions and are **not** fed to AI knowledge packs.
Modernised, verified versions are being moved into [`recipes/`](../recipes) one at a time.

Build note: the projects reference the Revit API from your local installation via `RevitInstallDir`
(see [docs/local-setup.md](../docs/local-setup.md)). `Thirdparty/RevitApp.com/RAPWPF.dll` is a small binary-only
helper (source not in this repository).
