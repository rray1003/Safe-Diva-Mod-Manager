# AGENTS.md

AI coding agents working in this repo: follow these rules to save quota and avoid rework.

## Ponytail (write less)
- Before writing new code, check for an existing solution in this repo, the standard library, or a well-known package. Reuse first.
- Prefer the smallest change that fixes the problem. No speculative abstractions, no unrelated refactors.
- Do not rewrite working code for style. Match existing patterns.

## Graphify (read less)
- Before exploring the codebase, check for a Graphify map/graph output if present and use it to locate relevant files instead of scanning everything.
- Read only the files needed for the task. Do not dump whole directories into context.
- If no map exists and the task is large, build/update the map first, then work from it.

## Workflow
- Plan briefly, then implement in small steps. Verify with build/tests before claiming done.
- Work on a branch and open a PR. Do not commit directly to main.
- Report what was verified and what was not. Never claim tests pass without running them.
- This is a GPLv3 fork (TekkaGB DMM -> Enomoto -> rray1003). Keep license notices and credits intact.
