#!/usr/bin/env python3
"""Verification suite for W10M RRO overlays and 1220x2712 pOLED boot animation."""

from __future__ import annotations

import re
import struct
import sys
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
VENDOR_DIR = ROOT / "rom" / "vendor_w10m"
OVERLAY_DIR = VENDOR_DIR / "overlay"
W10M_MK = VENDOR_DIR / "w10m.mk"
BOOTANIM_ZIP = VENDOR_DIR / "media" / "bootanimation.zip"

ANDROID_NS = "{http://schemas.android.com/apk/res/android}"
PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
MAX_BOOTANIM_BYTES = 250 * 1024

EXPECTED_OVERLAYS = {
    "W10mFrameworkOverlay": "android",
    "W10mSystemUIOverlay": "com.android.systemui",
    "W10mSettingsOverlay": "com.android.settings",
}

EXPECTED_SYSBAR_DRAWABLES = [
    "ic_sysbar_back.xml",
    "ic_sysbar_home.xml",
    "ic_sysbar_recent.xml",
]


def parse_product_packages(mk_text: str) -> list[str]:
    """Extract all package names assigned to PRODUCT_PACKAGES in w10m.mk."""
    packages: list[str] = []
    lines = mk_text.splitlines()
    i = 0
    while i < len(lines):
        line = lines[i].split("#", 1)[0].strip()
        if re.match(r"^PRODUCT_PACKAGES\s*\+?=", line):
            rhs = re.split(r"\+?=", line, maxsplit=1)[1].strip()
            block = [rhs]
            while block[-1].endswith("\\") and i + 1 < len(lines):
                block[-1] = block[-1][:-1].strip()
                i += 1
                next_line = lines[i].split("#", 1)[0].strip()
                block.append(next_line)
            for item in block:
                for token in item.split():
                    if token:
                        packages.append(token)
        i += 1
    return packages


def verify_overlay(name: str, expected_target: str, errors: list[str]) -> None:
    ov_dir = OVERLAY_DIR / name
    bp_path = ov_dir / "Android.bp"
    manifest_path = ov_dir / "AndroidManifest.xml"
    colors_path = ov_dir / "res" / "values" / "colors.xml"
    dimens_path = ov_dir / "res" / "values" / "dimens.xml"

    for p in [bp_path, manifest_path, colors_path, dimens_path]:
        if not p.is_file():
            errors.append(f"Missing required overlay file: {p.relative_to(ROOT)}")

    if bp_path.is_file():
        bp_text = bp_path.read_text(encoding="utf-8")
        m = re.search(r"runtime_resource_overlay\s*\{([^}]*)\}", bp_text, re.DOTALL)
        if not m:
            errors.append(f"{bp_path.relative_to(ROOT)} must define a runtime_resource_overlay module")
        else:
            body = m.group(1)
            name_m = re.search(r'\bname\s*:\s*"([^"]+)"', body)
            if not name_m or name_m.group(1) != name:
                errors.append(
                    f"{bp_path.relative_to(ROOT)} runtime_resource_overlay name mismatch: "
                    f"got {name_m.group(1) if name_m else None}, expected {name}"
                )

    if manifest_path.is_file():
        try:
            tree = ET.parse(manifest_path)
            root = tree.getroot()
            if root.tag != "manifest":
                errors.append(f"{manifest_path.relative_to(ROOT)} root tag must be <manifest>, got <{root.tag}>")
            overlay_el = root.find("overlay")
            if overlay_el is None:
                errors.append(f"{manifest_path.relative_to(ROOT)} missing <overlay> element")
            else:
                target = overlay_el.attrib.get(f"{ANDROID_NS}targetPackage")
                is_static = overlay_el.attrib.get(f"{ANDROID_NS}isStatic")
                if target != expected_target:
                    errors.append(
                        f"{manifest_path.relative_to(ROOT)} targetPackage mismatch: "
                        f"got {target!r}, expected {expected_target!r}"
                    )
                if is_static != "true":
                    errors.append(
                        f"{manifest_path.relative_to(ROOT)} must set android:isStatic=\"true\", got {is_static!r}"
                    )
        except ET.ParseError as exc:
            errors.append(f"Invalid XML in {manifest_path.relative_to(ROOT)}: {exc}")

    if colors_path.is_file():
        try:
            tree = ET.parse(colors_path)
            root = tree.getroot()
            if root.tag != "resources":
                errors.append(f"{colors_path.relative_to(ROOT)} root tag must be <resources>")
            color_vals = [
                (el.text or "").strip().lower()
                for el in root.findall("color")
            ]
            if "#ff000000" not in color_vals:
                errors.append(f"{colors_path.relative_to(ROOT)} must define #ff000000 color")
        except ET.ParseError as exc:
            errors.append(f"Invalid XML in {colors_path.relative_to(ROOT)}: {exc}")

    if dimens_path.is_file():
        try:
            tree = ET.parse(dimens_path)
            root = tree.getroot()
            if root.tag != "resources":
                errors.append(f"{dimens_path.relative_to(ROOT)} root tag must be <resources>")
            dimen_vals = [
                (el.text or "").strip().lower()
                for el in root.findall("dimen")
            ]
            if "0dp" not in dimen_vals:
                errors.append(f"{dimens_path.relative_to(ROOT)} must define 0dp dimension")
        except ET.ParseError as exc:
            errors.append(f"Invalid XML in {dimens_path.relative_to(ROOT)}: {exc}")


