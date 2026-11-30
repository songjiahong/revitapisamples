# API changes between Revit versions

Generated with [`tools/api-ledger`](../tools/api-ledger) on 2026-11-30 from the per-version index published by
revitapidocs.com, an **unofficial** mirror of Autodesk's API reference. Treat everything here as a lead to confirm
on an official Autodesk page, not as a fact a recipe may state.

## Coverage
- Indexes for 2015, 2016, 2017, 2017.1, 2018, 2018.2, 2019, 2020, 2022, 2023, 2024, 2025, 2025.3, 2026 and 2027.
  **2021 is not available** (the index returns 404), so the 2020 -> 2022 step is two releases wide.
- The 2027 page of one type that was opened showed assembly version 26.0.4.0 in its header. Whether the mirror's 2027
  pages are fully current has not been checked.

## Size of the API per version (declared types / members)
2015: 2085 / 12195 | 2018.2: 2371 / 14131 | 2020: 2429 / 14526 | 2022: 2533 / 19635 | 2024: 2639 / 20339 |
2025: 2686 / 20207 | 2026: 2724 / 20656 | 2027: 2772 / 21210.
The jump in 2022 is mostly new static members on `ParameterTypeId`, `SymbolTypeId`, `UnitTypeId`, `SpecTypeId`
and `GroupTypeId` (about 4,300 of the ~5,100 added), not thousands of new features.
Between consecutive versions the index shows removals every time (for example 2024 -> 2025: 891 members removed;
2026 -> 2027: 224 members removed and 25 types removed).

## A confirmed break: `ElementId.IntegerValue`
| Version | `IntegerValue` | `Value` |
|---|---|---|
| 2015 - 2023 | present | absent |
| 2024, 2025, 2025.3 | present | present |
| **2026, 2027** | **absent** | present |

Official support for this:
- [What's New in the Revit 2024 API](https://blog.autodesk.io/whats-new-in-the-revit-2024-api/) lists `IntegerValue`
  as deprecated and replaced by `Value` (64-bit).
- The [ElementId class in the Revit 2026 reference](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/44f3f7b1-3229-3404-93c9-dc5e70337dd6.htm)
  lists `Value` and no `IntegerValue`.

Consequence: code that uses `ElementId.IntegerValue` does not compile against Revit 2026 or later. Revit 2026.5 is
the .NET 10 update of the 2026 line, so this also applies there.

## Legacy samples checked against 2018.2 -> 2027 (by name)
Run: `python3 tools/api-ledger/api_ledger.py check legacy/revit2017-2018`

| Sample | Finding |
|---|---|
| 2.1.ElementSearch | `ElementId.IntegerValue` |
| 2.2.ExportImport | `ElementId.IntegerValue` (fixed in the new `export-parameters-csv` recipe); `Panel.Parameter` is a false positive |
| the other seven | nothing found by this method |

**Do not read "nothing found" as "compiles".** The method cannot see:
- changed method overloads (one index node per method name);
- enumeration values (`BuiltInCategory`, `StorageType`, `ViewFamily`, `DisplayStyle`, ...: no member nodes in the index);
- members that moved to a base class;
- behaviour changes and `[Obsolete]` marks.

Much of what stops these samples from building today is probably **not** the Revit API at all but the project: old-style
`.csproj`, .NET Framework 4.6, WinForms `FolderBrowserDialog`, and `Thirdparty` references. That is untested.

## How to go further
- The per-type pages on revitapidocs.com are static HTML (about 40 KB each), so a handful of pages per recipe can be read
  to check overloads and enum values. Crawling the whole site (tens of thousands of pages) is not needed: the index already
  gives the complete member list per version, and it would put needless load on a third-party site.
- The authoritative and exact source for a given version is the `RevitAPI.dll` and its XML documentation on a machine with
  that Revit installed. Autodesk's [dll2llm](https://github.com/autodesk-platform-services/dll2llm) generates a skill from it.
- Compiling a recipe against the real DLL on Windows is the final test.
