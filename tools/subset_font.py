"""Rebuild the optional UI fallback. Only the font maintainer needs fontTools."""
from hashlib import sha256
from pathlib import Path
import argparse
import re

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

ROOT = Path(__file__).resolve().parents[1]
FAMILY = "Cold Strait UI"
DEST = ROOT / "Assets/Resources/Fonts/ColdStraitUI.ttf"
EXPECTED = "a3041811a78c361b1de50f953c805e0244951c21c5bd412f7232ef0d899af0da"


def required():
    codes = set(range(32, 127))
    for source in (ROOT / "Assets/Scripts").rglob("*.cs"):
        text = source.read_text(encoding="utf-8")
        codes.update(ord(c) for c in text if ord(c) >= 32 and c != "\ufeff")
        codes.update(int(code, 16) for code in re.findall(r"\\u([0-9A-Fa-f]{4})", text))
    return codes | {0xA0, 0x2026, 0x2013, 0x2014, 0x25A1, 0x3000, 0x2022}


def create(path):
    if sha256(path.read_bytes()).hexdigest() != EXPECTED:
        raise ValueError("Expected the Noto Sans SC source described in docs/engineering/art.md")
    font = TTFont(path, recalcTimestamp=False)
    options = subset.Options()
    options.name_IDs = ["*"]
    options.name_languages = ["*"]
    options.layout_features = []
    cutter = subset.Subsetter(options)
    cutter.populate(unicodes=required())
    cutter.subset(font)
    instantiateVariableFont(font, {"wght": 500}, inplace=True)
    # Keep copyright and license strings. Give this reduced font its own family.
    names = font["name"]
    for i in (1, 2, 3, 4, 6, 16, 17, 18, 21, 22, 25):
        names.removeNames(nameID=i)
    for i, label in {1: FAMILY, 2: "Regular", 3: FAMILY + " 1.0",
                     4: FAMILY, 6: "ColdStraitUI-Regular"}.items():
        names.setName(label, i, 3, 1, 0x409)
    DEST.parent.mkdir(exist_ok=True, parents=True)
    font.save(DEST)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, nargs="?", help="NotoSansSC[wght].ttf (omit to check only)")
    source = parser.parse_args().source
    if source:
        create(source)
    font = TTFont(DEST)
    missing = sorted(required() - font.getBestCmap().keys())
    if missing:
        raise SystemExit("Missing glyphs " + "".join(map(chr, missing)))
    if font["name"].getDebugName(1) != FAMILY or "fvar" in font:
        raise SystemExit("Expected a static, renamed subset")
    print(f"Verified {len(required())} UI code points, {DEST.stat().st_size:,} bytes")


if __name__ == "__main__":
    main()
