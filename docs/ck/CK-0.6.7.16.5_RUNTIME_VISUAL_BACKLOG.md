# 0.6.7.16.5 — Runtime Actions & Native HUD Preview

Base: 0.6.7.16.4. Candidate, not an accepted Classic release.

## Implemented

- Source-backed action selection for visible arrived local ritual casters and active global contributors, with matching body and shadow clips; an idle Viking Lord performing an uncontested capture selects its recovered taunt. Do not alter ritual costs, health pulses, movement or capture rules. Phase follows the local plan, global duration or existing loyalty interval; exact source animation dispatch/pause timing remains unresolved. Seven extra bird clips remain gallery-only.
- AAF source decoder validates bitmap bounds, indexed coverage (eight levels), glyph dimensions, 256-entry width and character mapping tables, and printable ASCII. Eleven atlases, 2454 glyphs and 513408 pixels, exported locally. All 381 previous HUD PNGs are byte-identical; current HUD has 392 PNGs. Runtime validates descriptors, hashes and atlas limits. Original font binaries and extracted graphics are not distributed.
- Original source interface declares `Fonts/Tahoma14b.apf`, not present in the recovered font set. Optional selected-title preview uses MSSans14 AAF, with fallback for non-ASCII, missing or overflowing text. Separate optional cursor preview uses recovered AROW.CUR and SWARD.CUR hotspots (0,0), only explicit attack targeting selects sword; reset on pause, focus loss, disable or destruction. Neither option is enabled by default; exact IDC mapping is unresolved.
- Source mist, possess and mass-healing command icons now used for the corresponding existing commands. Unresolved icon mappings retain text. No change to the authoritative item or spell commands.

## Source audit / still open

- Vegetation/crop declarations contain 13 steps for 11 frames and timing inconsistent with the declared cycle; do not activate a guessed ping-pong sequence.
- Source fire and chimney smoke classes exist; direct instances not found in the 22 audited maps. Exact emitter activation, intervals, and damage linkage not established. Wreck reflections and animated shadows require correct layer composition. Item script HERO_GETITEMS.VS approaches the holder before OpenItemHolder; exact animation state/close trigger unresolved.
- Static collision removal stays blocked by the previous overlapping-claim audit. No change to map admission, static walkability bits, AI, starter armies or the two missing global rituals.

## Verification

241/241 Python tests in 27 suites passed; source HUD export completed, previous PNGs compared byte-for-byte. Two new NUnit cases authored and existing ritual fixture strengthened; no Unity or .NET compiler available. No render, input, font alignment, GPU or final acceptance evidence. The 8 strict and 3 opt-in experimental authored previews are unchanged, 11 scenarios remain blocked. All 36 visual acceptance gates remain open.

## Owner update

Close Unity, set `$ck` to the actual original game directory, then run:

```powershell
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack hud --pack fidelity
py -3 tools/run-classic-acceptance.py --tests-only
```

Fidelity shares the modified HUD exporter dependency; its body/shadow content did not change. If the preceding release's seasonal packs were not updated, apply those updates too. In settings, optionally enable Experimental original cursor and Experimental original title font; compare the HUD font gallery, ritual states and capture animation to the original. Do not record visual acceptance until real runtime tests and matched source observations pass.
