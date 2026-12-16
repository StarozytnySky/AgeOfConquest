# 0.6.7.12 — Native Combat & World Effects

Base: 0.6.7.11. Source candidate; no final Classic acceptance. Exclusive reference: Celtic Kings: Rage of War.

## Authored work

- E01: separate visual duration for ordinary arrows (10 ticks) and fire arrows (11 ticks), derived from source 495/528 ms declarations at 20 ticks/s. Existing damage is resolved at the old action tick; siege trajectory and flight timing are still provisional.
- E02: all ordinary arrow variants are sampled using a deterministic cosmetic hash of fixed endpoints and event tick. The original variant-selection algorithm is unknown. Ranged parent class declares `building_projectile_class="Fire_Arrow"`; structure attack presentation uses it. No combat balance changes.
- E03/E04: local fidelity exporter now decodes 22 additional effects. 20 type-5 direct-color clips and two indexed clips, 272 total image frames (232 type-5). The two damage effects contain three intentionally empty boundary records excluded from positive XML timeline rows. Strict decode accepts only expected header, boundary and grid shape. Original Gule shadow has six frames matching the stone's source timeline. Effect event binding: Heal (actual health increase), Teach (actual experience gain), SiegeExplosion (current impact), Damage1 (mushroom/concentration), Damage2 (horn), Lightning (boar tooth), Lightning2 (Finger of Death at selection before its existing five-second delayed damage). The generic heal path also covers existing healing abilities/items. Native target attachment and exact compositing are unverified: type-5 art uses a provisional additive preview, indexed explosion ordinary alpha.
- E05: raw comparison gallery exposes the 22 clips, including ambient fire/smoke, chimney, fog and water steps. Audit of 22 strategic map object lists found no direct effect-class placements from this catalog. No invented ambient emission conditions, bag/exclamation animation or missing ritual triggers.
- E06: match-owned optional fixed ring of 4,096 effects, two-second retention, oldest-first drop counter, no headless allocation, visibility checks on record and draw, no per-effect GameObjects. Separate 32 MiB resident effect atlas budget. Capture and benchmark expose submitted sprites, event count and drop count. Bounds are source design, not measured 20k performance.

## Native timeline discrepancies

| Effect | XML duration ms | Positive-frame sum ms |
| --- | ---: | ---: |
| SiegeExplosion | 1400 | 1600 |
| SiegeFire | 3300 | 3200 |
| SiegeSmoke | 1600 | 1800 |
| DeathMagic2 | 1200 | 1800 |

The exported descriptors preserve the positive frame sum and the evidence records both values; the native engine's resolution of these inconsistencies is unknown.

## Rebuild local art

The old fidelity pack remains readable but lacks the new effects and siege shadow. Regenerate only that pack; other art remains compatible. Move old pack to a unique backup location (exporter refuses to overwrite an existing output).

```powershell
$ck = "D:\\Steam\\steamapps\\common\\CK_RageOfWar"
if (Test-Path "LocalClassicArt/fidelity") {
    Move-Item "LocalClassicArt/fidelity" "LocalClassicArt/fidelity-0.6.7.11"
}
py -3 tools/prepare-ck-fidelity-art.py --source "$ck" --output "LocalClassicArt/fidelity"
py -3 tools/verify-ck-fidelity-art.py --pack "LocalClassicArt/fidelity"
```

## Verification

- 190/190 Python tests across 21 suites (four new cases); Pillow-dependent tests executed with the actual installed Pillow path. Full source fidelity export succeeded with 42 body IDs, 62 body atlases, 49 shadow clips, 111 HUD textures and no unmatched shadow clips. All full-pack descriptor/hash/atlas validation passed.
- Independently parsed external RLE rows and compared all 272 new body crops and six Gule shadow crops byte-for-byte; no mismatch. RGB555 expansion matches decoded samples, not native blending.
- Eight NUnit cases authored, not run. No Unity or .NET compiler available. No paired native gameplay, shader, fog privacy, effect lifetime or 20k performance claim. Existing map/unit blockers retained, Random Map unchanged, Adventure deferred, Remastered HD blocked.
- Next implementation: 0.6.7.13 Native Contextual HUD & Input. All E01–E06 remain partial; 0 accepted / 23 partial / 13 other open of 36.

Original art is local only and is not included in release archives.