def verify_sysbar_drawables(errors: list[str]) -> None:
    drawable_dir = OVERLAY_DIR / "W10mSystemUIOverlay" / "res" / "drawable"
    for filename in EXPECTED_SYSBAR_DRAWABLES:
        path = drawable_dir / filename
        if not path.is_file():
            errors.append(f"Missing required navbar drawable: {path.relative_to(ROOT)}")
            continue
        try:
            tree = ET.parse(path)
            root = tree.getroot()
            if root.tag != "vector":
                errors.append(f"{path.relative_to(ROOT)} root tag must be <vector>, got <{root.tag}>")
            paths = root.findall(".//path")
            if not paths:
                errors.append(f"{path.relative_to(ROOT)} must contain at least one <path> element")
        except ET.ParseError as exc:
            errors.append(f"Invalid XML in {path.relative_to(ROOT)}: {exc}")


def verify_w10m_mk(errors: list[str]) -> None:
    if not W10M_MK.is_file():
        errors.append(f"Missing {W10M_MK.relative_to(ROOT)}")
        return
    mk_text = W10M_MK.read_text(encoding="utf-8")
    mk_packages = parse_product_packages(mk_text)
    for ov_name in EXPECTED_OVERLAYS:
        if ov_name not in mk_packages:
            errors.append(f"w10m.mk PRODUCT_PACKAGES missing overlay: {ov_name}")
    expected_copy = "vendor/w10m/media/bootanimation.zip:$(TARGET_COPY_OUT_SYSTEM)/media/bootanimation.zip"
    if expected_copy not in mk_text:
        errors.append(f"w10m.mk PRODUCT_COPY_FILES missing bootanimation rule: {expected_copy}")


def verify_bootanimation(errors: list[str]) -> None:
    if not BOOTANIM_ZIP.is_file():
        errors.append(f"Missing boot animation archive: {BOOTANIM_ZIP.relative_to(ROOT)}")
        return

    size_bytes = BOOTANIM_ZIP.stat().st_size
    if size_bytes > MAX_BOOTANIM_BYTES:
        errors.append(
            f"bootanimation.zip is too large: {size_bytes} bytes (max {MAX_BOOTANIM_BYTES} bytes)"
        )

    try:
        with zipfile.ZipFile(BOOTANIM_ZIP, "r") as zf:
            infos = zf.infolist()
            if not infos:
                errors.append("bootanimation.zip is empty")
                return

            for info in infos:
                if info.compress_type != zipfile.ZIP_STORED:
                    errors.append(
                        f"bootanimation.zip entry {info.filename!r} uses compress_type={info.compress_type}, "
                        f"must be 0 (ZIP_STORED)"
                    )

            names = {info.filename for info in infos}
            if "desc.txt" not in names:
                errors.append("bootanimation.zip missing desc.txt")
            else:
                desc_text = zf.read("desc.txt").decode("utf-8", errors="replace")
                lines = [ln.strip() for ln in desc_text.splitlines() if ln.strip()]
                if not lines or lines[0] != "1220 2712 60":
                    errors.append(
                        f"bootanimation.zip desc.txt must start with '1220 2712 60', "
                        f"got {lines[0] if lines else '<empty>'!r}"
                    )

            part0_pngs = sorted(n for n in names if n.startswith("part0/") and n.endswith(".png"))
            part1_pngs = sorted(n for n in names if n.startswith("part1/") and n.endswith(".png"))
            if not part0_pngs:
                errors.append("bootanimation.zip missing part0/*.png frames")
            if not part1_pngs:
                errors.append("bootanimation.zip missing part1/*.png frames")

            for png_name in part0_pngs + part1_pngs:
                data = zf.read(png_name)
                if len(data) < 24 or not data.startswith(PNG_SIGNATURE) or data[12:16] != b"IHDR":
                    errors.append(f"bootanimation.zip entry {png_name!r} is not a valid PNG")
                    continue
                width, height = struct.unpack(">II", data[16:24])
                if (width, height) != (1220, 2712):
                    errors.append(
                        f"bootanimation.zip frame {png_name!r} has dimensions {width}x{height}, expected 1220x2712"
                    )
    except zipfile.BadZipFile as exc:
        errors.append(f"bootanimation.zip is not a valid ZIP archive: {exc}")


def main() -> int:
    errors: list[str] = []

    for ov_name, target_pkg in EXPECTED_OVERLAYS.items():
        verify_overlay(ov_name, target_pkg, errors)

    verify_sysbar_drawables(errors)
    verify_w10m_mk(errors)
    verify_bootanimation(errors)

    if errors:
        for err in errors:
            print(f"[FAIL] {err}", file=sys.stderr)
        return 1

    size_kb = BOOTANIM_ZIP.stat().st_size / 1024
    print(
        f"[PASS] Verified 3 W10M RRO overlays, 3 navbar vector drawables, w10m.mk registration, "
        f"and 1220x2712 pOLED ZIP_STORED bootanimation.zip ({size_kb:.1f} KB)."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
