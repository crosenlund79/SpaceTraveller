# From Unity 2022.3.5f1 to 6000.7.0f1

Done between M007 and M008, on its own branch, without any change to the game itself.

**Why.** The project was created from the 2022.3 template on the first day; no reason was ever written down. All other FrogBox projects use
6000.7. Version 2022.3.5f1 also predates Unity's fix for CVE-2025-59489.

**M007 stays as it was.** Tag `m007`, its branch and its release are untouched. Going back means checking out the tag; building it again
needs Unity 2022.3.5f1.

## What changed

| | Before | Now |
| --- | --- | --- |
| Editor | 2022.3.5f1 | 6000.7.0f1 |
| URP / Burst / uGUI / Test Framework | 14.0.8 / 1.8.7 / 1.0.0 / 1.1.33 | 17.7.0 / 2.0.0 / 2.7.0 / 1.9.0 |
| Packages removed, all unused | | VR module (no longer exists), Collaborate, VS Code, TextMeshPro, Timeline, Visual Scripting |
| Graphics API on Windows | Direct3D 11 (default) | Direct3D 11, set by `ProjectData.PlayerDefaults` |
| C# | | three outdated calls replaced; `Physics.autoSyncTransforms` was already off in the project settings |

Tooling: `package.py` also leaves out Unity 6's `..._BackUpThisFolder_ButDontShipItWithYourGame`; `unity.ps1` prints package errors;
`release-check.sh` refuses to start without the recordings, which are not in Git.
Settings and data files were rewritten by the new version. Differences are format only: line breaks, new fields with their defaults.

## Why Direct3D 11

Unity 6 would choose 12. One benchmark run each on an RTX 3070 Ti: with 12, light scenes were up to 27 % slower than M007; with 11 the
game was as fast as M007 or faster in 36 of 39 scenes, and at most 3 % slower in the others.

## Checked

First on a scratch copy, against the released M007 build on the same computer: 157 rule tests, 227 of 227 checks in simulated playtests
with both versions, 54 pairs of pictures (median difference 0.26 of 255), and 44 of 44 benchmark checks.

Then on this branch, with targeted tests only: 159 rule tests; the playtests `play`, `work`, `stealth:retrieval`,
`combat:traffic,bounty,duel,run,npc` and `saves` in simulated time, 152 checks, none failed; Direct3D 11 confirmed in the player's log.

**Saved games.** Five games written by the M007 release are kept in `Tools/saves/m007`. The new playtest `saves` loads each one, compares it
with the file, flies, saves and reads it again. A copy of a real player's game passed as well. The format has not changed.

**Not checked here:** a weak laptop graphics card, sound with the real recordings, and the full release check. Those belong to M008.

## Known and left alone

`HsLighting.hlsl` uses two URP lighting functions that are deprecated but still supplied (`GetMainLight` and `GetAdditionalLight` with a
shadow mask). They must be replaced before a later URP drops them.

