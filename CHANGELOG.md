# Changelog

## v1.0.1 — 2026-12-19

- Fixed success result for game version 1.20.010: force `MiniGameContent.Result.good` (3)
  instead of `excellent` (4).
- Why: in 1.20.010 the native `getFieldAtPosition` only returns `good` or `bad`.
  `excellent` still exists in the enum, but the minigame listeners have no success
  branch for it — for example the bin QTE treats 4 as a no-op/default branch.
- Verified in-game on `Hobo: Tough Life 1.20.010_0306142909` (Steam, IL2CPP):
  log showed `First QTE judgement forced to Good (success)` and the QTE passed.
- Added placeholder-free project defaults and a `build.ps1` helper that locates
  the Steam installation and the user's BepInEx directory.

## v1.0.0 — 2026-12-19

- Initial Harmony prefix patch on `UI.MiniGameFieldGenerator.getFieldAtPosition(int)`.
- Added config (`Enabled`, `ToggleKey`, default `F8`) and runtime hotkey toggling.
- Not effective in 1.20.010 because it returned the obsolete `excellent` value.
