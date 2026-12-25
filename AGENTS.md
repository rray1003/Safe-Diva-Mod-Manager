# AGENTS.md

AI coding agents working in this repo: follow these rules to save quota and avoid rework.

## Ponytail (write less)
- Before writing new code, check for an existing solution in this repo, the standard library, or a well-known package. Reuse first.
- Prefer the smallest change that fixes the problem. No speculative abstractions, no unrelated refactors.
- Do not rewrite working code for style. Match existing patterns.

## Graphify (read less)
- Before exploring the codebase, check for a Graphify map/graph output if present and use it to locate relevant files instead of scanning everything.
- Read only the files needed for the task. Do not dump whole directories into context.
- Treat maps as hints and verify against current source. If missing or stale, use targeted searches (rg or git grep). For large tasks, optionally refresh a map if Graphify is available and writes are allowed. Keep generated maps in graphify-out/ outside dmm/ so they stay out of the source ZIP.

## Workflow
- Plan briefly, then implement in small steps. Follow BUILD.md for Windows x64 (.NET 10 SDK, Inno Setup 6) and run checks appropriate to the change.
- For production use Build.ps1 without MODE_TESTS. Never distribute QA builds.
- For QA follow BUILD.md: publish with MODE_TESTS, run qa/DivaModManager.exe in isolation, check individual results and require qa/qa.txt to end in DONE. Use --speed for transfer changes.
- Work on a branch and open a PR. Do not commit directly to main.
- Report what was verified and what was not. Never claim tests pass without running them.
- This is a GPLv3 fork (TekkaGB DMM -> Enomoto -> rray1003). Preserve credits, license notices and modification dates. Document new changes and dates. For redistribution include corresponding source and build scripts, and review THIRD_PARTY.md and notices/ when changing dependencies (README.md, LICENSE, dmm/LICENSE).
