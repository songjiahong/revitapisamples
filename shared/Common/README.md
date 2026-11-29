# Shared code

Common code reused across recipes.

## RAPWPF

Source of the small WPF helper library that four legacy samples (1.5, 1.6, 1.8, 1.10) previously used as a
binary-only `RAPWPF.dll`. It is copied unchanged from the author's private library; nothing else from that library
is included.

| File | What it provides |
|---|---|
| `WpfApplication.cs` | `DoEvents()`: pumps a nested message loop so a progress bar can repaint during a long loop on the UI thread |
| `NotifyObjectBase.cs` | `INotifyPropertyChanged` base class with `OnPropertyChanged` and a reflection-based `SetProperty` |
| `BooleanConverter.cs` | Generic `BooleanConverter<T>` plus `BooleanToVisibilityConverter` and `BooleanToBrushConverter` |
| `VisualHelper.cs` | Find an ancestor of a given type in the visual tree; hit-test helper |

Notes:
- The project is an old-style library targeting .NET Framework 4.8 (as in the source). It has **not** been built
  in this repository yet, and nothing here is verified against current Revit versions.
- `DoEvents()` runs the UI loop inside a long operation. Recipes should prefer not to block the UI thread at
  all; treat this as legacy behaviour.
- The legacy projects still reference the old binary at `legacy/revit2017-2018/Thirdparty/RevitApp.com/RAPWPF.dll`.
  Switching them to a project reference to this source (and then deleting the binary) is a possible follow-up.
- Assembly metadata still says "Copyright (c) revitapp.com 2017"; the code in this repository is MIT-licensed
  (see the root `LICENSE`).
