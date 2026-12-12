#!/usr/bin/env python3
"""Extract a validated source ZIP to a new directory for clean-project acceptance."""
import argparse
import importlib.util
from pathlib import Path
import shutil
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
_spec = importlib.util.spec_from_file_location("review", Path(__file__).with_name("review-classic-acceptance.py"))
_review = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_review)


def prepare(source, target, version):
    """Verify archive paths/CRC, then extract without touching an existing project."""
    target = target.resolve()
    if target.exists() or not target.parent.is_dir():
        raise ValueError("Destination must not exist and its parent must exist")
    result = _review.review_archive(source, version)
    if result["status"] != "passed":
        raise ValueError(f"Source archive rejected: {result}")
    # Stage beside target to avoid partially installed projects on normal extraction errors.
    stage = Path(tempfile.mkdtemp(prefix="aoc-clean-", dir=target.parent))
    try:
        with zipfile.ZipFile(source) as archive:
            for entry in archive.infolist():
                destination = stage / entry.filename
                if not destination.resolve().is_relative_to(stage):
                    raise ValueError("Archive entry escapes staging root")
                if entry.is_dir():
                    destination.mkdir(parents=True, exist_ok=True)
                else:
                    destination.parent.mkdir(parents=True, exist_ok=True)
                    with archive.open(entry) as src, destination.open("xb") as dst:
                        shutil.copyfileobj(src, dst)
        if target.exists():
            raise FileExistsError(target)
        stage.rename(target)
    finally:
        if stage.exists():
            shutil.rmtree(stage)
    return target


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    print(prepare(args.archive, args.destination, (ROOT / "VERSION").read_text().strip()))
    print("Clean sources only. Import/build/startup and asset license checks remain manual gates.")


if __name__ == "__main__":
    main()
