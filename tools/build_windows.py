"""Build the original Windows player from the local Git object database."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
REVISION = "2fa0b236768d9ae42ffce73648329587704631c7"
VERSION = "6000.3.31f1"
EXE = "Moonshift-Whispers.exe"
CONFIG = "moonshift.config.json"
NAME = "Moonshift-Windows-x64"
ORIGINAL_SHA256 = "16e1162ef3d3cb69f95a67ace29751c4908749cc89d876a5b4f60aec4f600ea0"


def check_build_account():
    # On Windows the inherited profile can belong to someone other than the process user.
    account = os.getlogin()
    profile_user = os.environ.get("USERNAME")
    if profile_user and account.casefold() != profile_user.casefold():
        raise SystemExit(
            f"Unity build stopped before launch. Process account {account!r} differs from "
            f"the inherited Windows user {profile_user!r}. Run tools/Build-Original-Windows.cmd "
            "from the desktop signed in to Unity Hub, or use a runner licensed under its own account."
        )


def run_logged(args, cwd, log, marker, timeout):
    print(f"Running {args[0].name} (log {log})", flush=True)
    result = subprocess.run([*args, "-logFile", log], cwd=cwd, timeout=timeout,
                            creationflags=subprocess.CREATE_NO_WINDOW)
    if result.returncode or not log.exists() or marker not in log.read_text("utf-8", errors="replace"):
        raise RuntimeError(f"{args[0].name} exit {result.returncode}, check {log} for {marker}")


def stage(work):
    project = work / "source"
    archive = work / "source.zip"
    subprocess.run(["git", "archive", "--format=zip", "-o", archive, REVISION,
                    "Assets", "Packages", "ProjectSettings", CONFIG], cwd=ROOT, check=True)
    with zipfile.ZipFile(archive) as source:
        source.extractall(project)
    shutil.copyfile(ROOT / "tools/WindowsPlayerBuild.cs", project / "Assets/Editor/WindowsPlayerBuild.cs")
    return project


def verify(folder, original):
    for name in (EXE, "UnityPlayer.dll", "Moonshift-Whispers_Data/globalgamemanagers",
                 "Moonshift-Whispers_Data/Managed/Assembly-CSharp.dll",
                 "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"):
        if not (folder / name).is_file():
            raise RuntimeError(f"Missing runtime file {name}")
    if (folder / CONFIG).read_bytes() != original:
        raise RuntimeError("Build config differs from original")
    with (folder / EXE).open("rb") as binary:
        binary.seek(60)
        binary.seek(int.from_bytes(binary.read(4), "little"))
        if binary.read(6) != b"PE\0\0\x64\x86":
            raise RuntimeError("Expected an x64 Windows executable")


def package(work, original, live):
    player = work / "player"
    verify(player, original)
    zip_path = work / (NAME + ".zip")
    shutil.copyfile(ROOT / "tools/START-HERE.txt", player / "START-HERE.txt")
    with zipfile.ZipFile(zip_path, "x", zipfile.ZIP_DEFLATED, compresslevel=6) as out:
        for path in sorted(player.rglob("*")):
            relative = path.relative_to(player)
            if any("DoNotShip" in part for part in relative.parts):
                continue
            if path.is_file():
                if path.suffix.lower() in {".log", ".pdb", ".pem", ".pfx"} or "Match-Logs" in relative.parts:
                    raise RuntimeError(f"Unexpected file in player: {relative}")
                out.write(path, Path(NAME) / relative)
    check_release(work, zip_path, original, live, f"Rebuilt from {REVISION}\nUnity {VERSION}")


def check_release(work, zip_path, original, live, provenance):
    extracted = work / "verify" / NAME
    with zipfile.ZipFile(zip_path) as archive:
        archive.extractall(extracted.parent)
    if not (extracted / "START-HERE.txt").is_file():
        raise RuntimeError("Missing player instructions")
    verify(extracted, original)
    run_logged([extracted / EXE, "-batchmode", "-nographics", "-moon-smoke"],
               extracted, work / "smoke.log", "MOONSHIFT SMOKE PASS: 340 native simulations", 120)
    if live:
        run_logged([extracted / EXE, "-batchmode", "-nographics", "-moon-ai-smoke"],
                   extracted, work / "ai-smoke.log", "received a real local reply", 150)
    digest = hashlib.sha256(zip_path.read_bytes()).hexdigest()
    release = work / "release"
    release.mkdir()
    (release / (zip_path.name + ".sha256")).write_text(f"{digest}  {zip_path.name}\n", encoding="ascii")
    (release / "build.txt").write_text(
        f"{provenance}\nWindows x64 Mono\nOffline smoke passed\n"
        f"Live Ollama smoke {'passed' if live else 'not run'}\n", encoding="ascii")
    final = release / zip_path.name
    shutil.copyfile(zip_path, final)
    if hashlib.sha256(final.read_bytes()).hexdigest() != digest:
        raise RuntimeError("Release copy mismatch")
    print(f"Verified {release / zip_path.name}\nSHA256 {digest}")
    if os.environ.get("GITHUB_OUTPUT"):
        with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as output:
            print(f"release={release.as_posix()}", file=output)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", type=Path, default=os.environ.get("UNITY_EDITOR") or
                        rf"C:\Program Files\Unity\Hub\Editor\{VERSION}\Editor\Unity.exe")
    parser.add_argument("--ai-smoke", action="store_true", help="Require real local Ollama inference")
    parser.add_argument("--original", type=Path, help="Verify and copy the exact original ZIP instead of rebuilding")
    args = parser.parse_args()
    if sys.platform != "win32" or (not args.original and not args.unity.is_file()):
        raise RuntimeError(f"Windows and Unity {VERSION} required. Check --unity {args.unity}")
    if not args.original:
        check_build_account()
    base = ROOT / "Artifacts"
    base.mkdir(exist_ok=True)
    work = Path(tempfile.mkdtemp(prefix="win64-", dir=base))
    if args.original:
        print(f"Checking original archive in {work}", flush=True)
        package_copy = work / (NAME + ".zip")
        shutil.copyfile(args.original, package_copy)
        if hashlib.sha256(package_copy.read_bytes()).hexdigest() != ORIGINAL_SHA256:
            raise RuntimeError("Archive does not match the original Moonshift release")
        with zipfile.ZipFile(package_copy) as archive:
            config = archive.read(f"{NAME}/{CONFIG}")
        if json.loads(config) != {"model": "qwen3.5:9b", "port": 11434}:
            raise RuntimeError("Unexpected original configuration")
        check_release(work, package_copy, config, args.ai_smoke, "Original Windows archive, unchanged")
        return
    print(f"Building {REVISION} in {work}", flush=True)
    project = stage(work)
    original = (project / CONFIG).read_bytes()
    run_logged([args.unity.resolve(), "-batchmode", "-nographics", "-quit", "-projectPath", project,
                "-buildTarget", "Win64", "-executeMethod", "WindowsPlayerBuild.Run"],
               project, work / "build.log", "MOONSHIFT WINDOWS BUILD PASS", 1800)
    package(work, original, args.ai_smoke)


if __name__ == "__main__":
    main()
