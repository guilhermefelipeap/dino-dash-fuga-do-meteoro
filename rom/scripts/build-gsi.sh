#!/usr/bin/env bash
set -euo pipefail

# ==============================================================================
# W10M TrebleDroid Vanilla GSI Build Pipeline (Linux / WSL2 / Cloud VM)
# ------------------------------------------------------------------------------
# Target device : Motorola Edge 60 Pro (cybert / XT2507)
# SoC           : MediaTek Dimensity 8350 Extreme (ARM64)
# Stock vendor  : Android 17 -> GSI base MUST target Android 17 (API >= 17)
# GSI flavor    : treble_arm64_bvN (Vanilla, NO GApps / NO MicroG)
# Mandatory v1  : Optical UDFPS + HBM dimlayer, 5G/VoLTE MediaTek IMS (ims-mtk)
# ==============================================================================

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/../.." && pwd)"

AOSP_DIR="${AOSP_DIR:-${HOME}/aosp-w10m}"
AOSP_MANIFEST_URL="${AOSP_MANIFEST_URL:-https://android.googlesource.com/platform/manifest}"
AOSP_BRANCH="${AOSP_BRANCH:-android-17.0.0_r1}"
LUNCH_TARGET="${LUNCH_TARGET:-treble_arm64_bvN-userdebug}"
JOBS="${JOBS:-$(nproc)}"
SKIP_SYNC="${SKIP_SYNC:-0}"
DRY_RUN_PATCHES_ONLY="${DRY_RUN_PATCHES_ONLY:-0}"

MIN_DISK_GB=350
RECOMMENDED_RAM_GB=32
MIN_RAM_GB=16

log()  { printf '[w10m-build] %s\n' "$*"; }
warn() { printf '[w10m-build] WARNING: %s\n' "$*" >&2; }
die()  { printf '[w10m-build] ERROR: %s\n' "$*" >&2; exit 1; }

check_environment() {
  log "Checking host environment (Linux, tools, disk >= ${MIN_DISK_GB} GB, RAM)..."

  if [[ "$(uname -s)" != "Linux" ]]; then
    die "This build script must run on Linux (native Linux, WSL2, or Cloud Linux VM)."
  fi

  local tool
  for tool in git repo python3 df awk rsync; do
    if ! command -v "${tool}" >/dev/null 2>&1; then
      die "Required tool '${tool}' not found in PATH."
    fi
  done

  # Disk space check (>= 350 GB free on AOSP_DIR or its nearest existing parent)
  local check_path="${AOSP_DIR}"
  while [[ ! -d "${check_path}" && "${check_path}" != "/" ]]; do
    check_path="$(dirname "${check_path}")"
  done

  local avail_gb
  avail_gb="$(df -BG --output=avail "${check_path}" | tail -n 1 | tr -dc '0-9')"
  if [[ -z "${avail_gb}" ]]; then
    die "Unable to determine available disk space for '${check_path}'."
  fi
  log "Available disk space at ${check_path}: ${avail_gb} GB (minimum required: ${MIN_DISK_GB} GB)"
  if (( avail_gb < MIN_DISK_GB )); then
    die "Insufficient disk space: ${avail_gb} GB available, at least ${MIN_DISK_GB} GB required."
  fi

  # RAM check via /proc/meminfo and free
  if [[ -r /proc/meminfo ]]; then
    local mem_kb mem_gb
    mem_kb="$(awk '/^MemTotal:/ { print $2 }' /proc/meminfo)"
    mem_gb="$(( mem_kb / 1024 / 1024 ))"
    log "Detected system RAM: ${mem_gb} GB (minimum: ${MIN_RAM_GB} GB, recommended: ${RECOMMENDED_RAM_GB} GB)"
    if command -v free >/dev/null 2>&1; then
      free -h
    fi
    if (( mem_gb < MIN_RAM_GB )); then
      die "Insufficient RAM (${mem_gb} GB). At least ${MIN_RAM_GB} GB RAM (32 GB+ recommended) is required for AOSP 17 builds."
    elif (( mem_gb < RECOMMENDED_RAM_GB )); then
      warn "Less than ${RECOMMENDED_RAM_GB} GB RAM detected; ensure adequate swap space and consider lowering JOBS (current: ${JOBS})."
    fi
  else
    warn "/proc/meminfo is not readable; skipping RAM verification."
  fi

  # Enforce Vanilla target (treble_arm64_bvN) — never GApps
  if [[ "${LUNCH_TARGET}" != treble_arm64_bvN* ]]; then
    die "LUNCH_TARGET must be a Vanilla TrebleDroid target starting with 'treble_arm64_bvN' (got '${LUNCH_TARGET}')."
  fi
}

sync_aosp_tree() {
  mkdir -p "${AOSP_DIR}"
  cd "${AOSP_DIR}"

  if [[ "${SKIP_SYNC}" == "1" ]]; then
    log "SKIP_SYNC=1 set; skipping repo init/sync."
    return 0
  fi

  log "Initializing AOSP manifest (${AOSP_BRANCH} — Android 17 / API >= 17)..."
  repo init -u "${AOSP_MANIFEST_URL}" -b "${AOSP_BRANCH}" --depth=1

  mkdir -p "${AOSP_DIR}/.repo/local_manifests"
  cp -f "${REPO_ROOT}/rom/manifests/local_manifest.xml" \
    "${AOSP_DIR}/.repo/local_manifests/w10m_trebledroid.xml"

  log "Syncing AOSP + TrebleDroid repositories (jobs=${JOBS})..."
  repo sync -c --force-sync --no-clone-bundle --no-tags -j"${JOBS}"
}

