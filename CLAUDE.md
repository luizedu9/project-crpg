# Project CRPG — start here

Turn-based tactical CRPG: Godot 4.7 .NET, C# 12 / .NET 8. Rules engine in `src/Crpg.Core` (pure C#), Godot side in
`game/`, content in `content/*.tres`, tests in `tests/Crpg.Core.Tests`.

## Reading (keep context small)
1. `docs/CODEMAP.md` → then only the `README.md` of the folder you'll touch.
2. Rules: `docs/PROJECT_SPEC.md` §3 (read only the section you need; attributes §3.2, inventory §3.12) and
   `docs/MAGIC_SPEC.md`. Rules there are exact; the code follows them.
3. Open a `.cs` file only to change it or when its README isn't enough. Read file ranges, not whole files.

## Commands
- Build: `dotnet build` — must have **zero warnings**.
- Test: `dotnet test tests/Crpg.Core.Tests/Crpg.Core.Tests.csproj` (includes DocsCoverageTests: every code folder has a
  README listing each `.cs`; `docs/CODEMAP.md` lists every folder).
- Godot: `C:\Users\Luiz Eduardo\Documents\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe`.
  Headless battle: `--headless --path . --quit-after 30000 -- --encounter=res://content/encounters/goblin_ambush.tres --players-ai`.
  **Never edit `content/settings/battle_settings.tres` for a test run** — use these overrides (`game/Battle/RunOverrides.cs`).
- **Never open the game window in an agent task.** Every Godot run is `--headless` (with `--quit-after` so it ends by
  itself) — no windowed runs, screenshots or `--write-movie` captures; they pop up on the user's screen and wait. Visual
  checks go in a checklist for the user.

## Working rules
- The user writes in English (sometimes Portuguese); reply in their language, briefly.
- Commit **only when asked**. Message: detailed summary, ends with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; write it to a scratchpad file and `git commit -F`.
- Big features: the user often wants a short design doc first; answer design questions before coding.
- Keep READMEs in sync with code (coverage test). Update a spec only for rule changes, and only the affected lines.
- Manual checks go in `docs/checklists/M*.md` (the user ticks them). Skip optional verification (screenshots, long
  headless runs) unless the change is risky or the user asks.
- Multi-line edits via Python: write the script to a file in the scratchpad (bash heredocs break on quotes and turn
  `\n` into newlines).
- Don't add features not asked for; suggest them at the end.
