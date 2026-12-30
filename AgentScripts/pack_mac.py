"""Make and re-open a self-contained local Apple silicon playtest archive.

Run from the project root on macOS after building Whiteout.app or
Estuary.app (--estuary) or Reach.app (--reach) or Tide.app (--tide).
Input bundles are read-only.
"""
import argparse
import mmap
from pathlib import Path
import plistlib
import re
from shutil import copyfile
from subprocess import run
from tempfile import TemporaryDirectory
from zipfile import ZipFile

BANNER = Path("Assets/Resources/Front/Strait.png")


def check_app(app, version):
    run(["codesign", "--verify", "--deep", "--strict", app], check=True)
    with (app / "Contents/Info.plist").open("rb") as source:
        info = plistlib.load(source)
    if info["CFBundleShortVersionString"] != version:
        raise ValueError("Update the manual to match the build version")
    binary = app / "Contents/MacOS" / info["CFBundleExecutable"]
    if not binary.stat().st_mode & 0o111:
        raise RuntimeError("Game is not executable")
    run(["lipo", binary, "-verify_arch", "arm64"], check=True)
    code = (app / "Contents/Resources/Data/Managed/Assembly-CSharp.dll").read_bytes()
    probes = (b"ReleaseCheck", b"ChordChecks", b"EstuaryReview", b"PanelChecks",
              b"HudAudit", b"WestBankChecks", b"EstuaryStrategy", b"BudgetChecks",
              b"LoopIntervals", b"ContactChecks", b"RouteChecks", b"SquadChecks",
              b"ReachReview", b"ReachLegend", b"ReachAtlas", b"ReachFlow", b"ReachMatches", b"ReachChecks", b"ReachGuide", b"ReachSwitch", b"FrameCadence",
              b"ReachShorelines", b"ReachWindow", b"TidalMirror", b"CoastTrial", b"TransitProbe", b"ReachProbe", b"FallInDepth", b"BerthProbe",
              b"ReachVersus", b"ReachTrial", b"ReachStrategies", b"ReachRegroup", b"ReachTrace", b"ReachControls", b"ReachPlanChecks",
              b"ReachWorksites", b"ReachAllLots", b"ReachVectors", b"ReachCost", b"ReachRally", b"ReachHaul", b"QuayProbe", b"QuayPilot",
              b"TideReview", b"TideFilm", b"TidePace", b"TideClock", b"TideCorridor", b"TideCoverage", b"TideAction", b"TideControls",
              b"TideAllLots", b"TideBriefs", b"TideConvoys", b"TideCoasts", b"TideOpening", b"TideStalls", b"TideJam", b"TideMatches", b"TideOil", b"TideRoutes",
              b"TideBlockade", b"TideMining", b"TideGuide", b"TideLesson", b"TideDispatch", b"TidePassages", b"TideLink", b"TideTactics", b"TideSurvey", b"TideChecks")
    if any(probe in code for probe in probes):
        raise RuntimeError("A test script was included in the player")
    if version == "0.5.0":
        for probe in (b"Hydrography", b"Tideway", b"OilRush", b"Charter", b"BoardFleet",
                      b"Beachhead", b"DeployHarbours", b"TideSurface", b"ExpeditionPort", b"SeaDrill", b"TeachTide",
                      b"GunApproach", b"RefreshLanes", b"SeparateFleet", b"HarbourMask", b"OilFields"):
            if probe not in code:
                raise RuntimeError("Missing Tide feature " + probe.decode())
    if version in ("0.3.0", "0.4.0", "0.5.0"):
        if any(name not in code for name in (b"WestBank", b"TakeOver", b"MarchSlot", b"DeltaTerrain", b"RouteSearch")):
            raise RuntimeError("Missing Estuary gameplay code")
        # The uncompressed Mono player embeds the TextAsset verbatim. This
        # also catches an earlier local build with an outdated handover.
        record = Path("Assets/Resources/Front/WestBank.bytes").read_bytes()
        with (app / "Contents/Resources/Data/resources.assets").open("rb") as source:
            with mmap.mmap(source.fileno(), 0, access=mmap.ACCESS_READ) as assets:
                if not record or assets.find(record) == -1:
                    raise RuntimeError("Rebuild the player with the current WestBank record")
                if version in ("0.4.0", "0.5.0"):
                    for probe in (b"ReachTerrain", b"LandingChart", b"LandingCode",
                                  b"Establish", b"SiteRallyMode", b"PrepareReach", b"SlipPast", b"ReadPath",
                                  b"CoverApproach", b"ControlCoast", b"MarkDrive", b"obstruction", b"ClearWorksite",
                                  b"SetObjective", b"RivalRoute", b"FriendlyRoute", b"Departure", b"ClearHaulPath",
                                  b"PullOver", b"nextShoulderCheck", b"ShoulderTurn", b"Joining", b"EaseRank", b"EaseCorner", b"PreviewRivals", b"GateLane", b"PreferGate",
                                  b"SupplyCoast", b"ExtendCoast", b"ToggleOrderPause", b"ShowOrderPause",
                                  b"BuildCoverage", b"BuildMask", b"TeamDestination", b"heldRate"):
                        if probe not in code:
                            raise RuntimeError("Missing gameplay code " + probe.decode())
                    tables = ["ReachField", "ReachDistances", "ReachCrossings", "ReachColumns"]
                    if version == "0.5.0":
                        tables.extend(["TideField", "TideDistances", "TideCrossings", "TideColumns",
                                       "TideChannels", "TideLanes"])
                    for name in tables:
                        terrain = Path("Assets/Resources/Ground", name + ".bytes").read_bytes()
                        if not terrain or assets.find(terrain) == -1:
                            raise RuntimeError("Rebuild the player with the current " + name)


