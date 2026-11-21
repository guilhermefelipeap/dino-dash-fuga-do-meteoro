#!/usr/bin/env python3
"""Verification suite for rom/vendor_w10m AOSP packaging, permissions, and APK exporter."""

from __future__ import annotations

import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
VENDOR_DIR = ROOT / "rom" / "vendor_w10m"
W10M_MK = VENDOR_DIR / "w10m.mk"
ANDROID_BP = VENDOR_DIR / "Android.bp"
PRIVAPP_XML = VENDOR_DIR / "permissions" / "privapp-permissions-w10m.xml"
DEFAULT_PERMS_XML = VENDOR_DIR / "permissions" / "default-permissions-w10m.xml"
EXPORT_SCRIPT = ROOT / "rom" / "scripts" / "export-apks.ps1"

EXPECTED_MODULES = [
    "W10mLauncher",
    "W10mSettings",
    "W10mPhonePeople",
    "W10mMessages",
    "W10mClockWeather",
    "W10mCalculator",
    "W10mFiles",
    "W10mPhotos",
]

EXPECTED_OVERLAYS = [
    "W10mFrameworkOverlay",
    "W10mSystemUIOverlay",
    "W10mSettingsOverlay",
]

EXPECTED_PACKAGES = [
    "com.w10m.launcher",
    "com.w10m.settings",
    "com.w10m.phone",
    "com.w10m.messages",
    "com.w10m.clockweather",
    "com.w10m.calculator",
    "com.w10m.files",
    "com.w10m.photos",
]

EXPECTED_OVERRIDES = {
    "W10mLauncher": ["Launcher3", "Home"],
    "W10mPhonePeople": ["Dialer"],
    "W10mMessages": ["Messaging"],
    "W10mClockWeather": ["DeskClock"],
    "W10mCalculator": ["ExactCalculator"],
    "W10mPhotos": ["Gallery2"],
}

EXPECTED_GRADLE_MODULES = [
    "w10m-launcher",
    "w10m-settings",
    "w10m-phone-people",
    "w10m-messages",
    "w10m-clock-weather",
    "w10m-calculator",
    "w10m-files",
    "w10m-photos",
]

REQUIRED_PROPS = [
    "persist.sys.phh.ims.floss=true",
    "persist.sys.phh.ims.mtk=true",
    "persist.sys.phh.fod.mediatek=true",
]

REQUIRED_DEFAULT_PERM_PACKAGES = {
    "com.w10m.launcher",
    "com.w10m.phone",
    "com.w10m.messages",
    "com.w10m.clockweather",
    "com.w10m.files",
    "com.w10m.photos",
}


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


def parse_android_app_imports(bp_text: str) -> dict[str, str]:
    """Return mapping of android_app_import module name -> raw stanza body."""
    stanzas: dict[str, str] = {}
    pattern = re.compile(r"android_app_import\s*\{", re.MULTILINE)
    for match in pattern.finditer(bp_text):
        start = match.end()
        depth = 1
        idx = start
        while idx < len(bp_text) and depth > 0:
            ch = bp_text[idx]
            if ch == "{":
                depth += 1
            elif ch == "}":
                depth -= 1
            idx += 1
        body = bp_text[start : idx - 1]
        name_match = re.search(r'\bname\s*:\s*"([^"]+)"', body)
        if name_match:
            stanzas[name_match.group(1)] = body
    return stanzas


def parse_string_list_prop(stanza_body: str, prop: str) -> list[str]:
    """Extract a Blueprint string list property such as overrides: [...]."""
    match = re.search(rf"\b{re.escape(prop)}\s*:\s*\[([^\]]*)\]", stanza_body, re.DOTALL)
    if not match:
        return []
    return re.findall(r'"([^"]+)"', match.group(1))


