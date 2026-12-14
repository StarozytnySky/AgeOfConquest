#!/usr/bin/env python3
"""Export local CK command/death/attack PCM, preserving source class inheritance and weights."""
import argparse
import hashlib
import importlib.util
import io
import json
from pathlib import Path
import sys
import struct
import re
import wave
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("audio_ck", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)
ROLES = ("command", "die", "attack")
MAX_PCM_BYTES = 8 * 1024 * 1024
AMBIENT_GROUPS = tuple("Ambient" + terrain + season for terrain in ("Forest", "Plains", "Sea")
                       for season in ("Spring", "Autumn", "Winter"))
MAX_MUSIC_BYTES = 16 * 1024 * 1024
EXTRA_GROUPS = AMBIENT_GROUPS + ("CatapultRotate", "Fire", "GGateClose", "GGateOpen", "RGateClose",
                                "RGateOpen", "ItemDrop", "ItemGotFromHolder", "ItemPutInHolder",
                                "assets/sounds/ui/click.wav")


def source_key(value):
    return value.replace("/", "\\").upper()


def resolve_role(classes, name, role):
    """Resolve the nearest declared role; reject inheritance cycles."""
    seen = set()
    while name in classes:
        if name in seen:
            raise ValueError(f"Class inheritance cycle: {name}")
        seen.add(name)
        node = classes[name]
        for sounds in node.findall("sounds"):
            if role in sounds.attrib:
                return sounds.get(role)
        name = node.get("parent", "").lower()
    return None


def decode_pcm(raw):
    """Admit bounded original PCM16 WAV, preserving the interleaved sample bytes."""
    with wave.open(io.BytesIO(raw), "rb") as wav:
        channels, rate, frames = wav.getnchannels(), wav.getframerate(), wav.getnframes()
        if (channels not in (1, 2) or rate not in (22050, 44100) or wav.getsampwidth() != 2
                or frames <= 0 or frames * channels * 2 > MAX_PCM_BYTES):
            raise ValueError("Unsupported PCM geometry")
        pcm = wav.readframes(frames)
        if len(pcm) != frames * channels * 2:
            raise ValueError("Truncated PCM")
        return pcm, channels, rate, frames


