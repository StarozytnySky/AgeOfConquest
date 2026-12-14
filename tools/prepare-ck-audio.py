#!/usr/bin/env python3
"""Export local CK command/death/attack PCM, preserving source class inheritance and weights."""
import argparse
import hashlib
import importlib.util
import io
import json
from pathlib import Path
import sys
import wave
import xml.etree.ElementTree as ET

spec = importlib.util.spec_from_file_location("audio_ck", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)
ROLES = ("command", "die", "attack")
MAX_PCM_BYTES = 2 * 1024 * 1024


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
    for name in sorted(classes):
        binding = dict(id=name)
        for role in ROLES:
            reference = resolve_role(classes, name, role)
            if not reference:
                continue
            group = source_key(reference).lower()
            if group not in groups:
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
            if groups[group]:
                binding[role] = group
        if len(binding) > 1:
            bindings.append(binding)
    descriptor = dict(schema=1, clips=list({s["id"]:s for s in sounds.values()}.values()),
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
    if set(p.name for p in folder.iterdir()) != {"audio.json"} | {i + ".pcm" for i in ids}:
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
