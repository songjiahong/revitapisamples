# Source policy

- **Technical facts come from Autodesk's official documentation** (help.autodesk.com, aps.autodesk.com,
  Autodesk's developer blog). Every version, runtime, install-location or API-behaviour statement in a recipe,
  skill or doc must point to an official page.
- Community posts and third-party sites may be listed as *unofficial* background only. If they conflict with
  Autodesk, Autodesk wins.
- If Autodesk's documentation does not say it, write "not documented by Autodesk" instead of filling the gap
  from memory.
- Unofficial mirrors such as revitapidocs.com may be used to **locate and compare** API members across versions
  (see [api-changes.md](api-changes.md)), but a recipe may only state a fact that is confirmed on an official Autodesk
  page or in the installed `RevitAPI.dll` / XML documentation.
- Pages often carry no date: record a **last-checked date** and the **Revit version** next to every fact.
- Code is only `verified-in-revit` after it has been run in real Revit and the build number recorded.
