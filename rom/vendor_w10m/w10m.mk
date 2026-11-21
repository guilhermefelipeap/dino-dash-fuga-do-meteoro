#
# W10M GSI Vanilla (arm64_bvN) Vendor Overlay
# Target: Motorola Edge 60 Pro (cybert / XT2507), MediaTek Dimensity 8350 Extreme
# Display: pOLED 1220x2712 120 Hz | Optical UDFPS + HBM dimlayer
# Stock Vendor: Android 17 | TrebleDroid MediaTek IMS (5G/VoLTE)
#

# W10M Privileged System Apps (must maintain 1:1 parity with Android.bp and privapp-permissions-w10m.xml)
PRODUCT_PACKAGES += \
    W10mLauncher \
    W10mSettings \
    W10mPhonePeople \
    W10mMessages \
    W10mClockWeather \
    W10mCalculator \
    W10mFiles \
    W10mPhotos

# W10M Global Static RRO Overlays (framework-res, SystemUI, Settings)
PRODUCT_PACKAGES += \
    W10mFrameworkOverlay \
    W10mSystemUIOverlay \
    W10mSettingsOverlay

# Privileged app allowlist, default runtime permission grants, and pOLED boot animation
PRODUCT_COPY_FILES += \
    vendor/w10m/permissions/privapp-permissions-w10m.xml:$(TARGET_COPY_OUT_SYSTEM)/etc/permissions/privapp-permissions-w10m.xml \
    vendor/w10m/permissions/default-permissions-w10m.xml:$(TARGET_COPY_OUT_SYSTEM)/etc/default-permissions/default-permissions-w10m.xml \
    vendor/w10m/media/bootanimation.zip:$(TARGET_COPY_OUT_SYSTEM)/media/bootanimation.zip

# TrebleDroid MediaTek IMS (5G / VoLTE) & Optical UDFPS pOLED properties
PRODUCT_SYSTEM_DEFAULT_PROPERTIES += \
    persist.sys.phh.ims.floss=true \
    persist.sys.phh.ims.mtk=true \
    persist.dbg.ims_volte_enable=1 \
    persist.dbg.volte_avail_ovr=1 \
    persist.dbg.vt_avail_ovr=1 \
    persist.dbg.wfc_avail_ovr=1 \
    persist.sys.phh.fod.mediatek=true \
    persist.sys.phh.backlight.scale=0
