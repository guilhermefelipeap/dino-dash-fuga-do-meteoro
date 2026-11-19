# Launcher + Suíte Estilo Windows Phone Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Construir um Launcher + suíte de apps integrados estilo Windows Phone (Metro UI) para Android, testável no emulador do PC (`Medium_Phone`) e instalável via APK para uso como celular principal.

**Architecture:** Aplicação Android nativa única em Kotlin + Jetpack Compose com `MainActivity` atuando como `HOME` launcher (`HorizontalPager` entre Start Screen com Live Tiles em grade de 4 colunas e Lista de Apps alfabética) e telas/hubs integrados no estilo Metro (`Telefone & Pessoas`, `Configurações`, `Relógio & Clima`). A lógica de empacotamento de grade, indexação alfabética, agregação de notificações (`NotificationListenerService`) e cliente de clima (Open-Meteo) fica isolada em camadas puras testáveis por JUnit na JVM.

**Tech Stack:** Kotlin, Jetpack Compose (Material 3 / Custom Metro UI), Coroutines/Flow, Jetpack DataStore + `kotlinx.serialization`, `HttpURLConnection` (Open-Meteo API), JUnit 4 + Kotlin Test, Gradle (AGP 8.x, `compileSdk = 35`, `targetSdk = 35`, `minSdk = 26`).