def main() -> int:
    errors: list[str] = []

    for path in [W10M_MK, ANDROID_BP, PRIVAPP_XML, DEFAULT_PERMS_XML, EXPORT_SCRIPT]:
        if not path.is_file():
            errors.append(f"Missing required file: {path.relative_to(ROOT)}")

    if errors:
        for err in errors:
            print(f"[FAIL] {err}", file=sys.stderr)
        return 1

    mk_text = W10M_MK.read_text(encoding="utf-8")
    bp_text = ANDROID_BP.read_text(encoding="utf-8")
    export_text = EXPORT_SCRIPT.read_text(encoding="utf-8")

    # 1. Exact 1:1 parity of all 8 app modules between w10m.mk and Android.bp (allowing registered RRO overlays)
    mk_packages = parse_product_packages(mk_text)
    bp_imports = parse_android_app_imports(bp_text)
    mk_app_packages = [p for p in mk_packages if p not in EXPECTED_OVERLAYS]

    if len(mk_packages) != len(set(mk_packages)):
        errors.append(f"w10m.mk PRODUCT_PACKAGES contains duplicate entries: {mk_packages}")
    if sorted(mk_app_packages) != sorted(EXPECTED_MODULES):
        errors.append(
            f"w10m.mk PRODUCT_PACKAGES app modules mismatch: got {mk_app_packages}, expected {EXPECTED_MODULES}"
        )
    if sorted(bp_imports.keys()) != sorted(EXPECTED_MODULES):
        errors.append(
            f"Android.bp android_app_import mismatch: got {list(bp_imports.keys())}, expected {EXPECTED_MODULES}"
        )
    if set(mk_app_packages) != set(bp_imports.keys()):
        errors.append(
            f"Parity mismatch between w10m.mk ({set(mk_app_packages)}) and Android.bp ({set(bp_imports.keys())})"
        )

    # 2. Verify each android_app_import stanza details
    for mod in EXPECTED_MODULES:
        body = bp_imports.get(mod)
        if body is None:
            continue
        expected_apk = f"prebuilts/{mod}/{mod}.apk"
        if not re.search(rf'\bapk\s*:\s*"{re.escape(expected_apk)}"', body):
            errors.append(f"{mod} in Android.bp must declare apk: \"{expected_apk}\"")
        if not re.search(r'\bcertificate\s*:\s*"platform"', body):
            errors.append(f'{mod} in Android.bp must declare certificate: "platform"')
        if re.search(r"\bpresigned\s*:\s*true\b", body):
            errors.append(f'{mod} in Android.bp must NOT declare presigned: true (use certificate: "platform")')
        if not re.search(r"\bprivileged\s*:\s*true\b", body):
            errors.append(f"{mod} in Android.bp must declare privileged: true")
        if not re.search(r"\bdex_preopt\s*:\s*\{\s*enabled\s*:\s*false\s*,?\s*\}", body, re.DOTALL):
            errors.append(f"{mod} in Android.bp must declare dex_preopt: {{ enabled: false }}")
        if mod in EXPECTED_OVERRIDES:
            actual_overrides = parse_string_list_prop(body, "overrides")
            if actual_overrides != EXPECTED_OVERRIDES[mod]:
                errors.append(
                    f"{mod} overrides mismatch: got {actual_overrides}, expected {EXPECTED_OVERRIDES[mod]}"
                )
            if mod == "W10mLauncher" and "Launcher3QuickStep" in actual_overrides:
                errors.append(
                    "W10mLauncher must NOT override Launcher3QuickStep (needed for Quickstep Recents)"
                )

    # 3. Verify privapp-permissions-w10m.xml
    try:
        privapp_tree = ET.parse(PRIVAPP_XML)
        privapp_root = privapp_tree.getroot()
        if privapp_root.tag != "permissions":
            errors.append(f"privapp-permissions-w10m.xml root tag must be <permissions>, got <{privapp_root.tag}>")
        privapp_pkgs = [
            el.attrib.get("package")
            for el in privapp_root.findall("privapp-permissions")
            if el.attrib.get("package")
        ]
        missing_priv = [p for p in EXPECTED_PACKAGES if p not in privapp_pkgs]
        if missing_priv:
            errors.append(f"privapp-permissions-w10m.xml missing packages: {missing_priv}")
    except ET.ParseError as exc:
        errors.append(f"Invalid XML in privapp-permissions-w10m.xml: {exc}")

    # 4. Verify default-permissions-w10m.xml
    try:
        default_tree = ET.parse(DEFAULT_PERMS_XML)
        default_root = default_tree.getroot()
        if default_root.tag != "exceptions":
            errors.append(f"default-permissions-w10m.xml root tag must be <exceptions>, got <{default_root.tag}>")
        default_pkgs = {}
        for exc_el in default_root.findall("exception"):
            pkg = exc_el.attrib.get("package")
            if pkg:
                perms = [p.attrib.get("name") for p in exc_el.findall("permission") if p.attrib.get("name")]
                default_pkgs[pkg] = perms
        missing_default = sorted(REQUIRED_DEFAULT_PERM_PACKAGES - set(default_pkgs.keys()))
        if missing_default:
            errors.append(f"default-permissions-w10m.xml missing core role packages: {missing_default}")
        for pkg, perms in default_pkgs.items():
            if not perms:
                errors.append(f"default-permissions-w10m.xml exception for {pkg} grants no permissions")
    except ET.ParseError as exc:
        errors.append(f"Invalid XML in default-permissions-w10m.xml: {exc}")

    # 5. Verify w10m.mk props & permission XML copy rules
    for prop in REQUIRED_PROPS:
        if prop not in mk_text:
            errors.append(f"w10m.mk missing required property: {prop}")

    if "$(TARGET_COPY_OUT_SYSTEM)/etc/permissions/privapp-permissions-w10m.xml" not in mk_text:
        errors.append(
            "w10m.mk must copy privapp-permissions-w10m.xml to $(TARGET_COPY_OUT_SYSTEM)/etc/permissions/privapp-permissions-w10m.xml"
        )
    if "$(TARGET_COPY_OUT_SYSTEM)/etc/default-permissions/default-permissions-w10m.xml" not in mk_text:
        errors.append(
            "w10m.mk must copy default-permissions-w10m.xml to $(TARGET_COPY_OUT_SYSTEM)/etc/default-permissions/default-permissions-w10m.xml"
        )

    # 6. Verify export-apks.ps1 references all 8 Gradle modules
    for gradle_mod in EXPECTED_GRADLE_MODULES:
        if gradle_mod not in export_text:
            errors.append(f"export-apks.ps1 missing Gradle module reference: {gradle_mod}")

    if errors:
        for err in errors:
            print(f"[FAIL] {err}", file=sys.stderr)
        return 1

    print(
        f"[PASS] Verified vendor_w10m parity ({len(EXPECTED_MODULES)} modules), "
        f"privapp/default permissions XML, TrebleDroid MTK IMS + UDFPS props, and export-apks.ps1."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
