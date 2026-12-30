#!/usr/bin/env python3
"""Build the desktop players with a versioned Unity Hub editor (Python 3.9+)."""
import argparse
import json
import os
from pathlib import Path
import plistlib
import re
import struct
import subprocess
import sys
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
OUTPUT = ROOT / "Builds/Desktop"
LOGS = ROOT / "Logs/Desktop"
TARGETS = {"windows": "Win64", "macos": "OSXUniversal"}
HOST = {"darwin": "macos", "win32": "windows"}.get(sys.platform)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def options(argv):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("target", choices=TARGETS, nargs="?", default=HOST, help="default: host platform")
    parser.add_argument("--arch", choices=["universal", "arm64", "x64"], help="macOS default: universal, Windows: x64")
    parser.add_argument("--editor", default=os.environ.get("UNITY_EDITOR"), help="Unity executable, or Unity.app")
    parser.add_argument("--check", action="store_true", help="check source, editor and module without launching Unity")
    parser.add_argument("--fast", action="store_true", help="LZ4 instead of the default LZ4HC compression")
    parser.add_argument("--zip", action="store_true", help="also archive the playable output")
    args = parser.parse_args(argv)
    if not args.target:
        parser.error("Choose macos or windows")
    args.arch = args.arch or ("x64" if args.target == "windows" else "universal")
    if args.target == "windows" and args.arch != "x64":
        parser.error("Windows builds require --arch x64")
    return args


def locate(args):
    require(HOST, "Run on macOS or Windows.")
    require(args.target != "macos" or HOST == "macos", "Use a Mac to build, sign and verify a macOS player.")
    if args.editor:
        exe = Path(args.editor).expanduser().resolve()
    elif HOST == "macos":
        exe = Path("/Applications/Unity/Hub/Editor") / VERSION / "Unity.app"
    else:
        exe = Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "Unity/Hub/Editor" / VERSION / "Editor/Unity.exe"
    if exe.suffix.lower() == ".app":
        exe /= "Contents/MacOS/Unity"
    require(exe.is_file(), f"Unity {VERSION} not found at {exe}. Set UNITY_EDITOR or pass --editor.")
    if HOST == "macos":
        with (exe.parents[1] / "Info.plist").open("rb") as stream:
            found = plistlib.load(stream)["CFBundleShortVersionString"].split()[-1]
        install = exe.parents[3]
    else:
        version = subprocess.check_output([str(exe), "-version"], stderr=subprocess.STDOUT,
                                          timeout=45).decode("utf-8", "replace")
        match = re.search(r"\b[0-9]+\.[0-9]+\.[0-9]+[abfp][0-9]+\b", version)
        found = match.group() if match else exe.parent.parent.name
        install = exe.parent / "Data"
    require(found == VERSION, f"Expected Unity {VERSION}, found {found}.")
    if args.target == "windows":
        module, variation = "WindowsStandaloneSupport", "win64"
    else:
        module = "MacStandaloneSupport"
        variation = "macos_" + ("x64arm64" if args.arch == "universal" else args.arch)
    player = install / "PlaybackEngines" / module / "Variations" / (variation + "_player_nondevelopment_mono")
    require(player.is_dir(), f"Missing {module} (Mono) for {args.arch}. Check Unity Hub > Installs > Add modules.\n{player}")
    return exe


def verify_source():
    for name in ("Assets/Scenes/ColdStrait.unity", "Assets/Editor/DesktopBuild.cs",
                 "Assets/Art/Drydock/ColdStrait.png", "Assets/Resources/Front/FieldColumn.asset",
                 "Assets/Resources/Models/Rifle.prefab", "Assets/Resources/Models/Grenadier.prefab",
                 "Assets/Resources/Fonts/ColdStraitUI.ttf", "Assets/StreamingAssets/Notices/ColdStraitUI-OFL.txt"):
        asset = ROOT / name
        require(asset.is_file() and Path(str(asset) + ".meta").is_file(), "Missing file or GUID for " + name)
        with asset.open("rb") as stream:
            start = stream.read(80)
            require(start and not start.startswith(b"version https://git-lfs"), "Incomplete asset " + name)


def verify_windows_icon(exe):
    """Check for an icon and an icon group inside the player's PE resources."""
    image = exe.read_bytes()
    header = struct.unpack_from("<I", image, 0x3C)[0]
    sections = struct.unpack_from("<H", image, header + 6)[0]
    start = header + 24 + struct.unpack_from("<H", image, header + 20)[0]
    for pos in range(start, start + sections * 40, 40):
        if image[pos:pos+8].rstrip(b"\0") != b".rsrc":
            continue
        base = struct.unpack_from("<I", image, pos + 20)[0]
        count = sum(struct.unpack_from("<HH", image, base + 12))
        types = {struct.unpack_from("<I", image, base + 16 + i*8)[0] for i in range(count)}
        require({3, 14} <= types, "Missing icon or icon group in ColdStrait.exe")
        return
    raise ValueError("Missing resources in ColdStrait.exe")


