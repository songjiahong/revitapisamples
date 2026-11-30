# AI assets

Everything here helps an AI coding assistant write better Revit add-ins. Content follows the
[source policy](../docs/source-policy.md): Autodesk's official documentation first, nothing from memory.

| Folder | Purpose |
|---|---|
| [skills](skills) | Knowledge packs (Agent Skill style) that reference recipes by id |
| [memory](memory) | Project-memory templates (versions, target framework, safety rules) |
| [prompts](prompts) | Prompts that have been tested |
| [harness](harness) | Scripts for a local generate -> build -> deploy -> load -> run -> feed-back-errors loop (later) |
| [workspace-template](workspace-template) | The files the Revit AI Launcher writes into a user's project (rules for any AI tool, starter command, build settings) |
| [evals](evals) | Benchmark tasks and scoring, to compare an AI with and without these assets |
