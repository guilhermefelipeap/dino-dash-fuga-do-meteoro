#!/usr/bin/env python3
"""Verification suite for W10M SystemUI (frameworks/base) and Launcher3 (Quickstep) source patches."""

from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PATCHES_DIR = ROOT / "rom" / "patches"
README_PATH = PATCHES_DIR / "README.md"

EXPECTED_PATCHES = [
    PATCHES_DIR / "frameworks_base" / "0001-w10m-keyguard-bottom-left-clock-preserve-udfps.patch",
    PATCHES_DIR / "frameworks_base" / "0002-w10m-action-center-flat-qs-tiles.patch",
    PATCHES_DIR / "frameworks_base" / "0003-w10m-navbar-search-assist-button.patch",
    PATCHES_DIR / "frameworks_base" / "0004-w10m-top-volume-and-slide-shutdown.patch",
    PATCHES_DIR / "packages_apps_Launcher3" / "0001-w10m-recents-horizontal-close-button.patch",
    PATCHES_DIR / "packages_apps_Launcher3" / "0002-w10m-remove-home-category-from-quickstep.patch",
]

HUNK_HEADER_RE = re.compile(r"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@")


def verify_unified_diff(patch_path: Path, errors: list[str]) -> str:
    """Validate LF line endings, unified diff markers, non-empty +/- hunks, and hunk line counts."""
    rel = patch_path.relative_to(ROOT).as_posix()
    raw = patch_path.read_bytes()

    if b"\r\n" in raw or b"\r" in raw:
        errors.append(f"{rel}: contains CR/CRLF line endings; must use LF (\\n) only")

    if not raw.endswith(b"\n"):
        errors.append(f"{rel}: must end with a trailing LF newline")

    text = raw.decode("utf-8", errors="replace")
    lines = text.splitlines()

    has_old_header = any(line.startswith("--- a/") for line in lines)
    has_new_header = any(line.startswith("+++ b/") for line in lines)
    has_hunk_header = any(line.startswith("@@ ") for line in lines)

    if not has_old_header:
        errors.append(f"{rel}: missing unified diff header '--- a/...'")
    if not has_new_header:
        errors.append(f"{rel}: missing unified diff header '+++ b/...'")
    if not has_hunk_header:
        errors.append(f"{rel}: missing unified diff hunk header '@@ ... @@'")

    added_lines = 0
    removed_lines = 0
    in_hunk = False
    expected_old = 0
    expected_new = 0
    seen_old = 0
    seen_new = 0
    hunk_start_line = 0

    def close_hunk() -> None:
        nonlocal in_hunk
        if not in_hunk:
            return
        if seen_old != expected_old or seen_new != expected_new:
            errors.append(
                f"{rel}:{hunk_start_line}: hunk line count mismatch "
                f"(expected -{expected_old}/+{expected_new}, got -{seen_old}/+{seen_new})"
            )
        in_hunk = False

    for idx, line in enumerate(lines, start=1):
        m = HUNK_HEADER_RE.match(line)
        if m:
            close_hunk()
            expected_old = int(m.group(2)) if m.group(2) is not None else 1
            expected_new = int(m.group(4)) if m.group(4) is not None else 1
            seen_old = 0
            seen_new = 0
            hunk_start_line = idx
            in_hunk = True
            continue

        if in_hunk:
            if line.startswith(("diff --git ", "--- ", "+++ ", "-- ")):
                close_hunk()
                continue
            if line.startswith("+"):
                added_lines += 1
                seen_new += 1
            elif line.startswith("-"):
                removed_lines += 1
                seen_old += 1
            elif line.startswith(" "):
                seen_old += 1
                seen_new += 1
            elif line == r"\ No newline at end of file":
                continue
            else:
                close_hunk()

    close_hunk()

    if added_lines == 0:
        errors.append(f"{rel}: has no added ('+') lines in diff hunks")
    if removed_lines == 0:
        errors.append(f"{rel}: has no removed ('-') lines in diff hunks")

    return text