def verify_player(path, target, arch, version):
    if target == "macos":
        with (path / "Contents/Info.plist").open("rb") as stream:
            info = plistlib.load(stream)
        require(info["CFBundleShortVersionString"] == version, "Incorrect bundle version")
        data = path / "Contents/Resources/Data"
        icon = (data.parent / info["CFBundleIconFile"]).read_bytes()
        require(icon[:4] == b"icns" and len(icon) > 1024, "Missing macOS icon")
        binary = path / "Contents/MacOS" / info["CFBundleExecutable"]
        wanted = {"arm64", "x86_64"} if arch == "universal" else {"x86_64" if arch == "x64" else "arm64"}
        for item in [binary, *sorted((path / "Contents/Frameworks").glob("*.dylib"))]:
            actual = subprocess.check_output(["lipo", "-archs", str(item)], text=True).split()
            require(set(actual) == wanted, f"Unexpected architectures {actual} in {item}")
        subprocess.run(["codesign", "--verify", "--deep", "--strict", str(path)], check=True)
    else:
        data = path.parent / "ColdStrait_Data"
        for binary in (path, path.parent / "UnityPlayer.dll", path.parent / "D3D12/D3D12Core.dll",
                       path.parent / "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"):
            with binary.open("rb") as stream:
                require(stream.read(2) == b"MZ", f"Expected a Windows executable in {binary}")
                stream.seek(0x3c)
                stream.seek(struct.unpack("<I", stream.read(4))[0])
                require(stream.read(6) == b"PE\0\0\x64\x86", f"Expected an x64 player in {binary}")
        verify_windows_icon(path)
    with (data / "data.unity3d").open("rb") as stream:
        header = stream.read(80)
        require(header.startswith(b"UnityFS\0") and VERSION.encode() in header, "Incomplete Unity data or wrong version.")
    for name in ("resources.resource", "Managed/Assembly-CSharp.dll", "StreamingAssets/Notices/ColdStraitUI-OFL.txt"):
        require((data / name).stat().st_size, f"Incomplete player: {name}")


def archive(path, target, folder, version):
    name = f"ColdStrait-{version}-{folder}"
    final = OUTPUT / (name + ".zip")
    temp = OUTPUT / (name + ".tmp.zip")
    if target == "macos":
        subprocess.run(["ditto", "-c", "-k", "--norsrc", "--keepParent", str(path), str(temp)], check=True)
    else:
        with zipfile.ZipFile(temp, "w", zipfile.ZIP_DEFLATED, compresslevel=5) as z:
            for f in sorted(path.parent.rglob("*")):
                rel = f.relative_to(path.parent)
                if not f.is_file() or f.name in {".DS_Store", "Thumbs.db"} or f.suffix.lower() == ".pdb":
                    continue
                if rel.parts[0] in {"ColdStrait_Data", "MonoBleedingEdge", "D3D12"} or (
                    len(rel.parts) == 1 and (f.suffix.lower() == ".dll" or f.name in {"ColdStrait.exe", "UnityCrashHandler64.exe"})
                ):
                    z.write(f, name + "/" + rel.as_posix())
    with zipfile.ZipFile(temp) as z:
        require(z.testzip() is None, "Archive CRC check failed.")
        game = "ColdStrait.app/Contents/Info.plist" if target == "macos" else name + "/ColdStrait.exe"
        require(game in z.namelist(), "Player missing from archive.")
        if target == "windows":
            for rel in ("D3D12/D3D12Core.dll", "ColdStrait_Data/data.unity3d", "UnityPlayer.dll",
                        "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"):
                require(name + "/" + rel in z.namelist(), "Archive missing " + rel)
    temp.replace(final)
    print(f"ZIP     {final}")


def main(argv):
    args = options(argv)
    verify_source()
    editor = locate(args)
    folder = ("macOS-" if args.target == "macos" else "Windows-") + args.arch
    print(f"Unity   {VERSION}  {editor}\nTarget  {folder}", flush=True)
    if args.check:
        print("Source, editor and build module found.")
        return
    require(not (ROOT / "Temp/UnityLockfile").exists(), "Close this project in the Unity Editor before running a batch build.")
    LOGS.mkdir(parents=True, exist_ok=True)
    log, receipt = LOGS / (folder + ".log"), LOGS / (folder + ".json")
    cmd = [str(editor), "-batchmode", "-quit", "-projectPath", str(ROOT), "-buildTarget", TARGETS[args.target],
           "-executeMethod", "Strait.Editor.DesktopBuild.Batch", "-straitTarget", args.target,
           "-straitArch", args.arch, "-logFile", str(log)]
    if args.fast:
        cmd.append("-straitFast")
    receipt.unlink(missing_ok=True)
    print(f"Log     {log}", flush=True)
    result = subprocess.run(cmd, cwd=ROOT)
    require(result.returncode == 0 and receipt.is_file(), f"Unity returned {result.returncode}. See {log}")
    report = json.loads(receipt.read_text(encoding="utf-8-sig"))
    expected = OUTPUT / folder / ("ColdStrait.app" if args.target == "macos" else "ColdStrait.exe")
    require(ROOT / report["output"] == expected and report["errors"] == 0, f"Invalid build report: {receipt}")
    verify_player(expected, args.target, args.arch, report["version"])
    print(f"Player  {expected}\nBuild   {report['seconds']}s  {report['compression']}  {report['warnings']} warning(s)")
    if args.zip:
        archive(expected, args.target, folder, report["version"])


if __name__ == "__main__":
    try:
        main(sys.argv[1:])
    except (OSError, ValueError, subprocess.SubprocessError, KeyError, struct.error, zipfile.BadZipFile) as exc:
        sys.exit(f"Build failed: {exc}")