def decode_ms_adpcm(raw):
    """Decode bounded Microsoft ADPCM WAV blocks to signed interleaved PCM16.
    Respect the fact sample count, and reject malformed headers or blocks.
    """
    if len(raw) < 12 or raw[:4] != b"RIFF" or raw[8:12] != b"WAVE":
        raise ValueError("Invalid ADPCM RIFF")
    if struct.unpack_from("<I",raw,4)[0] + 8 != len(raw):
        raise ValueError("Invalid ADPCM RIFF length")
    chunks = {}
    pos = 12
    while pos + 8 <= len(raw):
        kind, length = struct.unpack_from("<4sI", raw, pos)
        pos += 8
        if pos + length + (length & 1) > len(raw) or kind in chunks:
            raise ValueError("Invalid ADPCM chunk")
        chunks[kind] = raw[pos:pos + length]
        pos += length + (length & 1)
    fmt, fact, payload = (chunks.get(k, b"") for k in (b"fmt ", b"fact", b"data"))
    if len(fmt) < 22 or len(fact) < 4:
        raise ValueError("Missing ADPCM geometry")
    tag, channels, rate, _, block, bits, extra, samples, count = struct.unpack_from("<HHIIHHHHH", fmt)
    frames, = struct.unpack_from("<I", fact)
    if (tag != 2 or channels not in (1, 2) or rate not in (22050, 44100)
            or bits != 4 or block <= 7 * channels or extra < 4 + 4 * count
            or count < 1 or count > 32 or len(fmt) < 22 + 4 * count
            or samples != 2 + (block - 7 * channels) * 2 // channels
            or not payload or len(payload) % block
            or not 0 < frames * channels * 2 <= MAX_PCM_BYTES
            or not (len(payload) // block - 1) * samples < frames <= len(payload) // block * samples):
        raise ValueError("Unsupported ADPCM geometry")
    coefficients = [struct.unpack_from("<hh", fmt, 22 + i * 4) for i in range(count)]
    adaptation = (230, 230, 230, 230, 307, 409, 512, 614, 768, 614, 512, 409, 307, 230, 230, 230)
    pcm = bytearray()
    for offset in range(0, len(payload), block):
        predictors = payload[offset:offset + channels]
        if any(p >= count for p in predictors):
            raise ValueError("Invalid ADPCM predictor")
        delta = list(struct.unpack_from("<" + "h" * channels, payload, offset + channels))
        last = list(struct.unpack_from("<" + "h" * channels, payload, offset + 3 * channels))
        previous = list(struct.unpack_from("<" + "h" * channels, payload, offset + 5 * channels))
        if any(d < 16 for d in delta):
            raise ValueError("Invalid ADPCM delta")
        for value in previous + last:
            pcm.extend(struct.pack("<h", value))
        channel = 0
        for byte in payload[offset + 7 * channels:offset + block]:
            for code in (byte >> 4, byte & 15):
                c1, c2 = coefficients[predictors[channel]]
                prediction = last[channel] * c1 + previous[channel] * c2
                prediction = prediction // 256 if prediction >= 0 else -((-prediction) // 256)
                value = max(-32768, min(32767, prediction + (code if code < 8 else code - 16) * delta[channel]))
                pcm.extend(struct.pack("<h", value))
                previous[channel], last[channel] = last[channel], value
                delta[channel] = max(16, adaptation[code] * delta[channel] // 256)
                channel = (channel + 1) % channels
    return bytes(pcm[:frames * channels * 2]), channels, rate, frames


def sound_entries(data, reference):
    """Read declared weighted variants; do not repair unresolved source paths."""
    key = source_key(reference)
    if key.endswith(".WAV"):
        return [(key.removeprefix("ASSETS\\"), 100)]
    if not key.endswith(".XML"):
        key = "SOUND ENTITIES\\" + key + ".XML"
    else:
        key = key.removeprefix("DATA\\")
    node = ET.fromstring(data.read(key))
    return [(source_key(s.get("file", "")).removeprefix("ASSETS\\"), int(s.get("frequency", "0")))
            for s in node.findall(".//sound")]


def export(source, output):
    data = ck.Pack(source / "data.pak")
    assets = ck.Pack(source / "assets.pak")
    classes = {}
    for key in sorted(data.entries):
        if key.startswith("CLASSES\\") and key.endswith(".SC.XML"):
            node = ET.fromstring(data.read(key))
            if node.get("id"):
                classes[node.get("id").lower()] = node
    output.mkdir(parents=True, exist_ok=True)
    sounds, groups, bindings, unresolved, geometries = {}, {}, [], [], {}
    def load_group(reference):
        group = source_key(reference).lower()
        if group in groups:
            return group
        variants = []
        try:
            entries = sound_entries(data, reference)
        except (KeyError, ValueError, ET.ParseError) as error:
            entries = []
            unresolved.append(dict(reference=reference, reason=str(error)))
        for key, weight in entries:
            if not key or not 0 < weight <= 10000:
                unresolved.append(dict(reference=reference, source=key, reason="empty path or invalid weight"))
                continue
            try:
                if key not in sounds:
                    raw = assets.read(key)
                    if key == "SOUNDS\\UI\\CLICK.WAV":
                        pcm, channels, rate, frames = decode_ms_adpcm(raw)
                    else:
                        pcm, channels, rate, frames = decode_pcm(raw)
                    sha = hashlib.sha256(pcm).hexdigest()
                    ident = sha[:32]
                    geometry = (sha, channels, rate, frames)
                    if ident in geometries and geometries[ident] != geometry:
                        raise ValueError("Conflicting content-addressed PCM geometry")
                    geometries[ident] = geometry
                    (output / (ident + ".pcm")).write_bytes(pcm)
                    sounds[key] = dict(id=ident, source=key, sha256=sha, wavSha256=hashlib.sha256(raw).hexdigest(),
                                       channels=channels, rate=rate, frames=frames)
                variants.append(dict(id=sounds[key]["id"], weight=weight))
            except (KeyError, ValueError, EOFError, wave.Error) as error:
                unresolved.append(dict(reference=reference, source=key, reason=str(error)))
        groups[group] = variants
        return group

    for name in sorted(classes):
        binding = dict(id=name)
        for role in ROLES:
            reference = resolve_role(classes, name, role)
            if reference:
                group = load_group(reference)
                if groups[group]:
                    binding[role] = group
        if len(binding) > 1:
            bindings.append(binding)
    for reference in EXTRA_GROUPS:
        load_group(reference)
    music = []
    music_dir = source / "Music"
    if music_dir.is_dir():
        tracks = sorted((p for p in music_dir.iterdir() if re.fullmatch(r"game[0-9]+\.ogg",p.name,re.I)),
                        key=lambda p: int(p.stem[4:]))
        if len(tracks) > 16:
            raise ValueError("Too many original music tracks")
        track_ids = set()
        for track in tracks:
            if track.is_symlink() or not track.is_file() or not 0 < track.stat().st_size <= MAX_MUSIC_BYTES:
                raise ValueError("Invalid local music file")
            raw = track.read_bytes()
            if not raw.startswith(b"OggS"):
                raise ValueError("Invalid original Ogg track")
            sha = hashlib.sha256(raw).hexdigest()
            ident = sha[:32]
            if ident in track_ids:
                continue
            track_ids.add(ident)
            (output / ("music-" + ident + ".ogg")).write_bytes(raw)
            music.append(dict(id=ident, sha256=sha, bytes=len(raw), source=track.name))
    descriptor = dict(schema=1, music=music, clips=list({s["id"]:s for s in sounds.values()}.values()),
                      groups=[dict(id=k, variants=v) for k,v in sorted(groups.items()) if v],
                      bindings=bindings, unresolved=unresolved)
    (output / "audio.json").write_text(json.dumps(descriptor, indent=2) + "\n", encoding="utf-8")
    return descriptor


def verify(folder):
    """Independently verify every content-addressed PCM file and its descriptor references."""
    manifest = folder / "audio.json"
    if not 0 < manifest.stat().st_size <= 512 * 1024:
        raise ValueError("Invalid audio descriptor size")
    d = json.loads(manifest.read_text(encoding="utf-8"))
    if d.get("schema") != 1 or not 0 < len(d["clips"]) <= 512 or len(d["groups"]) > 256 or len(d["bindings"]) > 512:
        raise ValueError("Invalid audio descriptor")
    ids = set()
    for c in d["clips"]:
        ident, sha = c["id"], c["sha256"]
        if (len(ident) != 32 or len(sha) != 64 or not sha.startswith(ident)
                or any(ch not in "0123456789abcdef" for ch in sha) or ident in ids):
            raise ValueError("Invalid PCM identity")
        ids.add(ident)
        size = c["frames"] * c["channels"] * 2
        path = folder / (ident + ".pcm")
        if (c["channels"] not in (1, 2) or c["rate"] not in (22050, 44100)
                or not 0 < size <= MAX_PCM_BYTES or path.stat().st_size != size):
            raise ValueError("Invalid PCM geometry")
        if hashlib.sha256(path.read_bytes()).hexdigest() != sha:
            raise ValueError("PCM hash mismatch")
    group_ids = set()
    for g in d["groups"]:
        if not 0 < len(g["id"]) <= 200 or g["id"] in group_ids or not 0 < len(g["variants"]) <= 128:
            raise ValueError("Invalid audio group")
        group_ids.add(g["id"])
        for v in g["variants"]:
            if v["id"] not in ids or not 0 < v["weight"] <= 10000:
                raise ValueError("Invalid audio variant")
    class_ids = set()
    for binding in d["bindings"]:
        ident = binding["id"].lower()
        if not 0 < len(ident) <= 100 or ident in class_ids:
            raise ValueError("Invalid class binding")
        class_ids.add(ident)
        if any(binding.get(role) and binding[role] not in group_ids for role in ROLES):
            raise ValueError("Unknown group binding")
    music_ids = set()
    music = d.get("music", [])
    if not isinstance(music,list) or len(music) > 16:
        raise ValueError("Invalid music table")
    for track in music:
        ident, sha = track["id"], track["sha256"]
        if (len(ident) != 32 or len(sha) != 64 or not sha.startswith(ident)
                or any(ch not in "0123456789abcdef" for ch in sha) or ident in music_ids
                or not 0 < track["bytes"] <= MAX_MUSIC_BYTES):
            raise ValueError("Invalid music identity")
        path = folder / ("music-" + ident + ".ogg")
        if path.stat().st_size != track["bytes"]:
            raise ValueError("Invalid music size")
        raw = path.read_bytes()
        if not raw.startswith(b"OggS") or hashlib.sha256(raw).hexdigest() != sha:
            raise ValueError("Invalid music data")
        music_ids.add(ident)
    if set(p.name for p in folder.iterdir()) != {"audio.json"} | {i + ".pcm" for i in ids} | {"music-" + i + ".ogg" for i in music_ids}:
        raise ValueError("Unexpected audio pack contents")
    return len(ids)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--verify", type=Path)
    args = parser.parse_args()
    if args.verify:
        if args.source or args.output:
            parser.error("--verify cannot be combined with export")
        print(f"Verified {verify(args.verify)} PCM files")
    else:
        if not args.source or not args.output:
            parser.error("--source and --output are required for export")
        result = export(args.source, args.output)
        print(f"Audio: {len(result['clips'])} PCM clips, {len(result['groups'])} groups, "
              f"{len(result['bindings'])} class bindings, {len(result['unresolved'])} unresolved references")
