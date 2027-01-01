import json
import os
import sys
import uuid

with open("config-build.json", encoding="utf-8") as f:
    cfg = json.load(f)

version_name = str(cfg.get("versionName") or "").strip()
if not version_name:
    sys.exit("config-build.json 缺少 versionName")

try:
    version_code = int(cfg.get("versionCode"))
except (TypeError, ValueError):
    sys.exit("config-build.json 的 versionCode 必须是整数")

prerelease = bool(cfg.get("prerelease", False))
draft = bool(cfg.get("draft", False))
tag_name = str(cfg.get("tagName") or f"v{version_name}").strip()
release_name = str(cfg.get("releaseName") or f"WinPlay Installer v{version_name}").strip()

notes = cfg.get("releaseNotes", "")
if isinstance(notes, list):
    notes = "\n".join(f"- {str(item).strip()}" for item in notes if str(item).strip())
else:
    notes = str(notes).strip()

outputs = {
    "version_name": version_name,
    "version_code": str(version_code),
    "prerelease": "true" if prerelease else "false",
    "draft": "true" if draft else "false",
    "make_latest": "true" if not prerelease and not draft else "false",
    "tag_name": tag_name,
    "release_name": release_name,
    "release_notes": notes,
}

output_path = os.environ.get("GITHUB_OUTPUT")
if output_path:
    with open(output_path, "a", encoding="utf-8") as f:
        for key, value in outputs.items():
            delimiter = f"WP_{key}_{uuid.uuid4().hex}"
            f.write(f"{key}<<{delimiter}\n{value}\n{delimiter}\n")

for key, value in outputs.items():
    if key != "release_notes":
        print(f"{key}={value}")
