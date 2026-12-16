# 0.6.7.16.27.1 — Unity Startup Hotfix

Base: 0.6.7.16.27. No new milestone or acceptance gate is closed.

Unity startup hotfix: select the new Input System only (existing package), move runtime IMGUI gallery click handling to Mouse.current, retain UI Toolkit battle input. Normalize empty optional JsonUtility HUD metadata and report the exact failing entry/field without relaxing resource budgets or hash checks. A fresh source HUD export (452 entries) passes offline dimension, SHA-256 and font checks; the user's actual manifest and Unity deserialization were not available. On X marks the spot, the 173 previously unbound records include 144 intentional static/visual-only objects, 26 owner-15 military guards, two Witch huts and one Deer. Add bounded independent guard previews with original position/class/owner and level-derived health, expand hut access to 1250 mm, and allow one-cell wildlife correction without clearing source pass bits. Predicted coverage 344 simulated, 144 static/visual-only, zero missing on this map; runtime verification remains open. Guard targeting/retaliation is provisional (stationary, no explicit attack order, no full native AI, no XP award or full attack timing). No new playable faction. New generated matches prefer fewer balance warnings among up to four deterministic candidates; exact-seed API and fidelity/stress modes retain original policy, and remaining real warnings remain visible. Seed 1729 may change; its final warning count is not verified. 336/336 Python tests (39 suites); 11 new NUnit cases authored, not run. Unity/.NET and 20k acceptance unavailable; no acceptance gate closed. This is a hotfix only; 0.6.7.16.28 remains pending.

## Verification on the target machine

1. Close Unity and apply the update.
2. Restart Unity, confirm Active Input Handling = Input System Package (New), and test gameplay and gallery mouse controls.
3. Check `hud/hud.json` through the local art verifier; regenerate only HUD if required.
4. Launch X marks the spot; inspect the new simulation/static/missing binding counts. Verify owner-15 guards, all huts and the Deer visually and in gameplay.
5. Start the generated game with requested seed 1729; record effective seed and remaining balance warnings. Verify exact-seed fidelity/stress fixtures unchanged.
6. Run `py -3 tools/run-classic-acceptance.py --tests-only`.

Offline evidence: the source map contains 488 objects. Of the 173 previously unbound objects, 26 have explicit owner 15 (14 GArcher, 3 GVikingLord, 9 GWFighter), two Witch huts require roughly 884 mm to reach a free cell center, and one Deer has an adjacent free cell at about 177 mm. No original media included in the release. The source export HUD has 452 entries with 1,922,755 non-font pixels and 513,408 font pixels. The loader's normalization addresses a plausible serializer discrepancy; the exact user's manifest was not supplied. The remaining 144 records are visual-only/static collision records, not missing gameplay entities.
