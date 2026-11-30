# api-ledger

Which Revit API types and members exist in which version. Python 3, standard library only.

    python3 tools/api-ledger/api_ledger.py fetch                      # download the per-version indexes (cached in .cache/)
    python3 tools/api-ledger/api_ledger.py summary                    # size of the API per version and what changed
    python3 tools/api-ledger/api_ledger.py member ElementId.IntegerValue
    python3 tools/api-ledger/api_ledger.py check legacy/revit2017-2018 --from 2018.2 --to 2027

Data comes from revitapidocs.com's per-version namespace index. That site is an **unofficial** mirror of Autodesk's
API reference: use it to find and compare, then confirm on an official Autodesk page before a recipe states a fact
([source policy](../../docs/source-policy.md)). Read the "blind spots" at the top of `api_ledger.py` before
trusting a clean result. Findings so far: [docs/api-changes.md](../../docs/api-changes.md).
