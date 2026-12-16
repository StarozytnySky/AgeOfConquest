# Age of Conquest 0.6.7.16.27 — Classic missing mechanics & audio

Baseline: 0.6.7.16.26. Exclusive reference: original Celtic Kings: Rage of War.

## Implementation

Starvation is now an executable, explicitly provisional Stonehenge ritual: three mages, source-script two-second pulses and 300-second deadline, with a provisional flat 20-food drain from all settlement stocks and living mule cargo (not personal food, gold or ship cargo). The native decrement is not disclosed; the manual instead gives five-second pulses over 120 seconds. The 150-command ledger now has 147 partial core commands, one missing core command (Teuton Uprising), and two deferred Adventure commands. The audio pack adds 30 decoded samples (241 total, 63 groups, 67 inherited class bindings), including the exact PCM WAV ambience and source Microsoft ADPCM click decoded against FFmpeg, and ten byte-identical Ogg Vorbis music tracks. All 211 prior PCM payloads are unchanged. Playback candidates include seasonal land/sea ambience, bounded UI feedback, committed gate/item/catapult-rotation sounds and one locally verified streamed music track at a time; forest/plain primary WAV lists are identical, and source ambient weights sum to 70/80 so unassigned probability is treated as silence. Camera-center water classification, retry cadence, mixing and music order are implementation choices, not decoded native dispatch. The optional pack retains six unresolved source references, exports Fire for future use, and does not include absent secondary ambient Ogg files. No original media is redistributed. 336/336 Python tests in 39 suites; nine additional NUnit cases authored, not executed (one obsolete missing-ritual test case removed). Unity/.NET/shader compilation, playback, paired runtime acceptance and 20k benchmark remain unavailable. Map admission unchanged; Adventure deferred, HD blocked; no acceptance gate closed.

## Gameplay

- Starvation uses the existing global ritual lifecycle and stable eligible mage selection, with three required mages, an immediate pulse and subsequent pulses every 40 simulation ticks, expiring at 6000 ticks. Existing cancellation and final sacrifice semantics retained.
- Source `STONEHENGE_STARVATION.VS` delegates to `GlobalSpellStart(2, player)`; `STONEHENGE_WAIT_FOR_FINISH_SACRIFICE.VS` calls `Starvation()` every 2000 ms; `VXCONST.INI` specifies 300 seconds. The manual describes settlement/mule food reduction every five seconds for two minutes. Neither discloses the drain amount.
- Design decision: enable a playable candidate with a flat provisional drain of 20 per pulse, floor zero, all settlements and living mules including the caster's side. Mark it `Starvation (preview)` in HUD; this is not a native balance claim. No other inventory or population changes.
- Teuton Uprising remains disabled: the source supplies ten mages, a 300-second ritual, twenty spawned Teutons and a native completion call, but the actual settlement raids, spawn distribution and ownership are not exposed. No artificial respawn substitution.

## Audio

- 241 sample payloads verified: 240 PCM WAV sample payloads directly against source WAV frames; one MS ADPCM UI click decoded to the declared 679 stereo frames and independently compared to FFmpeg.
- 211/211 historical PCM payloads byte-identical. Nine seasonal ambient groups, 22 original birds/wind/wave WAV files. Original forest/plain primary groups have identical variant lists. Source weights total 70/80%; the unused range is a silent draw, a provisional dispatch interpretation. Camera focus determines land/sea; unexplored center and strategic view are silent.
- 10 Ogg Vorbis music tracks (31,671,166 bytes; 2321.435442 seconds), byte-identical and codec/geometry verified using ffprobe. The archive has no game3.ogg. The exporter optionally reads `Music/game*.ogg`, and the audio-only source receipt tracks those files. Music is not copied into the distributed game source.
- One music source uses local file URI and Unity's built-in Ogg decoder with streamAudio, after length and SHA-256 checks; one active track/request at a time, failure skips only the affected track. Reset/pause/mute stops and releases it; resume advances the playlist. Actual playback and stream behavior require Unity verification.
- Five audio sources (voice, effects, ambient, UI, music). PCM cache remains 32 MiB/64 clips, individual raw PCM cap 8 MiB to fit long ambient sources. Shared bounded event buffer still 512, only observed committed effects. Gate/item/turn effects share the combat channel and can be dropped under load; no new authoritative state. Source Fire group is exported but not connected to a verified emission event.
- Secondary Sound* Ogg ambience is referenced by source XML but absent from the provided assets pack. Full native mixing, building ambience, selection sounds, fire/ritual effects and playback remain open. No synthesized replacements.

## Verification

- 336/336 Python tests in 39 suites. The mocked Unity and managed acceptance logs inside these tests do not represent actual Unity or .NET execution.
- Nine new NUnit cases (four starvation stock cases, one pulse lifecycle case, four ambient family cases), one obsolete missing-Starvation case removed. Not executed.
- Actual managed local audio update and independent verify succeeded against the supplied CK assets, including original Music directory. Both patch variants and complete/changed file ZIP archives verified separately.
- No runtime acceptance gate closed. Map admission unchanged (8 strict, 6 opt-in, 8 blocked); core gameplay is prioritized over scenario admission. C03 historical visual pipeline complete offline; 29 partial tasks, V01–V04 verification prepared, A06 deferred, V05 open. Remastered HD blocked; Adventure deferred.

## Run locally

Ensure `$ck` points to the original installation root (with assets.pak, data.pak, rle.mmp and optional Music directory).

```powershell
py -3 tools/manage-ck-local-art.py update --source "$ck" --pack audio
py -3 tools/manage-ck-local-art.py verify --source "$ck" --pack audio
py -3 tools/run-classic-acceptance.py --tests-only
```

In a normal match, test seasonal land and sea ambience, camera moves, HUD clicks, gate open/close, item pickup/drop/transfer, a turning catapult, playlist transitions, mute/pause/reset and the Starvation preview. Compare against original CK; report differences instead of declaring parity.