def verify_patch_semantics(patch_path: Path, text: str, errors: list[str]) -> None:
    rel = patch_path.relative_to(ROOT).as_posix()
    name = patch_path.name
    lower = text.lower()

    if name == "0001-w10m-keyguard-bottom-left-clock-preserve-udfps.patch":
        if "packages/SystemUI/" not in text:
            errors.append(f"{rel}: must target packages/SystemUI/ files")
        if "udfps" not in lower:
            errors.append(f"{rel}: must explicitly reference UDFPS preservation")
        if not any(tok in text for tok in ("Gravity.BOTTOM", "BOTTOM", "bottom_left", "ConstraintSet.BOTTOM")):
            errors.append(f"{rel}: must align keyguard clock to bottom-left")
        if not any(tok in lower for tok in ("hbm", "udfps", "bounds", "visibility")):
            errors.append(f"{rel}: must preserve UDFPS bounds/visibility/HBM")

    elif name == "0002-w10m-action-center-flat-qs-tiles.patch":
        if "packages/SystemUI/" not in text:
            errors.append(f"{rel}: must target packages/SystemUI/ files")
        if not ("0f" in text or "0dp" in text):
            errors.append(f"{rel}: must enforce 0f / 0dp flat QS tile corner radius")
        if not re.search(r"(num_columns|mColumns|columns)[^\n]*4|4[^\n]*(column|quick_settings_num_columns)", lower):
            errors.append(f"{rel}: must enforce 4-column Action Center QS layout")

    elif name == "0003-w10m-navbar-search-assist-button.patch":
        if "packages/SystemUI/" not in text:
            errors.append(f"{rel}: must target packages/SystemUI/ files")
        if "Intent.ACTION_ASSIST" not in text:
            errors.append(f"{rel}: must dispatch Intent.ACTION_ASSIST")
        if "onBackLongClick" not in text or "toggleRecentApps" not in text:
            errors.append(f"{rel}: must bind Back-button long-press (onBackLongClick) to toggleRecentApps")

    elif name == "0004-w10m-top-volume-and-slide-shutdown.patch":
        if "packages/SystemUI/" not in text:
            errors.append(f"{rel}: must target packages/SystemUI/ files")
        if "Gravity.TOP" not in text:
            errors.append(f"{rel}: must set Gravity.TOP for volume dialog")
        if not ("slide" in lower and ("shutdown" in lower or "power off" in lower)):
            errors.append(f"{rel}: must implement slide-to-shutdown prompt")

    elif name == "0001-w10m-recents-horizontal-close-button.patch":
        if not re.search(r"quickstep/.*/TaskView\.(java|kt)", text):
            errors.append(
                f"{rel}: must target packages/apps/Launcher3 quickstep/.../TaskView.java or TaskView.kt"
            )
        if not any(tok in lower for tok in ("close", "dismiss")):
            errors.append(f"{rel}: must add top-right X close/dismiss button")

    elif name == "0002-w10m-remove-home-category-from-quickstep.patch":
        if "AndroidManifest.xml" not in text:
            errors.append(f"{rel}: must target Launcher3QuickStep AndroidManifest.xml")
        if "android.intent.category.HOME" not in text:
            errors.append(f"{rel}: must remove android.intent.category.HOME from Launcher3QuickStep")


def verify_readme(errors: list[str]) -> None:
    rel = README_PATH.relative_to(ROOT).as_posix()
    if not README_PATH.is_file():
        errors.append(f"Missing required documentation file: {rel}")
        return

    text = README_PATH.read_text(encoding="utf-8")
    if len(text.strip()) < 200:
        errors.append(f"{rel}: documentation is too brief")

    for patch in EXPECTED_PATCHES:
        if patch.name not in text:
            errors.append(f"{rel}: must document patch '{patch.name}'")

    lower = text.lower()
    for required_topic, keywords in [
        ("UDFPS preservation checklist", ["udfps", "hbm"]),
        ("Android 17 SceneContainer/Compose SystemUI rebase notes", ["scenecontainer", "compose"]),
        ("Launcher3 Quickstep target path", ["launcher3", "quickstep", "taskview"]),
        ("Intent.ACTION_ASSIST / UniversalSearchActivity wiring", ["action_assist", "com.w10m.launcher"]),
    ]:
        if not all(kw in lower for kw in keywords):
            errors.append(f"{rel}: missing required section/keywords for {required_topic} ({keywords})")


def main() -> int:
    errors: list[str] = []

    for patch_path in EXPECTED_PATCHES:
        if not patch_path.is_file():
            errors.append(f"Missing required patch file: {patch_path.relative_to(ROOT).as_posix()}")
            continue
        text = verify_unified_diff(patch_path, errors)
        verify_patch_semantics(patch_path, text, errors)

    verify_readme(errors)

    if errors:
        print("Patch verification FAILED:")
        for err in errors:
            print(f"  - {err}")
        return 1

    print(
        f"Patch verification PASSED: {len(EXPECTED_PATCHES)} patches "
        f"(LF-only, valid unified diffs, semantic checks) + rom/patches/README.md verified."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
