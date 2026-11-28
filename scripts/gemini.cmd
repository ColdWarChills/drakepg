@echo off
rem Hand work to Gemini through Google's Antigravity CLI (agy). The work, the usage notes and the standing rules are in
rem scripts\gemini.mjs. Gemini CLI no longer serves personal Google accounts (2026-06-18); agy does. Signed in on the
rem designer's PC 2026-11-26.
rem
rem   scripts\gemini.cmd ask <brief.md> [model]       (old form, still fine: scripts\gemini.cmd <brief.md> [model])
rem   scripts\gemini.cmd review [<git range>] [--focus "<text>"]
rem   scripts\gemini.cmd tips <file> [<file> ...] [--ask "<text>"]
rem   scripts\gemini.cmd image <brief.md> [--ref <picture>]
rem   shared: --model <gemini-id> --out <folder> --dry
rem
rem Claude's own shell is sandboxed and can't see agy or its login: run this through the terminal panel
rem (run_in_terminal), then Read the .gemini.txt. Keep briefs outside the repo (the scratchpad). The agy log holds the
rem account email and is never written inside the repo. Never add --mode auto, accept-edits or
rem --dangerously-skip-permissions. The Unity MCP server is disabled in agy (agy mcp disable unityMCP).
node "%~dp0gemini.mjs" %*