**Spec:** [2026-11-18-windows-phone-launcher-design.md](file:///f:/Downloads/Eu/IA%20projeto/docs/superpowers/specs/2026-11-18-windows-phone-launcher-design.md)

## Global Constraints

- Plataforma alvo: Android API 26+ (`minSdk = 26`, `compileSdk = 35`, `targetSdk = 35`).
- Sem root: usar apenas APIs públicas do Android com fluxos explícitos de permissão em tempo de execução.
- Clima sem API key: usar Open-Meteo API (`https://api.open-meteo.com/v1/forecast`) com cache local.
- Relógio integrado ao sistema: exibir hora/data + próximo alarme (`AlarmManager.getNextAlarmClock()`) e delegar criação/listagem via `AlarmClock` intents (`ACTION_SET_ALARM`, `ACTION_SHOW_ALARMS`), sem motor próprio de alarmes na v1.
- Grade da Start Screen: 4 unidades de largura suportando tiles Pequena (`1x1`), Média (`2x2`) e Larga (`4x2`).
- Identidade visual: Tema Escuro (`#000000`) e Claro (`#FFFFFF`), 8 cores de destaque clássicas (Cobalt, Emerald, Crimson, Amber, Violet, Cyan, Magenta, Lime), fundo Sólido ou Papel de Parede com opacidade configurável das tiles.

## Review Focus

1. **Redimensionamento de tile Larga (`4x2`) na borda direita da grade:** se uma tile `1x1` ou `2x2` estiver na coluna 2 ou 3 e for redimensionada para `4x2` (largura 4), o empacotador deve reposicioná-la na coluna 0 (ou empurrar colisões para baixo) sem jamais gerar `x + width > 4`.
2. **Permissões negadas ou revogadas em uso real (`READ_CONTACTS`, `READ_CALL_LOG`, `NotificationListenerService`):** nenhuma tela pode lançar `SecurityException` ou travar se o usuário negar permissões; deve exibir estado vazio claro com botão para conceder permissão.
3. **Nomes de apps e contatos com acentos, números ou símbolos na Lista Alfabética:** nomes iniciados por `Á`, `É`, `0-9` ou emojis devem ser normalizados (`Á` -> `A`) ou agrupados em `#` sem quebrar a grade de salto rápido A–Z.
4. **Dispositivo offline ou sem GPS ao atualizar Clima:** falha de rede ou timeout na API Open-Meteo deve manter o último clima em cache (ou estado neutro `"Sem conexão"`) sem derrubar a Start Screen.
5. **Notificações persistentes/silenciosas do sistema Android (`FLAG_ONGOING_EVENT` / `summary`):** o `NotificationListenerService` não deve inflar contadores de Live Tiles com notificações contínuas de sistema (ex.: player de mídia fixo ou serviço em segundo plano sem conteúdo novo).

---

### Task 1: Project Scaffolding & Metro Theme System

**Files:**
- Create: `settings.gradle.kts`
- Create: `build.gradle.kts`
- Create: `gradle.properties`
- Create: `local.properties`
- Create: `.gitignore`
- Create: `app/build.gradle.kts`
- Create: `app/src/main/AndroidManifest.xml`
- Create: `app/src/main/java/com/wp/launcher/ui/theme/MetroTheme.kt`
- Test: `app/src/test/java/com/wp/launcher/ui/theme/MetroThemeTest.kt`

**Interfaces:**
- Produces:
  - `enum class ThemeMode { DARK, LIGHT }`
  - `enum class AccentColor(val label: String, val colorHex: Long)`
  - `enum class BackgroundStyle { SOLID, WALLPAPER }`
  - `data class MetroAppearance(val themeMode: ThemeMode, val accentColor: AccentColor, val backgroundStyle: BackgroundStyle, val wallpaperUri: String?, val tileOpacity: Float)`
  - `fun metroSurfaceColors(appearance: MetroAppearance): MetroPalette`

- [ ] **Step 1: Initialize Git repository and Gradle project structure**
  - Run `git init` in `f:\Downloads\Eu\IA projeto`.
  - Create `settings.gradle.kts`, root `build.gradle.kts`, `gradle.properties`, `local.properties` (pointing `sdk.dir` to `%LOCALAPPDATA%\Android\Sdk`), `.gitignore`, `app/build.gradle.kts` (Kotlin, Compose BOM, DataStore, `kotlinx-serialization-json`, JUnit 4, Kotlin Test; `minSdk = 26`, `compileSdk = 35`, `targetSdk = 35`), and Gradle Wrapper (`gradlew.bat`).

- [ ] **Step 2: Write failing test for `MetroTheme`**
  - Create `app/src/test/java/com/wp/launcher/ui/theme/MetroThemeTest.kt`:
    ```kotlin
    class MetroThemeTest {
        @Test
        fun `dark solid palette uses pure black background and opaque accent tile`() {
            val appearance = MetroAppearance(
                themeMode = ThemeMode.DARK,
                accentColor = AccentColor.COBALT,
                backgroundStyle = BackgroundStyle.SOLID,
                wallpaperUri = null,
                tileOpacity = 0.7f
            )
            val palette = metroSurfaceColors(appearance)
            assertEquals(0xFF000000, palette.backgroundHex)
            assertEquals(0xFFFFFFFF, palette.onBackgroundHex)
            assertEquals(1.0f, palette.effectiveTileAlpha, 0.001f)
        }

        @Test
        fun `wallpaper mode clamps tile opacity between 0_25 and 1_0`() {
            val appearance = MetroAppearance(
                themeMode = ThemeMode.LIGHT,
                accentColor = AccentColor.EMERALD,
                backgroundStyle = BackgroundStyle.WALLPAPER,
                wallpaperUri = "content://img/1",
                tileOpacity = 0.05f
            )
            val palette = metroSurfaceColors(appearance)
            assertEquals(0xFFFFFFFF, palette.backgroundHex)
            assertEquals(0xFF000000, palette.onBackgroundHex)
            assertEquals(0.25f, palette.effectiveTileAlpha, 0.001f)
        }
    }
    ```

- [ ] **Step 3: Run test to verify it fails**
  - Run: `.\gradlew.bat testDebugUnitTest --tests "com.wp.launcher.ui.theme.MetroThemeTest"`
  - Expected: FAIL with unresolved reference `MetroAppearance` / `metroSurfaceColors`.

- [ ] **Step 4: Implement `MetroTheme.kt`**
  - Define `ThemeMode`, `AccentColor` (8 presets: `COBALT`, `EMERALD`, `CRIMSON`, `AMBER`, `VIOLET`, `CYAN`, `MAGENTA`, `LIME`), `BackgroundStyle`, `MetroAppearance`, `MetroPalette`, `metroSurfaceColors()`, and `@Composable fun MetroTheme(appearance: MetroAppearance, content: @Composable () -> Unit)`.

- [ ] **Step 5: Run test to verify it passes and commit**
  - Run: `.\gradlew.bat testDebugUnitTest --tests "com.wp.launcher.ui.theme.MetroThemeTest"`
  - Expected: PASS.
  - Commit: `git add -A && git commit -m "chore: scaffold Android project and Metro theme tokens"`

---

### Task 2: Tile Grid Engine & Persistence

**Files:**
- Create: `app/src/main/java/com/wp/launcher/model/TileModels.kt`
- Create: `app/src/main/java/com/wp/launcher/domain/TileGridPacker.kt`
- Create: `app/src/main/java/com/wp/launcher/data/LauncherPreferencesRepository.kt`
- Test: `app/src/test/java/com/wp/launcher/domain/TileGridPackerTest.kt`

**Interfaces:**
- Consumes: `MetroAppearance` from Task 1.
- Produces:
  - `enum class TileSize(val cols: Int, val rows: Int)` (`SMALL(1, 1)`, `MEDIUM(2, 2)`, `WIDE(4, 2)`)
  - `enum class TileKind { APP, PHONE, PEOPLE, SETTINGS, CLOCK, WEATHER }`
  - `data class TileItem(val id: String, val label: String, val kind: TileKind, val packageName: String?, val size: TileSize, val col: Int, val row: Int)`
  - `object TileGridPacker { fun pack(tiles: List<TileItem>): List<TileItem>; fun resizeTile(tiles: List<TileItem>, tileId: String, newSize: TileSize): List<TileItem>; fun moveTile(tiles: List<TileItem>, tileId: String, deltaRow: Int): List<TileItem>; fun addTile(tiles: List<TileItem>, tile: TileItem): List<TileItem>; fun removeTile(tiles: List<TileItem>, tileId: String): List<TileItem> }`
  - `class LauncherPreferencesRepository(private val dataStore: DataStore<Preferences>)` exposing `val appearanceFlow: Flow<MetroAppearance>`, `val tilesFlow: Flow<List<TileItem>>`, `suspend fun saveAppearance(appearance: MetroAppearance)`, `suspend fun saveTiles(tiles: List<TileItem>)`, `fun defaultTiles(): List<TileItem>`.

- [ ] **Step 1: Write failing tests for `TileGridPacker`**
  - Create `app/src/test/java/com/wp/launcher/domain/TileGridPackerTest.kt` testing:
    - Packing two `MEDIUM` (2x2) tiles side by side at `(0,0)` and `(2,0)`.
    - Resizing a `MEDIUM` tile at `(2,0)` to `WIDE` (`4x2`): clamps `col` to `0`, pushes overlapping tiles down, and ensures `col + size.cols <= 4` for every tile (Review Focus #1).
    - Moving a tile down/up swaps/repacks cleanly with zero overlaps.
    - Removing a tile compacts or preserves valid non-overlapping positions.

- [ ] **Step 2: Run test to verify it fails**
  - Run: `.\gradlew.bat testDebugUnitTest --tests "com.wp.launcher.domain.TileGridPackerTest"`
  - Expected: FAIL with unresolved references.

- [ ] **Step 3: Implement `TileModels.kt`, `TileGridPacker.kt`, and `LauncherPreferencesRepository.kt`**
  - Implement deterministic 4-column occupancy matrix packing in `TileGridPacker` (top-to-bottom, left-to-right first-fit placement preserving relative order).
  - Implement `LauncherPreferencesRepository` using `preferencesDataStore` + `kotlinx.serialization.json.Json` with `defaultTiles()` pre-populated with Phone (`2x2`), People (`2x2`), Clock (`2x2`), Weather (`4x2`), Settings (`1x1`).

- [ ] **Step 4: Run tests to verify pass and commit**
  - Run: `.\gradlew.bat testDebugUnitTest --tests "com.wp.launcher.domain.TileGridPackerTest"`
  - Expected: PASS.
  - Commit: `git add -A && git commit -m "feat: add 4-column tile grid packer and DataStore persistence"`

---

### Task 3: Live Tiles Notification Bridge & Weather Service

**Files:**
- Create: `app/src/main/java/com/wp/launcher/data/NotificationStore.kt`
- Create: `app/src/main/java/com/wp/launcher/service/MetroNotificationListenerService.kt`
- Create: `app/src/main/java/com/wp/launcher/data/WeatherRepository.kt`
- Create: `app/src/main/java/com/wp/launcher/data/ClockStatusProvider.kt`
- Modify: `app/src/main/AndroidManifest.xml`
- Test: `app/src/test/java/com/wp/launcher/data/NotificationStoreTest.kt`
- Test: `app/src/test/java/com/wp/launcher/data/WeatherRepositoryTest.kt`

**Interfaces:**
- Produces:
  - `data class TileNotificationState(val packageName: String, val count: Int, val latestTitle: String?, val latestText: String?)`
  - `data class RawNotificationEntry(val key: String, val packageName: String, val title: String?, val text: String?, val isOngoing: Boolean, val isGroupSummary: Boolean)`
  - `object NotificationStore { val states: StateFlow<Map<String, TileNotificationState>>; fun updateFromEntries(entries: List<RawNotificationEntry>) }`
  - `data class WeatherForecast(val cityName: String, val currentTempC: Double, val conditionLabel: String, val dailyMinMax: List<DailyForecast>)`
  - `data class DailyForecast(val dateIso: String, val minTempC: Double, val maxTempC: Double, val conditionLabel: String)`
  - `class WeatherRepository(...) { suspend fun fetchWeather(latitude: Double, longitude: Double, cityName: String): Result<WeatherForecast>; fun parseOpenMeteoJson(json: String, cityName: String): WeatherForecast }`
  - `class ClockStatusProvider(private val context: Context) { fun getNextAlarmFormatted(): String?; fun openSetAlarm(); fun openAllAlarms() }`

- [ ] **Step 1: Write failing tests for `NotificationStore` and `WeatherRepository`**
  - `NotificationStoreTest`: verifies ongoing/group-summary notifications are ignored (Review Focus #5), counts group by `packageName`, and latest non-blank title/text is preserved.
  - `WeatherRepositoryTest`: verifies `parseOpenMeteoJson` extracts current temp, WMO weather code mapped to Portuguese label (`Céu limpo`, `Nublado`, `Chuva`, etc.), and daily forecasts; verifies malformed JSON throws/returns `Result.failure` without crashing (Review Focus #4).

- [ ] **Step 2: Run tests to verify they fail**
  - Run: `.\gradlew.bat testDebugUnitTest --tests "com.wp.launcher.data.NotificationStoreTest" --tests "com.wp.launcher.data.WeatherRepositoryTest"`
  - Expected: FAIL.

- [ ] **Step 3: Implement `NotificationStore`, `MetroNotificationListenerService`, `WeatherRepository`, `ClockStatusProvider`, and register service in `AndroidManifest.xml`**
  - Register `MetroNotificationListenerService` with `BIND_NOTIFICATION_LISTENER_SERVICE` permission and `INTERNET` / `ACCESS_COARSE_LOCATION` in `AndroidManifest.xml`.

- [ ] **Step 4: Run tests to verify pass and commit**
  - Run: `.\gradlew.bat testDebugUnitTest --tests "com.wp.launcher.data.*"`
  - Expected: PASS.
  - Commit: `git add -A && git commit -m "feat: add Live Tile notification store, Open-Meteo weather parser, and clock status provider"`

---

### Task 4: Installed Apps Repository & Alphabetical Indexer

**Files:**
- Create: `app/src/main/java/com/wp/launcher/model/AppEntry.kt`
- Create: `app/src/main/java/com/wp/launcher/domain/AppIndexer.kt`
- Create: `app/src/main/java/com/wp/launcher/data/AppListRepository.kt`
- Test: `app/src/test/java/com/wp/launcher/domain/AppIndexerTest.kt`

**Interfaces:**
- Produces:
  - `data class AppEntry(val label: String, val packageName: String, val activityName: String, val isSystemIntegrated: Boolean = false)`
  - `data class IndexedAppSection(val header: String, val items: List<AppEntry>)`
  - `object AppIndexer { val alphabetKeys: List<String>; fun headerFor(label: String): String; fun index(apps: List<AppEntry>, query: String = ""): List<IndexedAppSection> }`
  - `class AppListRepository(private val context: Context) { fun loadInstalledApps(): List<AppEntry>; fun launchApp(entry: AppEntry): Boolean; fun openAppInfo(packageName: String); fun requestUninstall(packageName: String) }`

- [ ] **Step 1: Write failing tests for `AppIndexer`**
  - `AppIndexerTest`: verifies `"Árvore"` maps to header `"A"`, `"123 App"` maps to `"#"`, search `"agua"` matches `"Água"` (accent-insensitive, Review Focus #3), and empty search returns sorted sections.

- [ ] **Step 2: Run test to verify it fails**
  - Run: `.\gradlew.bat testDebugUnitTest --tests "com.wp.launcher.domain.AppIndexerTest"`
  - Expected: FAIL.

- [ ] **Step 3: Implement `AppEntry.kt`, `AppIndexer.kt`, and `AppListRepository.kt`**
  - Use `java.text.Normalizer` (`NFD`) to strip diacritics for sorting, header bucketing (`A`–`Z` or `#`), and search matching.
  - Add `<queries>` in `AndroidManifest.xml` for `ACTION_MAIN` + `CATEGORY_LAUNCHER` so Android 11+ returns all launchable apps.

- [ ] **Step 4: Run tests to verify pass and commit**
  - Run: `.\gradlew.bat testDebugUnitTest --tests "com.wp.launcher.domain.AppIndexerTest"`
  - Expected: PASS.
  - Commit: `git add -A && git commit -m "feat: add accent-normalized alphabetical app indexer and package repository"`

---

### Task 5: Start Screen, Live Tile Animations & App List UI (Home Activity)

**Files:**
- Create: `app/src/main/java/com/wp/launcher/ui/home/StartScreen.kt`
- Create: `app/src/main/java/com/wp/launcher/ui/home/LiveTileCard.kt`
- Create: `app/src/main/java/com/wp/launcher/ui/home/AppListScreen.kt`
- Create: `app/src/main/java/com/wp/launcher/ui/home/LauncherViewModel.kt`
- Create: `app/src/main/java/com/wp/launcher/MainActivity.kt`
- Modify: `app/src/main/AndroidManifest.xml`

**Interfaces:**
- Consumes: `MetroTheme`, `TileGridPacker`, `LauncherPreferencesRepository`, `NotificationStore`, `WeatherRepository`, `ClockStatusProvider`, `AppListRepository`, `AppIndexer`.
- Produces: Complete `MainActivity` registered as `CATEGORY_HOME` + `CATEGORY_DEFAULT` launcher with `HorizontalPager` between Start Screen and App List.

- [ ] **Step 1: Implement `LauncherViewModel.kt`**
  - Expose combined UI state (`appearance`, `tiles`, `notifications`, `weather`, `nextAlarm`, `apps`, `searchQuery`, `editingTileId`) and actions (`pinApp`, `unpinTile`, `resizeTile`, `moveTile`, `launchTile`, `setSearchQuery`, `refreshApps`).

- [ ] **Step 2: Implement `LiveTileCard.kt` and `StartScreen.kt`**
  - Render 4-column tile grid with `SMALL` (`1x1`), `MEDIUM` (`2x2`), `WIDE` (`4x2`).
  - Animate Live Tiles periodically (flip/crossfade between icon+badge count and notification/weather/alarm preview).
  - Long-press enters edit mode on that tile: quick controls to cycle size (`1x1` -> `2x2` -> `4x2`), move up/down, or unpin.
  - Bottom circular arrow button (`->`) to jump to App List.

- [ ] **Step 3: Implement `AppListScreen.kt` and `MainActivity.kt`**
  - Search bar + alphabetical `LazyColumn` with sticky/section letter squares in `AccentColor`.
  - Tapping any letter header opens full-screen A–Z / `#` jump overlay (grayed-out unavailable letters, tapping available letter scrolls directly to section).
  - Long-press context sheet: Fixar na Tela Inicial / Info do App / Desinstalar.
  - Configure `MainActivity` in `AndroidManifest.xml` with `android.intent.category.HOME` and `android.intent.category.DEFAULT`.

- [ ] **Step 4: Compile debug APK and run unit tests**
  - Run: `.\gradlew.bat testDebugUnitTest assembleDebug`
  - Expected: BUILD SUCCESSFUL.
  - Commit: `git add -A && git commit -m "feat: implement Start Screen Live Tiles, edit mode, and App List UI"`

---

### Task 6: Metro Integrated Apps — Telefone & Pessoas (Hub/Pivot)

**Files:**
- Create: `app/src/main/java/com/wp/launcher/data/PhonePeopleRepository.kt`
- Create: `app/src/main/java/com/wp/launcher/ui/phone/PhonePeopleActivity.kt`
- Create: `app/src/main/java/com/wp/launcher/ui/phone/PhonePeopleViewModel.kt`
- Modify: `app/src/main/AndroidManifest.xml`
- Test: `app/src/test/java/com/wp/launcher/ui/phone/PhoneDialFormatterTest.kt`

**Interfaces:**
- Consumes: `MetroTheme`, `LauncherPreferencesRepository`, `AppIndexer`.
- Produces:
  - `PhonePeopleActivity` (Metro Hub com abas horizontais grandes: `histórico`, `teclado`, `contatos`, suporte a abrir direto na aba `contatos` quando aberto pela tile `PEOPLE`).
  - `fun filterContacts(contacts: List<ContactItem>, query: String): List<ContactItem>`

- [ ] **Step 1: Write failing test for dial/contact filtering**
  - `PhoneDialFormatterTest`: verifies T9/numeric & name search filtering and safe handling of empty/blank numbers.

- [ ] **Step 2: Run test to verify it fails**
  - Run: `.\gradlew.bat testDebugUnitTest --tests "com.wp.launcher.ui.phone.PhoneDialFormatterTest"`
  - Expected: FAIL.

- [ ] **Step 3: Implement `PhonePeopleRepository.kt`, `PhonePeopleViewModel.kt`, and `PhonePeopleActivity.kt`**
  - Query `CallLog.Calls` and `ContactsContract.CommonDataKinds.Phone` only when `READ_CALL_LOG` / `READ_CONTACTS` are granted; otherwise expose permission-request state without throwing `SecurityException` (Review Focus #2).
  - Dialer keypad triggers `Intent.ACTION_CALL` (if `CALL_PHONE` granted) or `Intent.ACTION_DIAL` fallback.
  - Register `PhonePeopleActivity` in `AndroidManifest.xml` and wire `TileKind.PHONE` / `TileKind.PEOPLE` in `LauncherViewModel`.

- [ ] **Step 4: Run tests, assemble APK, and commit**
  - Run: `.\gradlew.bat testDebugUnitTest assembleDebug`
  - Expected: PASS & BUILD SUCCESSFUL.
  - Commit: `git add -A && git commit -m "feat: add Metro Phone and People hub activity"`

---

### Task 7: Metro Integrated Apps — Configurações, Relógio & Clima + Emulator Verification

**Files:**
- Create: `app/src/main/java/com/wp/launcher/ui/settings/MetroSettingsActivity.kt`
- Create: `app/src/main/java/com/wp/launcher/ui/clockweather/ClockWeatherActivity.kt`
- Modify: `app/src/main/AndroidManifest.xml`
- Modify: `app/src/main/java/com/wp/launcher/ui/home/LauncherViewModel.kt`

**Interfaces:**
- Consumes: `MetroTheme`, `LauncherPreferencesRepository`, `WeatherRepository`, `ClockStatusProvider`.
- Produces:
  - `MetroSettingsActivity`: tema escuro/claro, seletor de 8 cores de destaque, fundo sólido vs papel de parede (`ActivityResultContracts.GetContent`) + slider de opacidade, botão para abrir permissão de `NotificationListenerService`, botão para definir Launcher padrão (`RoleManager.ROLE_HOME` / `ACTION_HOME_SETTINGS`), atalhos do sistema Android (Wi-Fi, Bluetooth, Som, Bateria).
  - `ClockWeatherActivity`: hub Metro com abas `relógio` (hora/data + próximo alarme + botões "novo alarme" e "todos os alarmes") e `clima` (temperatura atual, cidade configurável, previsão diária).

- [ ] **Step 1: Implement `MetroSettingsActivity.kt` and `ClockWeatherActivity.kt` and register in `AndroidManifest.xml`**
  - Wire `TileKind.SETTINGS`, `TileKind.CLOCK`, and `TileKind.WEATHER` in `LauncherViewModel` to launch these activities.

- [ ] **Step 2: Run full unit test suite and build debug APK**
  - Run: `.\gradlew.bat testDebugUnitTest assembleDebug`
  - Expected: All unit tests PASS and `app/build/outputs/apk/debug/app-debug.apk` generated.

- [ ] **Step 3: Verify on Android Emulator (`Medium_Phone`)**
  - Boot emulator (`$env:LOCALAPPDATA\Android\Sdk\emulator\emulator.exe -avd Medium_Phone`) if not running, wait for `adb wait-for-device`.
  - Install APK (`adb install -r app/build/outputs/apk/debug/app-debug.apk`) and launch `com.wp.launcher/.MainActivity`.
  - Capture screenshot / check `logcat` for zero crashes (`FATAL EXCEPTION`).

- [ ] **Step 4: Commit final changes**
  - Commit: `git add -A && git commit -m "feat: add Metro Settings, Clock & Weather apps and verify APK"`
