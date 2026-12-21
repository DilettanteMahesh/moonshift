"""Check Moonshift source without launching Unity or contacting Ollama."""
import json
from pathlib import Path, PurePosixPath
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
SCENE = "Assets/Scenes/Moonshift.unity"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def read(name):
    return (ROOT / name).read_text(encoding="utf-8-sig")


def dependencies(name):
    deps = json.loads(read(name)).get("dependencies")
    require(isinstance(deps, dict) and deps, f"{name}: missing dependencies")
    return deps


def check_packages():
    manifest = dependencies("Packages/manifest.json")
    lock = dependencies("Packages/packages-lock.json")
    for package, version in manifest.items():
        entry = lock.get(package, {})
        require(isinstance(version, str) and version and entry.get("depth") == 0
                and entry.get("version") == version,
                f"Package lock disagrees with manifest for {package} ({version})")


def check_config():
    name = "moonshift.config.json"
    require((ROOT / name).stat().st_size <= 4096, f"{name} exceeds 4 KiB")
    config = json.loads(read(name))
    require(config.get("provider", "ollama") in ("ollama", "rules"), f"{name}: unknown provider")
    for key, low, high, default in (("maxTokens", 16, 512, 96), ("timeoutSeconds", 1, 34, 34)):
        value = config.get(key, default)
        require(type(value) is int and low <= value <= high, f"{name}: invalid {key}")
    temperature = config.get("temperature", 0.42)
    require(type(temperature) in (int, float) and 0 <= temperature <= 2, f"{name}: invalid temperature")
    weights = config.get("weights", {})
    require(isinstance(weights, dict), f"{name}: expected weights object")
    keys = {"variation", "memory", "priorVote", "accusation", "pressure", "playerTalk",
            "npcTalk", "ownStance", "wolfCrowd", "villageCaution", "defendChance",
            "retaliation", "checkedPenalty"}
    for key, value in weights.items():
        limit = {"defendChance": 1, "checkedPenalty": 10}.get(key, 4)
        require(key in keys and type(value) in (int, float) and 0 <= value <= limit,
                f"{name}: invalid weight {key}")
    port = config.get("port")
    require(type(port) is int and 1 <= port <= 65535, f"{name}: invalid port")
    tag = config.get("model")
    require(isinstance(tag, str)
            and re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_./-]{0,100}:[A-Za-z0-9][A-Za-z0-9_.-]{0,63}", tag)
            and ".." not in tag and "//" not in tag and "-cloud" not in tag.lower()
            and not tag.lower().endswith(":cloud") and not tag.lower().startswith("cloud/"),
            f"{name}: expected a tagged local model")


def check_assets(files):
    assets = {f for f in files if f.startswith("Assets/") and not f.endswith(".meta")}
    folders = {str(p) for f in assets for p in PurePosixPath(f).parents
               if str(p).startswith("Assets/")}
    expected = {f + ".meta" for f in assets | folders}
    actual = {f for f in files if f.startswith("Assets/") and f.endswith(".meta")}
    require(expected == actual, f"Missing or orphaned metadata: {sorted(expected ^ actual)}")
    owners = {}
    for meta in sorted(actual):
        match = re.search(r"^guid: ([0-9a-f]{32})$", read(meta), re.M)
        require(match, f"Invalid GUID in {meta}")
        guid = match[1]
        require(guid not in owners, f"Duplicate GUID in {meta} and {owners.get(guid)}")
        owners[guid] = meta

    settings = read("ProjectSettings/EditorBuildSettings.asset")
    scene = re.search(r"^ *- enabled: 1\n +path: " + re.escape(SCENE)
                      + r"\n +guid: ([0-9a-f]{32})$", settings, re.M)
    require(scene and owners.get(scene[1]) == SCENE + ".meta",
            f"Check enabled scene and GUID in EditorBuildSettings.asset for {SCENE}")


def check_modules(files):
    # Keep the offline decision code independent of Unity and the log implementation.
    graph = {"AI": [], "Gameplay": ["AI"], "Services": ["Gameplay", "AI"],
             "UI": ["Gameplay", "Services"]}
    for module, dependencies in graph.items():
        name = f"Moonshift.{module}"
        path = f"Assets/Game/{module}/{name}.asmdef"
        require(path in files, f"Missing {path}")
        definition = json.loads(read(path))
        require(definition.get("name") == name, f"Wrong assembly name in {path}")
        expected = {f"Moonshift.{item}" for item in dependencies}
        require(set(definition.get("references", [])) == expected,
                f"Unexpected dependencies in {path}, expected {sorted(expected)}")
        if module in ("Gameplay", "AI"):
            require(definition.get("noEngineReferences") is True, f"{name} must be engine-free")
    for path in files:
        if path.startswith("Assets/Game/") and path.endswith(".cs"):
            require(path.split("/")[2] in graph, f"Unassigned runtime script: {path}")


def main():
    listing = subprocess.check_output(
        ["git", "ls-files", "--cached", "--others", "--exclude-standard", "-z"], cwd=ROOT)
    files = {f for f in listing.decode().split("\0") if f and (ROOT / f).is_file()}
    generated = sorted(f for f in files if re.search(
        r"^(Library|Temp|Obj|Logs|UserSettings|Builds?|Windows-Build|Artifacts|Dist)/"
        r"|(^|/)(Match-Logs|TestResults)/|\.log$", f, re.I))
    require(not generated, f"Generated files in source: {generated}")
    require(re.search(r"^m_EditorVersion: 6000\.3\.31f1$",
                      read("ProjectSettings/ProjectVersion.txt"), re.M),
            "Expected Unity 6000.3.31f1")
    require("ProjectSettings/ProjectSettings.asset" in files, "Missing ProjectSettings.asset")
    check_assets(files)
    check_modules(files)
    check_packages()
    check_config()
    print("Moonshift source validation passed.")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, AttributeError, subprocess.CalledProcessError) as exc:
        sys.exit(f"Validation failed: {exc}")
