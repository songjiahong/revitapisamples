# Contributing

1. Pick a topic under [`recipes/`](recipes) and copy [`recipes/_template/RECIPE.md`](recipes/_template/RECIPE.md).
2. Fill in every metadata field; use `unknown` rather than guessing.
3. Cite Autodesk's official documentation for every version or API-behaviour claim ([source policy](docs/source-policy.md)).
4. Start at `status: draft`. Move to `reviewed` after checking against the official documentation, and to
   `verified-in-revit` only after running the recipe's *Verify* steps in real Revit and recording the build number.
5. Put logic that does not need Revit into a plain class and unit-test it.
6. Never commit Autodesk binaries ([licensing note](docs/licensing-note.md)).
