"""Checks the Unity package's .meta files, and with --write creates the missing ones.

Unity ignores a file without a .meta file in a package that was installed from Git. A GUID must never change once
it is published, because scenes and prefabs refer to it, so existing files are left alone.
"""

import hashlib
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PACKAGE = ROOT / "unity" / "com.zuzify.gamefab"

IMPORTERS = {
    ".cs": "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n"
    "  executionOrder: 0\n  icon: {instanceID: 0}\n",
    ".asmdef": "AssemblyDefinitionImporter:\n  externalObjects: {}\n",
    ".md": "TextScriptImporter:\n  externalObjects: {}\n",
}
TAIL = "  userData: \n  assetBundleName: \n  assetBundleVariant: \n"


def content(path: Path) -> str:
    guid = hashlib.md5(path.relative_to(ROOT).as_posix().encode()).hexdigest()
    head = f"fileFormatVersion: 2\nguid: {guid}\n"
    if path.is_dir():
        return head + "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n" + TAIL
    if path.name == "package.json":
        return head + "PackageManifestImporter:\n  externalObjects: {}\n" + TAIL
    if path.suffix not in IMPORTERS:
        sys.exit(f"No importer is known for {path.name}. Add its file type to {Path(__file__).name}.")
    return head + IMPORTERS[path.suffix] + TAIL


def main() -> None:
    write = "--write" in sys.argv[1:]
    problems = []
    guids: dict[str, str] = {}
    for path in sorted(PACKAGE.rglob("*")):
        name = path.relative_to(PACKAGE).as_posix()
        if path.name.endswith("~") or path.name.startswith("."):
            continue
        if path.suffix == ".meta":
            if not path.with_suffix("").exists():
                problems.append(f"{name} belongs to nothing")
            guid = re.search(r"^guid: ([0-9a-f]{32})$", path.read_text(), re.M)
            if not guid:
                problems.append(f"{name} has no GUID")
            elif guid[1] in guids:
                problems.append(f"{name} has the same GUID as {guids[guid[1]]}")
            else:
                guids[guid[1]] = name
            continue
        meta = path.with_name(path.name + ".meta")
        if not meta.exists():
            if write:
                meta.write_text(content(path), newline="\n")
            else:
                problems.append(f"{name} has no .meta file")
    if problems:
        sys.exit("\n".join(problems))


if __name__ == "__main__":
    main()
