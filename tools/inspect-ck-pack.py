"""Read-only inventory of observed Celtic Kings HMMSYS pack indexes.

Use only on a locally obtained original pack. This tool neither decodes nor
extracts payloads. Python standard library only; not a game dependency.
"""
import argparse
import collections
import json
import struct
from pathlib import Path

MAGIC = b"HMMSYS PackFile\n\x1a"
MAX_DIRECTORY = 64 * 1024 * 1024
MAX_RECORDS = 2_000_000


def inspect(path):
    """Validate directory records and return aggregate metadata, not asset bytes."""
    size = path.stat().st_size
    with path.open("rb") as stream:
        header = stream.read(40)
        if len(header) != 40 or not header.startswith(MAGIC):
            raise ValueError("Unsupported pack signature")
        count, directory_size = struct.unpack_from("<II", header, 32)
        if (directory_size > MAX_DIRECTORY or count > MAX_RECORDS
                or directory_size > size - 40 or count * 10 > directory_size):
            raise ValueError("Invalid directory size or count")
        directory = stream.read(directory_size)
    if len(directory) != directory_size:
        raise ValueError("Truncated directory")
    pos = 0
    previous = b""
    names = set()
    groups = collections.Counter()
    extensions = collections.Counter()
    for _ in range(count):
        if pos + 2 > len(directory):
            raise ValueError("Truncated filename header")
        length, prefix = directory[pos:pos + 2]
        pos += 2
        if not length or prefix > len(previous) or prefix > length:
            raise ValueError("Invalid filename prefix")
        suffix = length - prefix
        if pos + suffix + 8 > len(directory):
            raise ValueError("Truncated record")
        name = previous[:prefix] + directory[pos:pos + suffix]
        pos += suffix
        offset, length = struct.unpack_from("<II", directory, pos)
        pos += 8
        if offset < 40 + directory_size or offset + length > size:
            raise ValueError("Payload outside pack")
        if name in names:
            raise ValueError("Duplicate record name")
        names.add(name)
        decoded = name.decode("ascii")
        groups[decoded.split("\\", 1)[0]] += 1
        extensions[decoded.rsplit(".", 1)[-1] if "." in decoded else "(none)"] += 1
        previous = name
    if pos != len(directory):
        raise ValueError("Directory length mismatch")
    return {"file": path.name, "bytes": size, "records": count,
            "groups": dict(sorted(groups.items())),
            "extensions": dict(sorted(extensions.items()))}


def main():
    """Print a deterministic JSON inventory; reject unsupported or damaged files."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("packs", nargs="+", type=Path)
    args = parser.parse_args()
    try:
        results = [inspect(path) for path in args.packs]
    except (OSError, ValueError) as error:
        parser.exit(1, f"Inventory failed: {error}\n")
    print(json.dumps(results, indent=2, ensure_ascii=False))


if __name__ == "__main__":
    main()
