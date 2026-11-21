#!/usr/bin/env python3
"""Verification suite for the W10M Linux GSI build pipeline and cybert flash guide."""

from __future__ import annotations

import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MANIFEST_PATH = ROOT / "rom" / "manifests" / "local_manifest.xml"
BUILD_SCRIPT_PATH = ROOT / "rom" / "scripts" / "build-gsi.sh"
FLASH_GUIDE_PATH = ROOT / "rom" / "scripts" / "flash-cybert.md"


def verify_local_manifest(errors: list[str]) -> None:
    rel = MANIFEST_PATH.relative_to(ROOT).as_posix()
    if not MANIFEST_PATH.is_file():
        errors.append(f"Missing required manifest file: {rel}")
        return

    raw = MANIFEST_PATH.read_bytes()
    text = raw.decode("utf-8", errors="replace")

    try:
        root = ET.fromstring(text)
    except ET.ParseError as exc:
        errors.append(f"{rel}: invalid XML: {exc}")
        return

    if root.tag != "manifest":
        errors.append(f"{rel}: expected root element <manifest>, got <{root.tag}>")

    projects = root.findall("project")
    if not projects:
        errors.append(f"{rel}: must declare <project> entries for TrebleDroid repositories")

    project_blob = "\n".join(
        f"{p.attrib.get('name', '')} {p.attrib.get('path', '')}" for p in projects
    )
    for repo in ("treble_app", "device_phh_treble", "treble_experimentations"):
        if repo not in project_blob:
            errors.append(f"{rel}: missing TrebleDroid <project> reference to '{repo}'")

    lower = text.lower()
    has_a17_note = (
        "android 17" in lower
        and ("api" in lower or "sdk" in lower)
        and ("17" in lower)
    )
    if not has_a17_note:
        errors.append(
            f"{rel}: must document Android 17 / API >= 17 branch compatibility"
        )


def verify_build_script(errors: list[str]) -> None:
    rel = BUILD_SCRIPT_PATH.relative_to(ROOT).as_posix()
    if not BUILD_SCRIPT_PATH.is_file():
        errors.append(f"Missing required build script: {rel}")
        return

    raw = BUILD_SCRIPT_PATH.read_bytes()
    if b"\r\n" in raw or b"\r" in raw:
        errors.append(f"{rel}: contains CR/CRLF line endings; must use strictly LF (\\n)")

    if not raw.endswith(b"\n"):
        errors.append(f"{rel}: must end with a trailing LF newline")

    text = raw.decode("utf-8", errors="replace")
    lines = text.splitlines()

    if not lines or lines[0] != "#!/usr/bin/env bash":
        errors.append(f"{rel}: must begin with '#!/usr/bin/env bash'")

    if "set -euo pipefail" not in text:
        errors.append(f"{rel}: must contain 'set -euo pipefail'")

    # Disk space (>= 350 GB) and RAM checks
    if "350" not in text or "df " not in text:
        errors.append(f"{rel}: must check available disk space (>= 350 GB) using df")

    if not any(tok in text for tok in ("/proc/meminfo", "free -", "MemTotal")):
        errors.append(f"{rel}: must check system RAM (e.g., /proc/meminfo or free)")

    # TrebleDroid Vanilla target
    if "treble_arm64_bvN" not in text:
        errors.append(f"{rel}: must target 'treble_arm64_bvN' (Vanilla, no GApps)")

    if re.search(r"lunch\s+treble_arm64_bg[NS]", text):
        errors.append(f"{rel}: must NOT select GApps lunch target (bgN/bgS); must be Vanilla bvN")

    # vendor/w10m copy and product inherit hook
    if "vendor/w10m" not in text:
        errors.append(f"{rel}: must copy vendor/w10m into the AOSP tree")

    if "$(call inherit-product, vendor/w10m/w10m.mk)" not in text:
        errors.append(
            f"{rel}: must hook '$(call inherit-product, vendor/w10m/w10m.mk)'"
        )

    # Patch dry-run and apply for both repos
    if "git apply --check" not in text:
        errors.append(f"{rel}: must run 'git apply --check' before applying patches")

    if "frameworks_base" not in text:
        errors.append(f"{rel}: must apply patches from rom/patches/frameworks_base")

    if "packages_apps_Launcher3" not in text:
        errors.append(f"{rel}: must apply patches from rom/patches/packages_apps_Launcher3")

    # Build systemimage -> system.img
    if "systemimage" not in text or "system.img" not in text:
        errors.append(f"{rel}: must build 'systemimage' and reference 'system.img'")


def verify_flash_guide(errors: list[str]) -> None:
    rel = FLASH_GUIDE_PATH.relative_to(ROOT).as_posix()
    if not FLASH_GUIDE_PATH.is_file():
        errors.append(f"Missing required flash guide: {rel}")
        return

    text = FLASH_GUIDE_PATH.read_text(encoding="utf-8")
    lower = text.lower()

    if len(text.strip()) < 400:
        errors.append(f"{rel}: guide is unexpectedly brief")

    required_literals = [
        ("vbmeta", "vbmeta backup and flashing instructions"),
        ("--disable-verity", "vbmeta --disable-verity flag"),
        ("--disable-verification", "vbmeta --disable-verification flag"),
        ("fastboot reboot fastboot", "entering fastbootd"),
        ("fastboot delete-logical-partition product_a", "deleting product_a logical partition"),
        ("fastboot flash system", "flashing system.img"),
        ("fastboot -w", "wiping userdata"),
    ]
    for literal, desc in required_literals:
        if literal not in text:
            errors.append(f"{rel}: missing required command/flag '{literal}' ({desc})")

    # Bootloader unlock warnings: data wipe, warranty, Play Integrity
    if "play integrity" not in lower:
        errors.append(f"{rel}: must warn about Play Integrity impact of bootloader unlock")
    if not any(tok in lower for tok in ("garantia", "warranty")):
        errors.append(f"{rel}: must warn about warranty impact of bootloader unlock")
    if not any(tok in lower for tok in ("wipe", "apag", "format", "zerar")):
        errors.append(f"{rel}: must warn about full data wipe on bootloader unlock")

    # Lenovo/Motorola Software Fix (RSA) stock recovery
    if not ("software fix" in lower and "rsa" in lower):
        errors.append(
            f"{rel}: must document Lenovo/Motorola Software Fix (RSA) stock recovery"
        )

    # Device & hardware context
    if "cybert" not in lower or "xt2507" not in lower:
        errors.append(f"{rel}: must reference Motorola Edge 60 Pro (cybert / XT2507)")

    if "udfps" not in lower or "ims" not in lower:
        errors.append(
            f"{rel}: must document mandatory v1 hardware (UDFPS + MediaTek IMS)"
        )


def main() -> int:
    errors: list[str] = []

    verify_local_manifest(errors)
    verify_build_script(errors)
    verify_flash_guide(errors)

    if errors:
        print("Build pipeline verification FAILED:")
        for err in errors:
            print(f"  - {err}")
        return 1

    print(
        "Build pipeline verification PASSED: local_manifest.xml, build-gsi.sh (LF-only), "
        "and flash-cybert.md verified."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
