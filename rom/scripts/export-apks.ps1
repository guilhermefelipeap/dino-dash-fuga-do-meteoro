param(
    [switch]$Debug
)

$ErrorActionPreference = "Stop"

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$PrebuiltsRoot = Join-Path $RepoRoot "rom\vendor_w10m\prebuilts"

if (-not $env:JAVA_HOME) {
    $AndroidStudioJbr = "C:\Program Files\Android\Android Studio\jbr"
    if (Test-Path $AndroidStudioJbr) {
        $env:JAVA_HOME = $AndroidStudioJbr
        Write-Host "[INFO] JAVA_HOME not set; defaulting to $AndroidStudioJbr"
    }
}

$Variant = if ($Debug) { "debug" } else { "release" }
$AssembleTask = if ($Debug) { "assembleDebug" } else { "assembleRelease" }

$AppMap = [ordered]@{
    "w10m-launcher"      = "W10mLauncher"
    "w10m-settings"      = "W10mSettings"
    "w10m-phone-people"  = "W10mPhonePeople"
    "w10m-messages"      = "W10mMessages"
    "w10m-clock-weather" = "W10mClockWeather"
    "w10m-calculator"    = "W10mCalculator"
    "w10m-files"         = "W10mFiles"
    "w10m-photos"        = "W10mPhotos"
}

$GradleTasks = @()
foreach ($GradleModule in $AppMap.Keys) {
    $GradleTasks += ":apps:${GradleModule}:${AssembleTask}"
}

Write-Host "[BUILD] Running Gradle ($AssembleTask) for $($AppMap.Count) W10M apps..."
Push-Location $RepoRoot
try {
    & .\gradlew.bat @GradleTasks
    if ($LASTEXITCODE -ne 0) {
        throw "Gradle build failed with exit code $LASTEXITCODE"
    }
}
finally {
    Pop-Location
}

Write-Host "[EXPORT] Copying APKs to $PrebuiltsRoot..."
foreach ($Entry in $AppMap.GetEnumerator()) {
    $GradleModule = $Entry.Key
    $AospModule = $Entry.Value
    $ApkDir = Join-Path $RepoRoot "apps\$GradleModule\build\outputs\apk\$Variant"

    if (-not (Test-Path $ApkDir)) {
        throw "APK output directory not found for ${GradleModule}: $ApkDir"
    }

    $ApkFile = Get-ChildItem -Path $ApkDir -Filter "*.apk" -File | Select-Object -First 1
    if (-not $ApkFile) {
        throw "No .apk artifact found in $ApkDir"
    }

    $DestDir = Join-Path $PrebuiltsRoot $AospModule
    New-Item -ItemType Directory -Path $DestDir -Force | Out-Null
    $DestApk = Join-Path $DestDir "${AospModule}.apk"

    Copy-Item -Path $ApkFile.FullName -Destination $DestApk -Force
    $SizeKB = [Math]::Round($ApkFile.Length / 1KB, 1)
    Write-Host "  [OK] $GradleModule -> rom/vendor_w10m/prebuilts/$AospModule/${AospModule}.apk (${SizeKB} KB)"
}

Write-Host "[DONE] Exported all $($AppMap.Count) W10M APKs ($Variant)."
Write-Host "[INFO] AOSP signs imported APKs with certificate: `"platform`" during 'm systemimage' (Android.bp)."
