"""Stage three official Asset Library source-layout downloads. See docs/素材.md."""
from pathlib import Path
import re
import shutil
import sys

root = Path(__file__).resolve().parent.parent / "Assets" / "Art" / "Rifleman"
kit, motions, gun = (Path(arg) / "Assets" for arg in sys.argv[1:4])
clips = {"HumanM_Model", "HumanM@Walk01_Forward", "HumanM@Run01_Forward",
         "HumanM@Idle01", "HumanM@WeaponHold_AssaultRifle01",
         "HumanM@AssaultRifle_Aim01", "HumanM@AssaultRifle_Aim01_Shoot01",
         "HumanM@Bazooka_Aim01", "HumanM@Bazooka_Aim01_Shoot01", "HumanM@WeaponHold_Bazooka01"}
files = {}
for src, folder in [(kit, "Kit"), (motions, "Motion"), (gun, "Weapon")]:
    for p in src.rglob("*"):
        if p.suffix.lower() not in {".fbx", ".prefab", ".mat", ".png"}:
            continue
        if src == motions and (p.stem not in clips or p.suffix != ".fbx"):
            continue
        dst = root / folder / p.name
        assert dst not in files and not dst.exists() and not Path(str(dst)+".meta").exists(), dst
        meta = Path(str(p) + ".meta").read_text()
        # Unity will import the original textures at a size suitable for the overview and close-up.
        if p.suffix == ".png":
            limit = 2048 if "Head1" in p.name or src == gun else 1024
            meta = re.sub(r"maxTextureSize: (\d+)", lambda m: "maxTextureSize: "+str(min(limit, int(m[1]))), meta)
        files[dst] = (p, meta)
assert {d.stem for d in files if d.parent.name == "Motion"} == clips
assert (root/"Kit"/"Survivalist (4).prefab") in files
assert (root/"Weapon"/"Rifle_HK416.prefab") in files
for dst, (p, meta) in files.items():
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(p, dst)
    Path(str(dst)+".meta").write_text(meta)
print("Staged", len(files), "source assets.")