def relocate(text, old, new):
    if old not in text:
        raise ValueError("Review moved asset: " + old)
    return text.replace(old, new)


def handbook(root, release):
    guide = Path("docs") / release
    card = Path("docs/reference") / (release + "-Commands.pdf")
    # Only the published pictures and films used by the guide belong here.
    book = root / "指挥手册"
    book.mkdir()
    html = (guide / "index.html").read_text(encoding="utf8")
    css = (guide / "handbook.css").read_text(encoding="utf8")
    js = (guide / "handbook.js").read_text(encoding="utf8")
    original = "打开 ColdStrait.app 或 ColdStrait.exe。" if release == "Tide" else f"从项目的 Builds 文件夹双击 {release}.app"
    html = relocate(html, original,
                    f"双击套件中的 {release}.app 即可开始")
    html = relocate(html, "../reference/" + card.name, "../" + card.name)
    if release == "Tide":
        html = relocate(html, "Windows x64", "Apple 芯片")
        html = relocate(html, 'href="快速开始.txt"', 'href="../快速开始.txt"')
    if release == "Whiteout":
        css = relocate(css, "../../" + BANNER.as_posix(), BANNER.name)
        copyfile(BANNER, book / BANNER.name)
    if "../../" in html + css + js:
        raise ValueError("The guide would reference files outside the archive")
    (book / "index.html").write_text(html, encoding="utf8")
    (book / "handbook.css").write_text(css, encoding="utf8")
    copyfile(card, root / card.name)
    quick = (guide / "快速开始.txt").read_text(encoding="utf8")
    if release == "Tide":
        quick = quick.replace("macOS 12+ 与 Windows x64", "macOS 12+ 和 Apple 芯片")
        quick = quick.replace("在 Mac 双击 ColdStrait.app，在 Windows 启动 ColdStrait.exe。", "双击 Tide.app。")
        quick = quick.replace("保留同目录的运行库和数据。源码构建步骤见 docs/README.md。\n", "")
    (root / "快速开始.txt").write_text(quick, encoding="utf8")
    files = ["制作与来源.txt", "handbook.js"]
    if release == "Tide":
        files.extend(["survey.js", "plot.js", "Waterways.mp4"])
        pictures = {name + ".jpg" for name in re.findall(r'^    \["([A-Za-z0-9]+)","', js, re.M)}
        pictures.update(re.findall(r"([A-Za-z0-9]+\.jpg)", html + css))
        required = {"Basin.jpg", "ReconTide.jpg", "OilOrders.jpg", "OilOpening.jpg", "Crossing.jpg",
                    "Petroleum.jpg", "OilPlatform.jpg", "Beachhead.jpg", "OilResult.jpg", "Monitor.jpg",
                    "FirstOil.jpg", "Launching.jpg", "Expedition.jpg", "Exposure.jpg", "Inland.jpg", "OilCourse.jpg",
                    "Cutter.jpg", "Torpedo.jpg", "Ferry.jpg", "Shipyard.jpg", "Derrick.jpg", "Battery.jpg"}
        if pictures != required or not pictures <= {p.name for p in guide.glob("*.jpg")}:
            raise ValueError(f"Review Tide images, found {sorted(pictures)}")
        pictures = sorted(pictures)
    elif release in ("Estuary", "Reach"):
        if release == "Reach":
            files.extend(["survey.js", "navigation.js", "ReachPads.png", "Tides.mp4"])
        else:
            files.extend(["routes.js", "Relief.png", "Advance.mp4"])
        gallery = js.partition("const photos = [")[2].partition("];")[0]
        pictures = {name + ".jpg" for name in re.findall(r"\['([A-Za-z0-9]+)',", gallery)}
        pictures.update(re.findall(r"([A-Za-z0-9]+\.jpg)", html + css))
        required = ({"Home.jpg", "Takeover.jpg", "ReserveMap.jpg", "Crossfire.jpg"}
                    if release == "Estuary" else
                    {"Home.jpg", "Landing.jpg", "Mirror.jpg", "Rivals.jpg", "Race.jpg", "Contest.jpg", "ReconReach.jpg", "Battle.jpg", "Local.jpg", "Routes.jpg",
                     "Plan.jpg", "Ready.jpg", "Hold.jpg"})
        if not required <= pictures:
            raise ValueError("Check the " + release + " camera guide and gallery")
        pictures = sorted(pictures)
    else:
        stems = set(re.findall(r"\['([a-zA-Z0-9]+)',", js))
        stems.update(re.findall(r"([a-zA-Z0-9]+)\.jpg", html))
        stems.update(re.findall(r"still: '([a-zA-Z0-9]+)'", js))
        pictures = [p + ".jpg" for p in sorted(stems)]
        files.extend(["Review.mp4", "Orders.mp4"])
    for name in files + pictures:
        if name.endswith(".mp4"):
            web = name[:-4] + "-web.mp4"
            copyfile(guide / name if (guide / name).is_file() else guide / web, book / web)
        else:
            copyfile(guide / name, book / name)
    return len(pictures), len(list(book.glob("*.mp4")))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path)
    edition = parser.add_mutually_exclusive_group()
    edition.add_argument("--estuary", action="store_true", help="Package 双汊湾 0.3.0")
    edition.add_argument("--reach", action="store_true", help="Package 回澜群岬 0.4.0")
    edition.add_argument("--tide", action="store_true", help="Package 潮门三角洲 0.5.0")
    options = parser.parse_args()
    release, version = ("Estuary", "0.3.0") if options.estuary else ("Whiteout", "0.2.0")
    if options.reach:
        release, version = "Reach", "0.4.0"
    if options.tide:
        release, version = "Tide", "0.5.0"
    app = Path("Builds") / (release + ".app")
    target = options.output or Path("Builds") / f"ColdStrait-{release}-Mac.zip"
    if target.suffix != ".zip" or target.exists():
        raise FileExistsError("Choose a new .zip file with --output")
    check_app(app, version)
    with TemporaryDirectory(dir=target.parent) as folder:
        base = Path(folder)
        package = base / f"ColdStrait-{release}"
        package.mkdir()
        run(["ditto", "--norsrc", "--noextattr", app, package / app.name], check=True)
        n, films = handbook(package, release)
        archive = base / "player.zip"
        run(["ditto", "-c", "-k", "--norsrc", "--noextattr", "--keepParent", package, archive], check=True)
        with ZipFile(archive) as reader:
            bad = reader.testzip()
            if bad is not None:
                raise RuntimeError("CRC verification failed for " + bad)
        unpacked = base / "unpacked"
        run(["ditto", "-x", "-k", archive, unpacked], check=True)
        restored = unpacked / package.name
        check_app(restored / app.name, version)
        run(["diff", "-qr", package, restored], check=True)
        archive.rename(target)
        print(f"Verified {target}, {target.stat().st_size:,} bytes, {n} stills, {films} video(s) and PDF")


if __name__ == "__main__":
    main()
