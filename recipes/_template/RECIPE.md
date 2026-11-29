---
# ===== Recipe metadata. Fill every field; write `unknown` instead of guessing. =====
id: example-recipe-id                # lowercase-with-hyphens, unique across the repo
title: One sentence describing what this recipe does
status: draft                        # draft | reviewed | verified-in-revit
topic: core                          # core | ui | architecture | structure | mep | families | documentation | data-io | project
revit_products: [all]                # all | architecture | structure | mep (multiple allowed)
risk: read-only                      # read-only | modifies-model | modifies-files
applies_to:
  - revit: "2027"                    # a version or update number, e.g. "2026.5"
    runtime: ".NET 10"               # per docs/version-matrix.md
    target_framework: unknown        # keep `unknown` until Autodesk documents it
verified_on:                         # fill ONLY after running the Verify steps in real Revit
  revit_build: ""
  date: ""
  by: ""
last_checked: ""                     # last date checked against the official documentation
api_sources:                         # official pages only (help.autodesk.com / aps.autodesk.com)
  - ""
provenance:
  repo_path: ""                      # e.g. legacy/revit2017-2018/1.9.RoomNumbering
  note: ""
---

# Title

## 1. Task (when to use it)
One or two sentences. Say what the user wants to achieve and when NOT to use this recipe.

## 2. Inputs and outputs
- Input: what the user provides (selection, folder, parameters, ...)
- Output: what changes in the model or on disk

## 3. Revit concepts the AI must know
Short bullets about Revit behaviour that is easy to get wrong: internal units, what must run inside a
transaction, element ids, type vs. instance, view-specific elements, ...
Do not repeat the API reference; write only the behaviour that causes mistakes.

## 4. Minimal code pattern
The smallest working snippet, or a pointer into `src/`. Comments explain *why*, not *what*.

## 5. Known pitfalls
- Concrete problem observed (in the original code or in testing): symptom -> cause (if confirmed) -> fix

## 6. Safety
- Transaction style and rollback on failure
- Whether to test on a copy first
- Whether files are modified or overwritten; backup advice for batch operations on external files

## 7. How to verify in Revit (repeatable)
1. Setup: which sample model, which Revit version
2. Steps
3. Expected result (as specific as possible)
4. Where to look when it fails

> Do not set `status: verified-in-revit` until these steps have been run in real Revit and the build number recorded.

## 8. Unit tests
- Which pure-logic class is tested, where the tests live, which inputs are covered (edge cases, invalid input, locale)

## 9. Version notes
- Differences between versions (official statement + source)
- Where Autodesk's documentation is silent, say "not documented by Autodesk"

## 10. Sources
- Official documentation first; mark anything unofficial as "unofficial"

## 11. Provenance
- Original sample path and commit; change history (who, when, what)