install_vendor_w10m() {
  local src_vendor="${REPO_ROOT}/rom/vendor_w10m"
  local dst_vendor="${AOSP_DIR}/vendor/w10m"

  [[ -f "${src_vendor}/w10m.mk" ]] || die "Missing ${src_vendor}/w10m.mk"

  log "Copying vendor/w10m overlay tree into ${dst_vendor}..."
  mkdir -p "${dst_vendor}"
  rsync -a --delete "${src_vendor}/" "${dst_vendor}/"

  local treble_base_mk="${AOSP_DIR}/device/phh/treble/base.mk"
  local inherit_line='$(call inherit-product, vendor/w10m/w10m.mk)'

  [[ -f "${treble_base_mk}" ]] || die "Missing ${treble_base_mk}. Ensure TrebleDroid local_manifest synced cleanly."

  if ! grep -Fq "${inherit_line}" "${treble_base_mk}"; then
    log "Hooking vendor/w10m/w10m.mk into device/phh/treble/base.mk..."
    printf '\n# W10M Vanilla GSI product overlay (apps, RROs, bootanimation, MTK IMS & UDFPS props)\n%s\n' \
      "${inherit_line}" >> "${treble_base_mk}"
  else
    log "device/phh/treble/base.mk already includes vendor/w10m/w10m.mk."
  fi
}

apply_patch_series() {
  local repo_rel="$1"
  local patch_dir="$2"
  local target_repo="${AOSP_DIR}/${repo_rel}"

  [[ -d "${target_repo}" ]] || die "Target AOSP repository not found: ${target_repo}"
  [[ -d "${patch_dir}" ]] || die "Patch directory not found: ${patch_dir}"

  shopt -s nullglob
  local patches=("${patch_dir}"/*.patch)
  shopt -u nullglob

  if (( ${#patches[@]} == 0 )); then
    warn "No .patch files found in ${patch_dir}"
    return 0
  fi

  log "Dry-run checking ${#patches[@]} patch(es) for ${repo_rel} with 'git apply --check'..."
  local failures=0
  local patch
  for patch in "${patches[@]}"; do
    if git -C "${target_repo}" apply --check "${patch}" 2>/dev/null; then
      printf '  [OK]   %s\n' "$(basename "${patch}")"
    else
      printf '  [FAIL] %s\n' "$(basename "${patch}")" >&2
      failures=$(( failures + 1 ))
    fi
  done

  if (( failures > 0 )); then
    die "${failures} patch(es) failed 'git apply --check' against ${repo_rel}. See rom/patches/README.md for Android 17 rebase instructions."
  fi

  if [[ "${DRY_RUN_PATCHES_ONLY}" == "1" ]]; then
    log "DRY_RUN_PATCHES_ONLY=1 set; skipping actual patch application for ${repo_rel}."
    return 0
  fi

  log "Applying ${#patches[@]} verified patch(es) to ${repo_rel}..."
  for patch in "${patches[@]}"; do
    git -C "${target_repo}" apply "${patch}"
    printf '  [APPLIED] %s\n' "$(basename "${patch}")"
  done
}

build_system_image() {
  cd "${AOSP_DIR}"

  if [[ -f "${AOSP_DIR}/device/phh/treble/generate.sh" ]]; then
    log "Generating TrebleDroid makefiles (device/phh/treble/generate.sh)..."
    (cd "${AOSP_DIR}/device/phh/treble" && bash generate.sh)
  fi

  log "Sourcing AOSP build environment and selecting ${LUNCH_TARGET}..."
  set +e
  set +u
  # shellcheck disable=SC1091
  source build/envsetup.sh
  lunch "${LUNCH_TARGET}"
  local lunch_rc=$?
  set -u
  set -e
  if (( lunch_rc != 0 )); then
    die "lunch '${LUNCH_TARGET}' failed with exit code ${lunch_rc}."
  fi

  log "Building systemimage (jobs=${JOBS})..."
  m -j"${JOBS}" systemimage

  local out_img="${OUT:-${AOSP_DIR}/out/target/product/tdgsi_arm64_ab}/system.img"
  if [[ -f "${out_img}" ]]; then
    log "Build succeeded! Output image: ${out_img}"
    ls -lh "${out_img}"
    sha256sum "${out_img}"
    log "Next step: follow rom/scripts/flash-cybert.md to flash system.img safely onto cybert."
  else
    die "Build finished but expected system.img was not found at ${out_img}."
  fi
}

main() {
  log "W10M TrebleDroid GSI Vanilla build starting..."
  log "Repo root : ${REPO_ROOT}"
  log "AOSP dir  : ${AOSP_DIR}"
  log "Target    : ${LUNCH_TARGET} (Vanilla, API >= 17)"

  check_environment
  sync_aosp_tree
  install_vendor_w10m

  apply_patch_series "frameworks/base" "${REPO_ROOT}/rom/patches/frameworks_base"
  apply_patch_series "packages/apps/Launcher3" "${REPO_ROOT}/rom/patches/packages_apps_Launcher3"

  if [[ "${DRY_RUN_PATCHES_ONLY}" == "1" ]]; then
    log "Dry-run patch check completed cleanly. Exiting before build."
    exit 0
  fi

  build_system_image
}

main "$@"
