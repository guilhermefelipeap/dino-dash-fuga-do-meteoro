# W10M SystemUI & Launcher3 (Quickstep) Source Patches

Source-level patches for building the Windows 10 Mobile **Android 17+ AOSP / TrebleDroid Vanilla GSI (`arm64_bvN`)** targeting **Motorola Edge 60 Pro (`cybert`, 1220x2712 pOLED)**.

> **Line endings:** All `.patch` files in this directory MUST remain LF (`\n`) only. Verify locally with `python rom/scripts/verify-patches.py`.

---

## 1. Patch Matrix & Exact AOSP / TrebleDroid Target Paths

### Repository: `frameworks/base`

| Patch File | Target Files (relative to `frameworks/base`) | Purpose |
| --- | --- | --- |
| `0001-w10m-keyguard-bottom-left-clock-preserve-udfps.patch` | `packages/SystemUI/src/com/android/systemui/keyguard/ui/view/layout/sections/ClockSection.kt`<br>`packages/SystemUI/src/com/android/systemui/biometrics/UdfpsController.java` | Pin Keyguard clock/date to bottom-left in W10M style while explicitly preserving optical UDFPS bounds, visibility, and HBM dimlayer. |
| `0002-w10m-action-center-flat-qs-tiles.patch` | `packages/SystemUI/src/com/android/systemui/qs/tileimpl/QSTileViewImpl.kt`<br>`packages/SystemUI/res/values/dimens.xml`<br>`packages/SystemUI/res/values/config.xml` | Enforce sharp `0f` / `0dp` flat QS tile corner radius (no Material You pills) and 4-column Action Center quick actions grid. |
| `0003-w10m-navbar-search-assist-button.patch` | `packages/SystemUI/src/com/android/systemui/navigationbar/views/NavigationBar.java` | Keep AOSP's built-in `recent[1WC]` slot (themed as the W10M Search icon by `W10mSystemUIOverlay/ic_sysbar_recent.xml`), rewire `onRecentsClick()` to dispatch `Intent.ACTION_ASSIST` (targets `com.w10m.launcher/.ui.UniversalSearchActivity`), and bind Back-button long-press (`onBackLongClick`) to toggle Quickstep Overview/Recents (classic W10M UX). |
| `0004-w10m-top-volume-and-slide-shutdown.patch` | `packages/SystemUI/src/com/android/systemui/volume/VolumeDialogImpl.java`<br>`packages/SystemUI/src/com/android/systemui/globalactions/GlobalActionsDialogLite.java` | Position SystemUI volume dialog at `Gravity.TOP \| Gravity.FILL_HORIZONTAL` and implement the W10M vertical `"Slide down to power off"` shutdown prompt. |

### Repository: `packages/apps/Launcher3` (Quickstep Recents)

> **Architecture note:** Recents / App Switcher lives in `packages/apps/Launcher3` (Quickstep), **not** `frameworks/base`. `W10mLauncher` does **not** override `Launcher3QuickStep` so Quickstep Recents stays present in `system.img`.

| Patch File | Target Files (relative to `packages/apps/Launcher3`) | Purpose |
| --- | --- | --- |
| `0001-w10m-recents-horizontal-close-button.patch` | `quickstep/src/com/android/quickstep/views/TaskView.kt`<br>`quickstep/res/layout/task.xml` | Add a flat W10M top-right `X` close button (`@+id/w10m_task_close_button`) on horizontal Recents `TaskView` cards invoking `recentsView?.dismissTask(...)`. |
| `0002-w10m-remove-home-category-from-quickstep.patch` | `AndroidManifest.xml` | Remove `android.intent.category.HOME` from `Launcher3QuickStep` so `W10mLauncher` is the sole `HOME` app while `Launcher3QuickStep` continues providing Quickstep Recents. |

---

## 2. Applying Patches in an AOSP / TrebleDroid Tree (Linux)

Apply patches after TrebleDroid's own patches and before running `m systemimage`:

```bash
# 1. frameworks/base patches
cd "${AOSP_ROOT}/frameworks/base"
git am --3way "${W10M_REPO}/rom/patches/frameworks_base/"*.patch

# 2. packages/apps/Launcher3 (Quickstep) patches
cd "${AOSP_ROOT}/packages/apps/Launcher3"
git am --3way "${W10M_REPO}/rom/patches/packages_apps_Launcher3/"*.patch
```

If rebasing onto a newer AOSP tag where line numbers have shifted, use `git apply --check --3way` or apply with `--reject` and consult the Android 17+ rebase notes below.

---

## 3. Mandatory UDFPS & HBM Dimlayer Preservation Checklist (`cybert`)

Optical under-display fingerprint (UDFPS) unlock on Motorola Edge 60 Pro (`cybert`) is **mandatory in v1** alongside PIN/password unlock. Any lockscreen modification MUST pass every check below:

- [ ] **No overlap with sensor bounds:** `R.id.lockscreen_clock_view_large` is constrained with `ConstraintSet.BOTTOM` to `ConstraintSet.TOP` of `R.id.device_entry_icon_view`, never overlapping `mOverlayParams.getSensorBounds()`.
- [ ] **UDFPS visibility preserved:** `R.id.device_entry_icon_view` remains `View.VISIBLE` in `ClockSection` (and in `DeviceEntryIconView` / `DeviceEntryIconViewBinder`). Never hide or detach the UDFPS overlay container.
- [ ] **HBM dimlayer untouched:** `UdfpsController.showUdfpsOverlay()` continues to invoke `overlay.show(this, mOverlayParams)` unmodified so TrebleDroid's optical HBM dimlayer and local high-brightness circle illuminate properly on the `cybert` pOLED panel.
- [ ] **PIN/Password bouncer intact:** Swiping up from the bottom-left clock opens `PrimaryBouncer` cleanly without blocking UDFPS authentication on the lockscreen.
- [ ] **Hardware test on `cybert`:** Verify AOD/lockscreen finger-down triggers HBM flash, unlocks cleanly, and does not clip the bottom-left clock text at `1220x2712` (`446 dpi`).

---

## 4. Vanilla ROM `Intent.ACTION_ASSIST` Integration

Because this GSI is **Vanilla (`arm64_bvN`, no GMS / Google App)**, the right-hand W10M navbar magnifying glass button (`0003-w10m-navbar-search-assist-button.patch`) dispatches `Intent.ACTION_ASSIST` directly via `ActivityStarter` (with `UserHandle.CURRENT` fallback).

- Target component: `com.w10m.launcher/.ui.UniversalSearchActivity` (packaged in `rom/vendor_w10m/prebuilts/W10mLauncher`).
- Ensure `com.w10m.launcher`'s `AndroidManifest.xml` declares an `<intent-filter>` for `android.intent.action.ASSIST` (`CATEGORY_DEFAULT`) so the Vanilla ROM resolves the assist intent without a disambiguation dialog.

---

## 5. Android 17+ `SceneContainer` / Compose SystemUI Rebase Notes

Android 15 → 16 → 17 progressively migrates legacy View-based SystemUI surfaces to **Flexiglass (`SceneContainer`)** and **Jetpack Compose**. When rebasing these patches onto an Android 17+ TrebleDroid branch, map each patch as follows:

1. **Keyguard Clock + UDFPS (`0001-w10m-keyguard-bottom-left-clock-preserve-udfps.patch`):**
   - If `SceneContainerFlag.isEnabled` is active in your AOSP 17 tree, `ClockSection.kt` is superseded by Compose `LockscreenContent` / `ClockElement` under `packages/SystemUI/compose/features/src/com/android/systemui/keyguard/ui/composable/`.
   - Apply the same bottom-left alignment (`Alignment.BottomStart`) inside the lockscreen clock composable while keeping `DeviceEntryIcon` (UDFPS) anchored at its sensor coordinates with `HBM` overlay intact.
2. **Action Center Flat QS Tiles (`0002-w10m-action-center-flat-qs-tiles.patch`):**
   - Under `SceneContainer` + Compose QS (`packages/SystemUI/compose/features/src/com/android/systemui/qs/ui/composable/`), tile shapes are rendered via `TileGrid` / `TileDefaults` (`RoundedCornerShape(...)`).
   - Replace the pill `RoundedCornerShape` with `RectangleShape` (`0.dp`) and enforce `columns = 4` in `QuickSettingsScene` / `TileGrid` alongside the XML `quick_settings_num_columns = 4` fallback.
3. **Navbar Search Button (`0003-w10m-navbar-search-assist-button.patch`):**
   - `NavigationBar.java` / `NavigationBarView` and `config_navBarLayout` remain View-based in 3-button mode through Android 17. Verify `onRecentsClick` vs. `getSearchButton()` wiring if AOSP splits the right slot into a dedicated `search` `ButtonDispatcher`.
4. **Top Volume & Slide-to-Shutdown (`0004-w10m-top-volume-and-slide-shutdown.patch`):**
   - If the Compose Volume Dialog (`volume_dialog_compose` / `VolumeDialogComposable`) is enabled, set the dialog window `Gravity.TOP | Gravity.FILL_HORIZONTAL` in `VolumeDialog.kt` (Compose host window) in addition to `VolumeDialogImpl.java`.
   - `GlobalActionsDialogLite.java` remains the power-menu entry point; if migrated to a Compose shutdown sheet, port the 40%-height vertical drag gesture (`detectVerticalDragGestures`) calling `windowManagerFuncs.shutdown()`.
5. **Quickstep Recents (`packages_apps_Launcher3/0001-w10m-recents-horizontal-close-button.patch`):**
   - `TaskView.kt` (converted from `TaskView.java` in Android 15+) lives in `packages/apps/Launcher3/quickstep/src/com/android/quickstep/views/TaskView.kt`.
   - If AOSP 17 splits `TaskView` into `GroupedTaskView` / `TaskThumbnailView` composables, attach the `36dp x 36dp` top-right `X` button to `TaskContainer` / `task.xml` and call `recentsView?.dismissTask(this, true, true)`.
