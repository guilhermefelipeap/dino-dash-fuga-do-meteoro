using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace DinoDash
{
    /// <summary>
    /// Android 9:16 Portrait Mobile-First UI Shell for Dino Dash: Fuga do Meteoro.
    /// Features dynamic Android Screen.safeArea support (notch/punch-hole & gesture bar),
    /// Volcanic Stone / Carved Bronze / Jungle Wood / Glossy Amber styling,
    /// one-hand thumb-zone HUD & Hangar bottom sheet, Missions, Incubator, Pause, and Game Over.
    /// </summary>
    public class DinoUIManager : MonoBehaviour
    {
        public Canvas MainCanvas;
        public Camera UICamera;

        private DinoGameManager _gm;
        private Sprite _roundedSprite;

        // Dynamic Android SafeArea container
        private RectTransform _safeAreaRoot;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        // Screens & Modals
        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _pausePanel;
        private GameObject _gameOverPanel;
        private GameObject _missionsModal;
        private GameObject _incubatorModal;
        private GameObject _shopModal;
        private GameObject _achievementsModal;
        private GameObject _collectionModal;
        private GameObject _touchBar;
        private Image _fadeOverlay;
        private TMP_Text _toastText;
        private float _toastTimer;

        // Title / Hangar UI refs
        private TMP_Text _menuBestText;
        private TMP_Text _menuAmberText;
        private TMP_Text _menuDnaText;
        private TMP_Text _menuEggsBadge;
        private TMP_Text _skinBtnLabel;
        private TMP_Text _playBtnLabel;
        private readonly Image[] _dinoCardBgs = new Image[5];
        private readonly Outline[] _dinoCardBorders = new Outline[5];
        private readonly TMP_Text[] _dinoCostLabels = new TMP_Text[5];
        private readonly TMP_Text[] _upgradeLabels = new TMP_Text[3];

        // Missions & Incubator refs
        private readonly TMP_Text[] _missionRows = new TMP_Text[3];
        private readonly Button[] _missionClaimBtns = new Button[3];
        private TMP_Text _incubatorStatusText;

        // Shop (01 - LOJA) refs
        private TMP_Text _shopAmberText;
        private TMP_Text _shopDnaText;
        private GameObject _shopDinosTab;
        private GameObject _shopPowersTab;
        private GameObject _shopOffersTab;
        private readonly Image[] _shopTabBgs = new Image[3];
        private readonly TMP_Text[] _shopDinoActionLabels = new TMP_Text[5];
        private readonly Image[] _shopDinoActionBgs = new Image[5];
        private readonly TMP_Text[] _shopDinoStars = new TMP_Text[5];
        private readonly TMP_Text[] _shopPowerLabels = new TMP_Text[3];
        private TMP_Text _shopSkinLabel;
        private TMP_Text _shopOfferTimerText;
        private Button _shopOfferBtn;
        private TMP_Text _shopOfferBtnLabel;

        // Achievements (02 - CONQUISTAS) refs
        private TMP_Text _achCountBadge;
        private Image _achOverallFill;
        private TMP_Text _achOverallPctText;
        private readonly Image[] _achRowFills = new Image[4];
        private readonly TMP_Text[] _achRowProgTexts = new TMP_Text[4];
        private readonly Button[] _achRowClaimBtns = new Button[4];
        private readonly TMP_Text[] _achRowClaimLabels = new TMP_Text[4];

        // Collection (03 - COLEÇÃO) refs
        private TMP_Text _colAmberText;
        private readonly Image[] _colTabBgs = new Image[4];
        private readonly GameObject[] _colCards = new GameObject[6];
        private readonly TMP_Text[] _colCardCounts = new TMP_Text[6];
        private int _colFilterIdx;

        // HUD refs
        private TMP_Text _hudScoreText;
        private TMP_Text _hudDistText;
        private TMP_Text _hudAmberText;
        private TMP_Text _hudComboText;
        private GameObject _hudComboObj;
        private TMP_Text _hudBiomeText;
        private Image _meteorProgressFill;
        private TMP_Text _hudPowerupsText;
        private Image _furyFillImg;
        private TMP_Text _furyLabelText;
        private Button _dashBtn;
        private TMP_Text _muteBtnLabel;

        // Pause refs
        private Slider _musicSlider;
        private Slider _sfxSlider;
        private TMP_Text _touchToggleLabel;

        // Game Over refs
        private GameObject _newRecordObj;
        private TMP_Text _goReasonText;
        private TMP_Text _goScoreText;
        private TMP_Text _goDistText;
        private TMP_Text _goAmberText;
        private TMP_Text _goSmashedText;
        private TMP_Text _goMissionsSummary;
        private Button _goReviveBtn;
        private Button _goDoubleAmberBtn;

        private float _fadeAlpha;
        private float _fadeTarget;
        private int _calloutSideToggle;
        private readonly List<FloatingItem> _floaters = new List<FloatingItem>();
        private RectTransform _floaterContainer;

        private class FloatingItem
        {
            public TMP_Text Label;
            public Vector2 StartPos;
            public float Life;
            public float MaxLife;
        }

        private static readonly string[] MissionTitles = { "Corra 500m", "Colete 40 Âmbares", "Esmague 5 Obstáculos" };
        private static readonly int[] MissionTargets = { 500, 40, 5 };
        private static readonly int[] MissionRewards = { 120, 150, 180 };

        public void Initialize(DinoGameManager gm)
        {
            _gm = gm;
            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.Portrait;
            }
            if (_roundedSprite == null) _roundedSprite = GenerateRoundedSprite(64, 18);
            BuildUiHierarchy();
            RefreshTitleStats();
        }

        private static Sprite GenerateRoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (size - 1 - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y, y - (size - 1 - radius)));
                    float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private void BuildUiHierarchy()
        {
            if (MainCanvas == null)
            {
                var cGo = new GameObject("DinoDashCanvas");
                MainCanvas = cGo.AddComponent<Canvas>();
                cGo.AddComponent<CanvasScaler>();
                cGo.AddComponent<GraphicRaycaster>();
            }

            // Enforce Android 9:16 Portrait Reference Resolution (1080x1920)
            var scaler = MainCanvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = MainCanvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (UICamera == null) UICamera = Camera.main;
            MainCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            MainCanvas.worldCamera = UICamera;
            MainCanvas.planeDistance = 0.45f;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            for (int i = MainCanvas.transform.childCount - 1; i >= 0; i--)
                Destroy(MainCanvas.transform.GetChild(i).gameObject);

            RectTransform canvasRoot = MainCanvas.GetComponent<RectTransform>();
            _floaterContainer = MakeRect("Floaters", canvasRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // SafeAreaRoot automatically insets all interactive UI away from Android notch/punch-hole & gesture bar
            _safeAreaRoot = MakeRect("SafeAreaRoot", canvasRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ApplySafeArea(true);

            BuildTitleScreen(_safeAreaRoot);
            BuildHudScreen(_safeAreaRoot);
            BuildPauseScreen(_safeAreaRoot);
            BuildGameOverScreen(_safeAreaRoot);
            BuildMissionsModal(_safeAreaRoot);
            BuildIncubatorModal(_safeAreaRoot);
            BuildShopModal(_safeAreaRoot);
            BuildAchievementsModal(_safeAreaRoot);
            BuildCollectionModal(_safeAreaRoot);

            // Toast notification banner (upper-mid, clear of notch & center dino)
            _toastText = MakeText("Toast", _safeAreaRoot, "", 28, DinoPalette.AmberBright, new Vector2(0f, 520f), new Vector2(920f, 64f), FontStyles.Bold);
            AddTextOutline(_toastText, DinoPalette.UiOutlineDark, 2.5f);
            _toastText.gameObject.SetActive(false);

            var fadeRt = MakeRect("FadeOverlay", canvasRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _fadeOverlay = fadeRt.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0f);
            _fadeOverlay.raycastTarget = false;
        }

        private void ApplySafeArea(bool force = false)
        {
            if (_safeAreaRoot == null) return;
            Rect sa = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            if (!force && sa == _lastSafeArea && screenSize == _lastScreenSize) return;

            _lastSafeArea = sa;
            _lastScreenSize = screenSize;

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 anchorMin = sa.position;
            Vector2 anchorMax = sa.position + sa.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            _safeAreaRoot.anchorMin = anchorMin;
            _safeAreaRoot.anchorMax = anchorMax;
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;
        }

        // =====================================================================
        // 1. TITLE / HANGAR SCREEN (ANDROID 9:16 PORTRAIT)
        // =====================================================================
        private void BuildTitleScreen(RectTransform root)
        {
            _titlePanel = MakeRect("TitlePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            // --- TOP CURRENCY BAR (Record + Amber + DNA) ---
            var topBar = MakeRect("TopCurrencyBar", _titlePanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -118f), new Vector2(-28f, -20f));

            var recPill = MakeStyledPanel("RecordPill", topBar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(410f, 76f), DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 3f);
            recPill.pivot = new Vector2(0f, 0.5f);
            recPill.anchoredPosition = new Vector2(0f, 0f);
            _menuBestText = MakeText("BestScore", recPill, "★ RECORDE: 0", 24, DinoPalette.UiTextLight, Vector2.zero, new Vector2(380f, 56f), FontStyles.Bold);
            AddTextOutline(_menuBestText, DinoPalette.UiOutlineDark, 2f);

            var ambPill = MakeStyledPanel("AmberPill", topBar, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(410f, 76f), DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 3f);
            ambPill.pivot = new Vector2(1f, 0.5f);
            ambPill.anchoredPosition = new Vector2(0f, 0f);
            _menuAmberText = MakeText("TotalAmber", ambPill, "◆ 150 ÂMBAR", 26, DinoPalette.AmberGold, Vector2.zero, new Vector2(380f, 56f), FontStyles.Bold);
            AddTextOutline(_menuAmberText, DinoPalette.UiOutlineDark, 2f);

            // --- HERO TITLE LOGO (Upper Third, leaves center 3D T-Rex completely clear) ---
            var logoBox = MakeRect("HeroLogo", _titlePanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-460f, -320f), new Vector2(460f, -126f));
            var titleTxt = MakeText("GameTitle", logoBox, "DINO DASH", 92, DinoPalette.UiCtaAmberGlow, new Vector2(0f, 28f), new Vector2(880f, 108f), FontStyles.Bold);
            AddTextOutline(titleTxt, DinoPalette.UiOutlineDark, 4f);

            var ribbon = MakeStyledPanel("SubtitleRibbon", logoBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(540f, 52f), DinoPalette.UiBannerRed, DinoPalette.UiBronzeBorder, 2.5f);
            ribbon.anchoredPosition = new Vector2(0f, -46f);
            var subTxt = MakeText("Subtitle", ribbon, "FUGA DO METEORO", 26, DinoPalette.UiTextLight, Vector2.zero, new Vector2(510f, 42f), FontStyles.Bold);
            AddTextOutline(subTxt, DinoPalette.UiOutlineDark, 2f);

            _menuDnaText = MakeText("TotalDna", logoBox, "DNA: 0  •  FÓSSEIS: 0", 20, DinoPalette.ShieldCyan, new Vector2(0f, -92f), new Vector2(600f, 34f), FontStyles.Bold);
            AddTextOutline(_menuDnaText, DinoPalette.UiOutlineDark, 1.5f);

            // --- NAVIGATION BAR ABOVE DOCK (01 LOJA | 02 CONQUISTAS | 03 COLEÇÃO) ---
            var navRow = MakeRect("HubNavRow", _titlePanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-506f, 606f), new Vector2(506f, 678f));
            MakeStyledButton("BtnOpenShop", navRow, "LOJA", DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, DinoPalette.UiTextDark, new Vector2(-336f, 0f), new Vector2(322f, 68f), 26, () => OpenShop(true));
            MakeStyledButton("BtnOpenAch", navRow, "CONQUISTAS", DinoPalette.UiWoodDark, DinoPalette.UiBronzeBorder, DinoPalette.AmberBright, new Vector2(0f, 0f), new Vector2(322f, 68f), 24, () => OpenAchievements(true));
            MakeStyledButton("BtnOpenCol", navRow, "COLEÇÃO", DinoPalette.UiWoodDark, DinoPalette.UiBronzeBorder, DinoPalette.AmberBright, new Vector2(336f, 0f), new Vector2(322f, 68f), 26, () => OpenCollection(true));

            // --- BOTTOM SHEET HANGAR DOCK (One-Hand Thumb Zone) ---
            // Anchored cleanly to bottom of SafeAreaRoot so tall 20:9 Android screens expand the 3D stage gracefully
            var dock = MakeStyledPanel("BottomHangarDock", _titlePanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1012f, 570f), DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 4f);
            dock.pivot = new Vector2(0.5f, 0f);
            dock.anchoredPosition = new Vector2(0f, 22f);

            // Metagame Quick Strip (Missões | Incubadora | Desafio Diário)
            var metaRow = MakeRect("MetaRow", dock, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-480f, -84f), new Vector2(480f, -18f));
            MakeStyledButton("BtnMissions", metaRow, "MISSÕES", DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.AmberBright, new Vector2(-322f, 0f), new Vector2(304f, 60f), 21, () => OpenMissions(true));
            var incBtn = MakeStyledButton("BtnIncubator", metaRow, "INCUBADORA (1)", DinoPalette.UiStoneLight, DinoPalette.UiEmeraldBorder, DinoPalette.EmeraldRex, new Vector2(0f, 0f), new Vector2(304f, 60f), 20, () => OpenIncubator(true));
            _menuEggsBadge = incBtn.GetComponentInChildren<TMP_Text>();
            MakeStyledButton("BtnDaily", metaRow, "DESAFIO DIÁRIO", DinoPalette.AccentOrange, DinoPalette.UiOutlineDark, DinoPalette.UiTextDark, new Vector2(322f, 0f), new Vector2(304f, 60f), 21, () => _gm.StartRun(true));

            // 5 Dino Character Portrait Cards Row
            for (int i = 0; i < DinoPalette.Dinos.Length; i++)
            {
                int idx = i;
                var spec = DinoPalette.Dinos[i];
                float xPos = (i - 2) * 192f;
                var cardRt = MakeStyledPanel($"DinoCard_{spec.Name}", dock, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(180f, 146f), DinoPalette.UiCard, DinoPalette.UiBronzeBorder, 3f);
                cardRt.pivot = new Vector2(0.5f, 1f);
                cardRt.anchoredPosition = new Vector2(xPos, -100f);
                _dinoCardBgs[i] = cardRt.GetComponent<Image>();
                _dinoCardBorders[i] = cardRt.GetComponent<Outline>();

                var btn = cardRt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => _gm.SelectDino(idx));

                var nameTxt = MakeText("Name", cardRt, spec.Name.ToUpper(), 24, spec.PrimaryColor, new Vector2(0f, 40f), new Vector2(168f, 34f), FontStyles.Bold);
                AddTextOutline(nameTxt, DinoPalette.UiOutlineDark, 2f);
                MakeText("Role", cardRt, spec.Role, 13, DinoPalette.UiTextMuted, new Vector2(0f, 6f), new Vector2(168f, 22f), FontStyles.Bold);
                _dinoCostLabels[i] = MakeText("Cost", cardRt, "LIVRE", 15, DinoPalette.AmberGold, new Vector2(0f, -38f), new Vector2(168f, 40f), FontStyles.Bold);
            }

            // Upgrades Row (Fúria | Agilidade | Coleta)
            string[] statNames = { "FÚRIA", "AGILIDADE", "COLETA" };
            for (int s = 0; s < 3; s++)
            {
                int statIdx = s;
                float xPos = (s - 1) * 322f;
                var uBtn = MakeStyledButton($"Upg_{s}", dock, $"{statNames[s]} Nv1 (80 ◆)", DinoPalette.UiEmerald, DinoPalette.UiEmeraldBorder, DinoPalette.UiTextLight, new Vector2(xPos, -16f), new Vector2(304f, 68f), 19, () => _gm.TryUpgradeSelectedDino(statIdx));
                _upgradeLabels[s] = uBtn.GetComponentInChildren<TMP_Text>();
                AddTextOutline(_upgradeLabels[s], DinoPalette.UiOutlineDark, 1.5f);
            }

            // Skin Selector Button (compact bar above Play CTA)
            var skinBtn = MakeStyledButton("SkinBtn", dock, "SKIN: CLÁSSICO", DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.AmberBright, new Vector2(0f, -96f), new Vector2(948f, 60f), 22, () => _gm.CycleSkin());
            _skinBtnLabel = skinBtn.GetComponentInChildren<TMP_Text>();

            // Massive Glossy Amber-Gold Primary Play CTA (Bottom Thumb Zone)
            var playBtn = MakeStyledButton("PlayBtn", dock, "CORRER AGORA", DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, DinoPalette.UiTextDark, new Vector2(0f, -196f), new Vector2(948f, 108f), 42, () =>
            {
                if (DinoSaveSystem.IsDinoUnlocked(_gm.Player.SelectedDinoIndex)) _gm.StartRun(false);
                else _gm.TryUnlockSelectedDino();
            });
            _playBtnLabel = playBtn.GetComponentInChildren<TMP_Text>();
            AddTextOutline(_playBtnLabel, DinoPalette.UiCtaAmberGlow, 1.5f);

            MakeText("ControlsHint", dock, "SWIPE ←/→ PISTAS  •  ↑ PULAR  •  ↓ DESLIZAR  •  BOTÃO FÚRIA", 16, DinoPalette.UiTextMuted, new Vector2(0f, -264f), new Vector2(940f, 28f), FontStyles.Bold);
        }

        // =====================================================================
        // 2. IN-GAME HUD (ANDROID 9:16 PORTRAIT — ONE-HAND ERGONOMICS)
        // =====================================================================
        private void BuildHudScreen(RectTransform root)
        {
            _hudPanel = MakeRect("HudPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            // --- TOP-LEFT: Compact Distance/Score, Amber & Emerald Combo Stack ---
            var scorePill = MakeStyledPanel("ScorePill", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(276f, 92f), DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 3f);
            scorePill.pivot = new Vector2(0f, 1f);
            scorePill.anchoredPosition = new Vector2(22f, -20f);
            _hudScoreText = MakeText("ScoreVal", scorePill, "0", 38, DinoPalette.UiTextLight, new Vector2(12f, 14f), new Vector2(246f, 44f), FontStyles.Bold, TextAlignmentOptions.Left);
            AddTextOutline(_hudScoreText, DinoPalette.UiOutlineDark, 2f);
            _hudDistText = MakeText("DistVal", scorePill, "0 m", 22, DinoPalette.AmberBright, new Vector2(12f, -24f), new Vector2(246f, 30f), FontStyles.Bold, TextAlignmentOptions.Left);

            var amberPill = MakeStyledPanel("AmberPill", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, 54f), DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 2.5f);
            amberPill.pivot = new Vector2(0f, 1f);
            amberPill.anchoredPosition = new Vector2(22f, -122f);
            _hudAmberText = MakeText("AmberVal", amberPill, "◆ 0", 26, DinoPalette.AmberGold, new Vector2(10f, 0f), new Vector2(196f, 42f), FontStyles.Bold, TextAlignmentOptions.Left);
            AddTextOutline(_hudAmberText, DinoPalette.UiOutlineDark, 1.5f);

            var comboRt = MakeStyledPanel("ComboChip", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(176f, 48f), DinoPalette.UiEmerald, DinoPalette.UiEmeraldBorder, 2.5f);
            comboRt.pivot = new Vector2(0f, 1f);
            comboRt.anchoredPosition = new Vector2(22f, -186f);
            _hudComboText = MakeText("ComboTxt", comboRt, "COMBO x2", 22, DinoPalette.UiTextLight, Vector2.zero, new Vector2(164f, 40f), FontStyles.Bold);
            AddTextOutline(_hudComboText, DinoPalette.UiOutlineDark, 1.5f);
            _hudComboObj = comboRt.gameObject;
            _hudComboObj.SetActive(false);

            // --- TOP-CENTER: Volcanic Biome Plaque + Fiery Meteor Progress Bar ---
            var biomePill = MakeStyledPanel("BiomePill", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(400f, 102f), DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 3.5f);
            biomePill.pivot = new Vector2(0.5f, 1f);
            biomePill.anchoredPosition = new Vector2(0f, -20f);
            _hudBiomeText = MakeText("BiomeTxt", biomePill, "SELVA JURÁSSICA", 23, DinoPalette.AmberBright, new Vector2(0f, 18f), new Vector2(376f, 42f), FontStyles.Bold);
            AddTextOutline(_hudBiomeText, DinoPalette.UiOutlineDark, 2f);

            // Meteor threat / biome progress bar inside bottom of plaque
            var mTrack = MakeStyledPanel("MeteorTrack", biomePill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(340f, 22f), DinoPalette.UiDeepNight, DinoPalette.UiBronzeBorder, 1.5f);
            mTrack.pivot = new Vector2(0.5f, 0f);
            mTrack.anchoredPosition = new Vector2(0f, 12f);
            var mFillRt = MakeRect("MeteorFill", mTrack, Vector2.zero, new Vector2(0.15f, 1f), new Vector2(3f, 3f), new Vector2(-3f, -3f));
            _meteorProgressFill = mFillRt.gameObject.AddComponent<Image>();
            _meteorProgressFill.sprite = _roundedSprite;
            _meteorProgressFill.type = Image.Type.Sliced;
            _meteorProgressFill.color = DinoPalette.FrenzyFlame;

            // Active Power-ups Strip cleanly below biome plaque
            _hudPowerupsText = MakeText("PowerupsStrip", _hudPanel.transform, "", 22, DinoPalette.ShieldCyan, Vector2.zero, new Vector2(540f, 40f), FontStyles.Bold);
            AddTextOutline(_hudPowerupsText, DinoPalette.UiOutlineDark, 1.5f);
            var puRt = _hudPowerupsText.GetComponent<RectTransform>();
            puRt.anchorMin = new Vector2(0.5f, 1f); puRt.anchorMax = new Vector2(0.5f, 1f);
            puRt.anchoredPosition = new Vector2(0f, -148f);

            // --- TOP-RIGHT: Vertical Utility Buttons (Pause + Sound) ---
            var pauseBtn = MakeStyledButton("PauseBtn", _hudPanel.transform, "||", DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, DinoPalette.UiTextLight, Vector2.zero, new Vector2(88f, 88f), 32, () => _gm.TogglePause());
            var pRt = pauseBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 1f); pRt.anchorMax = new Vector2(1f, 1f); pRt.pivot = new Vector2(1f, 1f);
            pRt.anchoredPosition = new Vector2(-22f, -20f);

            var muteBtn = MakeStyledButton("MuteBtn", _hudPanel.transform, "SOM", DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, DinoPalette.AmberBright, Vector2.zero, new Vector2(88f, 62f), 18, () =>
            {
                DinoAudioManager.Instance?.ToggleMute();
                UpdateMuteLabel();
            });
            var mRt = muteBtn.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(1f, 1f); mRt.anchorMax = new Vector2(1f, 1f); mRt.pivot = new Vector2(1f, 1f);
            mRt.anchoredPosition = new Vector2(-22f, -120f);
            _muteBtnLabel = muteBtn.GetComponentInChildren<TMP_Text>();

            // --- BOTTOM THUMB ZONE (Android One-Hand Ergonomic Controls: PULAR | FÚRIA! | DESLIZAR) ---
            // Swipe anywhere on the open 70% play area switches lanes/jumps/rolls; these thumb buttons give instant tactile access
            _touchBar = MakeRect("TouchControlsBar", _hudPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 26f), new Vector2(-24f, 186f)).gameObject;

            // Left Tactile Wood Jump Button (supports hold for Ptera glide / variable jump)
            var jumpBtn = MakeStyledButton("BtnJump", _touchBar.transform, "▲\nPULAR", DinoPalette.UiWood, DinoPalette.UiWoodBorder, DinoPalette.UiTextLight, Vector2.zero, new Vector2(174f, 146f), 26, null);
            var jRt = jumpBtn.GetComponent<RectTransform>();
            jRt.anchorMin = new Vector2(0f, 0.5f); jRt.anchorMax = new Vector2(0f, 0.5f); jRt.pivot = new Vector2(0f, 0.5f);
            jRt.anchoredPosition = new Vector2(0f, 0f);
            AddTextOutline(jumpBtn.GetComponentInChildren<TMP_Text>(), DinoPalette.UiOutlineDark, 2f);
            AddPointerDownUp(jumpBtn.gameObject, () => _gm.Player.RequestJump(true), () => _gm.Player.ReleaseJumpHold());

            // Center Chunky Glossy Amber-Gold Fury CTA Pill
            var dashRt = MakeStyledPanel("BtnDash", _touchBar.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(450f, 134f), DinoPalette.UiStoneDark, DinoPalette.UiAmberBorder, 4f);
            dashRt.anchoredPosition = Vector2.zero;
            var fillRt = MakeRect("FuryFill", dashRt, Vector2.zero, new Vector2(0f, 1f), new Vector2(6f, 6f), new Vector2(-6f, -6f));
            _furyFillImg = fillRt.gameObject.AddComponent<Image>();
            _furyFillImg.sprite = _roundedSprite;
            _furyFillImg.type = Image.Type.Sliced;
            _furyFillImg.color = DinoPalette.UiCtaAmber;
            _furyLabelText = MakeText("FuryLbl", dashRt, "FÚRIA 0%", 34, DinoPalette.UiTextLight, Vector2.zero, new Vector2(420f, 70f), FontStyles.Bold);
            AddTextOutline(_furyLabelText, DinoPalette.UiOutlineDark, 2.5f);
            _dashBtn = dashRt.gameObject.AddComponent<Button>();
            _dashBtn.onClick.AddListener(() => _gm.Player.RequestDash());

            // Right Tactile Volcanic Stone Slide/Roll Button
            var rollBtn = MakeStyledButton("BtnRoll", _touchBar.transform, "▼\nDESLIZAR", DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.UiTextLight, Vector2.zero, new Vector2(174f, 146f), 24, () => _gm.Player.RequestRollOrFastFall());
            var rRt = rollBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(1f, 0.5f); rRt.anchorMax = new Vector2(1f, 0.5f); rRt.pivot = new Vector2(1f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, 0f);
            AddTextOutline(rollBtn.GetComponentInChildren<TMP_Text>(), DinoPalette.UiOutlineDark, 2f);
        }

        // =====================================================================
        // 3. MODALS: MISSIONS, INCUBATOR, PAUSE & GAME OVER (PORTRAIT SIZED)
        // =====================================================================
        private void BuildMissionsModal(RectTransform root)
        {
            _missionsModal = MakeRect("MissionsModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _missionsModal.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.80f);

            var card = MakeStyledPanel("MissionsCard", _missionsModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(920f, 680f), DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 4f);
            var mTitle = MakeText("MTitle", card, "MISSÕES DIÁRIAS", 46, DinoPalette.AmberBright, new Vector2(0f, 268f), new Vector2(820f, 64f), FontStyles.Bold);
            AddTextOutline(mTitle, DinoPalette.UiOutlineDark, 2.5f);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float y = 128f - i * 136f;
                var row = MakeStyledPanel($"MRow_{i}", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(840f, 114f), DinoPalette.UiCard, DinoPalette.UiBronzeBorder, 2f);
                row.anchoredPosition = new Vector2(0f, y);
                _missionRows[i] = MakeText("Txt", row, "", 22, DinoPalette.UiTextLight, new Vector2(-130f, 0f), new Vector2(540f, 88f), FontStyles.Bold, TextAlignmentOptions.Left);
                _missionClaimBtns[i] = MakeStyledButton("Claim", row, "RESGATAR", DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, DinoPalette.UiTextDark, new Vector2(280f, 0f), new Vector2(230f, 70f), 21, () =>
                {
                    if (DinoSaveSystem.TryClaimMission(idx, MissionTargets[idx], MissionRewards[idx]))
                    {
                        DinoAudioManager.Instance?.PlayEgg();
                        ShowToast($"+{MissionRewards[idx]} ÂMBAR + 1 FÓSSIL!");
                        RefreshMissionsModal();
                        RefreshTitleStats();
                    }
                });
            }

            MakeStyledButton("CloseMissions", card, "FECHAR", DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.UiTextLight, new Vector2(0f, -268f), new Vector2(420f, 78f), 26, () => OpenMissions(false));
            _missionsModal.SetActive(false);
        }

        private void BuildIncubatorModal(RectTransform root)
        {
            _incubatorModal = MakeRect("IncubatorModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _incubatorModal.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.80f);

            var card = MakeStyledPanel("IncCard", _incubatorModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(880f, 540f), DinoPalette.UiStoneDark, DinoPalette.UiEmeraldBorder, 4f);
            var iTitle = MakeText("ITitle", card, "INCUBADORA DE OVOS", 44, DinoPalette.EmeraldRex, new Vector2(0f, 195f), new Vector2(800f, 60f), FontStyles.Bold);
            AddTextOutline(iTitle, DinoPalette.UiOutlineDark, 2.5f);
            _incubatorStatusText = MakeText("IStatus", card, "", 26, DinoPalette.UiTextLight, new Vector2(0f, 55f), new Vector2(780f, 130f), FontStyles.Bold);

            MakeStyledButton("HatchBtn", card, "CHOCAR OVO AGORA", DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, DinoPalette.UiTextDark, new Vector2(0f, -80f), new Vector2(620f, 88f), 28, () =>
            {
                string res = DinoSaveSystem.HatchOneEgg();
                DinoAudioManager.Instance?.PlayEgg();
                ShowToast(res);
                RefreshIncubatorModal();
                RefreshTitleStats();
            });
            MakeStyledButton("CloseInc", card, "FECHAR", DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.UiTextLight, new Vector2(0f, -190f), new Vector2(420f, 72f), 24, () => OpenIncubator(false));
            _incubatorModal.SetActive(false);
        }

        // =====================================================================
        // 01 — LOJA (ANDROID 9:16 PORTRAIT: DINOSSAUROS | PODERES | OFERTAS)
        // =====================================================================
        private void BuildShopModal(RectTransform root)
        {
            _shopModal = MakeRect("ShopModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _shopModal.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.94f);

            var frame = MakeStyledPanel("ShopFrame", _shopModal.transform, Vector2.zero, Vector2.one, Vector2.zero, DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 4f);
            frame.offsetMin = new Vector2(20f, 20f);
            frame.offsetMax = new Vector2(-20f, -20f);

            // Header: Back Button + "LOJA" Plaque + Currency Pills
            var header = MakeRect("ShopHeader", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -124f), new Vector2(-20f, -16f));
            var backBtn = MakeStyledButton("ShopBack", header, "◄", DinoPalette.UiWood, DinoPalette.UiAmberBorder, DinoPalette.UiTextLight, Vector2.zero, new Vector2(88f, 88f), 36, () => OpenShop(false));
            var bRt = backBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f); bRt.anchorMax = new Vector2(0f, 0.5f); bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = Vector2.zero;

            var titlePlaque = MakeStyledPanel("ShopTitlePlaque", header, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(360f, 88f), DinoPalette.UiWoodDark, DinoPalette.UiBronzeBorder, 3.5f);
            titlePlaque.anchoredPosition = new Vector2(-60f, 0f);
            var sTitle = MakeText("ShopTitle", titlePlaque, "LOJA", 48, DinoPalette.UiCtaAmberGlow, Vector2.zero, new Vector2(320f, 70f), FontStyles.Bold);
            AddTextOutline(sTitle, DinoPalette.UiOutlineDark, 3f);

            var curCol = MakeRect("ShopCurCol", header, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-260f, -46f), new Vector2(0f, 46f));
            var ambPill = MakeStyledPanel("ShopAmb", curCol, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(250f, 42f), DinoPalette.UiPill, DinoPalette.UiBronzeBorder, 2f);
            ambPill.pivot = new Vector2(0.5f, 1f); ambPill.anchoredPosition = Vector2.zero;
            _shopAmberText = MakeText("Txt", ambPill, "◆ 150", 22, DinoPalette.AmberGold, Vector2.zero, new Vector2(230f, 34f), FontStyles.Bold);

            var dnaPill = MakeStyledPanel("ShopDna", curCol, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(250f, 42f), DinoPalette.UiPill, DinoPalette.UiBronzeBorder, 2f);
            dnaPill.pivot = new Vector2(0.5f, 0f); dnaPill.anchoredPosition = Vector2.zero;
            _shopDnaText = MakeText("Txt", dnaPill, "DNA 0", 20, DinoPalette.ShieldCyan, Vector2.zero, new Vector2(230f, 34f), FontStyles.Bold);

            // Tabs Row: DINOSSAUROS | PODERES | OFERTAS
            var tabRow = MakeRect("ShopTabs", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -206f), new Vector2(-24f, -138f));
            string[] tabLabels = { "DINOSSAUROS", "PODERES", "OFERTAS" };
            for (int t = 0; t < 3; t++)
            {
                int tabIdx = t;
                float x = (t - 1) * 326f;
                var tBtn = MakeStyledButton($"ShopTab_{t}", tabRow, tabLabels[t], DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.UiTextLight, new Vector2(x, 0f), new Vector2(314f, 62f), 22, () => SelectShopTab(tabIdx));
                _shopTabBgs[t] = tBtn.GetComponent<Image>();
            }

            // Content Area
            var contentArea = MakeRect("ShopContent", frame, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 178f), new Vector2(-24f, -222f));

            // TAB 0: DINOSSAUROS (5 Horizontal Wood/Stone Cards matching reference)
            _shopDinosTab = MakeRect("ShopDinosTab", contentArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            for (int i = 0; i < DinoPalette.Dinos.Length; i++)
            {
                int idx = i;
                var spec = DinoPalette.Dinos[i];
                float yAnchor = 1f - (i + 0.5f) / 5f;
                var row = MakeStyledPanel($"ShopDinoRow_{spec.Name}", _shopDinosTab.transform, new Vector2(0.5f, yAnchor), new Vector2(0.5f, yAnchor), new Vector2(960f, 210f), DinoPalette.UiWoodDark, DinoPalette.UiBronzeBorder, 3.5f);

                // Species Color Portrait Swatch on Left
                var swatch = MakeStyledPanel("Swatch", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(150f, 166f), spec.PrimaryColor, DinoPalette.UiAmberBorder, 3f);
                swatch.pivot = new Vector2(0f, 0.5f);
                swatch.anchoredPosition = new Vector2(22f, 0f);
                var swTxt = MakeText("Initial", swatch, spec.Name.ToUpper(), 26, DinoPalette.UiTextLight, Vector2.zero, new Vector2(140f, 44f), FontStyles.Bold);
                AddTextOutline(swTxt, DinoPalette.UiOutlineDark, 2.5f);

                // Dino Name + Perk + Stars
                var nm = MakeText("DinoName", row, $"{spec.Name.ToUpper()} • {spec.Role}", 28, DinoPalette.UiCtaAmberGlow, new Vector2(-20f, 52f), new Vector2(540f, 40f), FontStyles.Bold, TextAlignmentOptions.Left);
                AddTextOutline(nm, DinoPalette.UiOutlineDark, 2f);
                MakeText("DinoPerk", row, spec.Perk, 20, DinoPalette.UiTextLight, new Vector2(-20f, 8f), new Vector2(540f, 32f), FontStyles.Normal, TextAlignmentOptions.Left);
                _shopDinoStars[i] = MakeText("DinoStars", row, "★☆☆☆☆  Nv 1", 22, DinoPalette.RarityLegendary, new Vector2(-20f, -44f), new Vector2(360f, 36f), FontStyles.Bold, TextAlignmentOptions.Left);

                // Action Button on Right (EQUIPADO / EQUIPAR / DESBLOQUEAR)
                var actBtn = MakeStyledButton("ActionBtn", row, "EQUIPAR", DinoPalette.UiWood, DinoPalette.UiAmberBorder, DinoPalette.UiTextLight, new Vector2(315f, -14f), new Vector2(280f, 78f), 22, () =>
                {
                    if (DinoSaveSystem.IsDinoUnlocked(idx))
                    {
                        _gm.SelectDino(idx);
                    }
                    else
                    {
                        _gm.SelectDino(idx);
                        _gm.TryUnlockSelectedDino();
                    }
                    RefreshShopModal();
                    RefreshTitleStats();
                });
                _shopDinoActionBgs[i] = actBtn.GetComponent<Image>();
                _shopDinoActionLabels[i] = actBtn.GetComponentInChildren<TMP_Text>();
                AddTextOutline(_shopDinoActionLabels[i], DinoPalette.UiOutlineDark, 1.5f);
            }

            // TAB 1: PODERES (Upgrades Nv 1-5 + Skins)
            _shopPowersTab = MakeRect("ShopPowersTab", contentArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            string[] powerTitles = { "FÚRIA DE METEORO", "AGILIDADE & PULO", "ÍMÃ & COLETA" };
            string[] powerDescs = { "Carrega a barra de Fúria mais rápido e amplia o Dash", "Melhora resposta lateral e impulsão do pulo", "Aumenta o alcance de coleta de âmbares e moedas" };
            for (int p = 0; p < 3; p++)
            {
                int statIdx = p;
                var pCard = MakeStyledPanel($"PowerCard_{p}", _shopPowersTab.transform, new Vector2(0.5f, 0.80f - p * 0.24f), new Vector2(0.5f, 0.80f - p * 0.24f), new Vector2(960f, 200f), DinoPalette.UiWoodDark, DinoPalette.UiBronzeBorder, 3.5f);
                var pt = MakeText("Title", pCard, powerTitles[p], 30, DinoPalette.AmberBright, new Vector2(-130f, 40f), new Vector2(620f, 44f), FontStyles.Bold, TextAlignmentOptions.Left);
                AddTextOutline(pt, DinoPalette.UiOutlineDark, 2f);
                MakeText("Desc", pCard, powerDescs[p], 20, DinoPalette.UiTextMuted, new Vector2(-130f, -20f), new Vector2(620f, 56f), FontStyles.Normal, TextAlignmentOptions.Left);

                var uBtn = MakeStyledButton("UpgradeBtn", pCard, "EVOLUIR", DinoPalette.UiEmerald, DinoPalette.UiEmeraldBorder, DinoPalette.UiTextLight, new Vector2(315f, 0f), new Vector2(276f, 84f), 22, () =>
                {
                    _gm.TryUpgradeSelectedDino(statIdx);
                    RefreshShopModal();
                });
                _shopPowerLabels[p] = uBtn.GetComponentInChildren<TMP_Text>();
                AddTextOutline(_shopPowerLabels[p], DinoPalette.UiOutlineDark, 1.5f);
            }

            var skinCard = MakeStyledPanel("SkinShopCard", _shopPowersTab.transform, new Vector2(0.5f, 0.10f), new Vector2(0.5f, 0.10f), new Vector2(960f, 150f), DinoPalette.UiCard, DinoPalette.UiAmberBorder, 3f);
            var sBtn = MakeStyledButton("CycleSkinShop", skinCard, "TROCAR SKIN: CLÁSSICO", DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, DinoPalette.UiTextDark, Vector2.zero, new Vector2(760f, 84f), 28, () =>
            {
                _gm.CycleSkin();
                RefreshShopModal();
            });
            _shopSkinLabel = sBtn.GetComponentInChildren<TMP_Text>();
            _shopPowersTab.SetActive(false);

            // TAB 2: OFERTAS (Daily Offer + Incubator Shortcut)
            _shopOffersTab = MakeRect("ShopOffersTab", contentArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var offerHero = MakeStyledPanel("OfferHero", _shopOffersTab.transform, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(920f, 440f), DinoPalette.UiWoodDark, DinoPalette.RarityLegendary, 4f);
            var ohTitle = MakeText("OhTitle", offerHero, "★ BAÚ PRÉ-HISTÓRICO DO DIA ★", 38, DinoPalette.RarityLegendary, new Vector2(0f, 130f), new Vector2(840f, 56f), FontStyles.Bold);
            AddTextOutline(ohTitle, DinoPalette.UiOutlineDark, 2.5f);
            MakeText("OhDesc", offerHero, "+75 ÂMBAR DOURADO\n+1 OVO RARO PARA A INCUBADORA\n(Grátis 1x por dia!)", 28, DinoPalette.UiTextLight, new Vector2(0f, 10f), new Vector2(820f, 140f), FontStyles.Bold);
            _shopOfferBtn = MakeStyledButton("ClaimDailyOfferBtn", offerHero, "RESGATAR OFERTA GRÁTIS", DinoPalette.UiEmerald, DinoPalette.UiEmeraldBorder, DinoPalette.UiTextLight, new Vector2(0f, -135f), new Vector2(640f, 92f), 28, ClaimDailyOffer);
            _shopOfferBtnLabel = _shopOfferBtn.GetComponentInChildren<TMP_Text>();
            AddTextOutline(_shopOfferBtnLabel, DinoPalette.UiOutlineDark, 2f);

            MakeStyledButton("OfferToIncubator", _shopOffersTab.transform, "ABRIR INCUBADORA DE OVOS", DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.AmberBright, new Vector2(0f, -260f), new Vector2(640f, 84f), 25, () =>
            {
                OpenShop(false);
                OpenIncubator(true);
            });
            _shopOffersTab.SetActive(false);

            // Bottom Footer: OFERTA DO DIA button + Countdown
            var footerBtn = MakeStyledButton("ShopFooterOffer", frame, "OFERTA DO DIA", DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, DinoPalette.UiTextDark, Vector2.zero, new Vector2(760f, 88f), 34, () => SelectShopTab(2));
            var fRt = footerBtn.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.5f, 0f); fRt.anchorMax = new Vector2(0.5f, 0f); fRt.pivot = new Vector2(0.5f, 0f);
            fRt.anchoredPosition = new Vector2(0f, 64f);
            _shopOfferTimerText = MakeText("OfferTimer", frame, "TERMINA EM 04:23:18", 22, DinoPalette.UiTextLight, Vector2.zero, new Vector2(600f, 36f), FontStyles.Bold);
            var otRt = _shopOfferTimerText.GetComponent<RectTransform>();
            otRt.anchorMin = new Vector2(0.5f, 0f); otRt.anchorMax = new Vector2(0.5f, 0f); otRt.pivot = new Vector2(0.5f, 0f);
            otRt.anchoredPosition = new Vector2(0f, 20f);

            _shopModal.SetActive(false);
        }

        // =====================================================================
        // 02 — CONQUISTAS (ANDROID 9:16 PORTRAIT: PROGRESSO GERAL + RESGATAR TUDO)
        // =====================================================================
        private void BuildAchievementsModal(RectTransform root)
        {
            _achievementsModal = MakeRect("AchievementsModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _achievementsModal.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.94f);

            var frame = MakeStyledPanel("AchFrame", _achievementsModal.transform, Vector2.zero, Vector2.one, Vector2.zero, DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 4f);
            frame.offsetMin = new Vector2(20f, 20f);
            frame.offsetMax = new Vector2(-20f, -20f);

            // Header: Back + CONQUISTAS + Counter Badge (X / 4)
            var header = MakeRect("AchHeader", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -124f), new Vector2(-20f, -16f));
            var backBtn = MakeStyledButton("AchBack", header, "◄", DinoPalette.UiWood, DinoPalette.UiAmberBorder, DinoPalette.UiTextLight, Vector2.zero, new Vector2(88f, 88f), 36, () => OpenAchievements(false));
            var bRt = backBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f); bRt.anchorMax = new Vector2(0f, 0.5f); bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = Vector2.zero;

            var titlePlaque = MakeStyledPanel("AchPlaque", header, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(480f, 88f), DinoPalette.UiWoodDark, DinoPalette.UiBronzeBorder, 3.5f);
            var aTitle = MakeText("AchTitle", titlePlaque, "CONQUISTAS", 42, DinoPalette.UiCtaAmberGlow, Vector2.zero, new Vector2(450f, 66f), FontStyles.Bold);
            AddTextOutline(aTitle, DinoPalette.UiOutlineDark, 3f);

            var countPill = MakeStyledPanel("AchCountPill", header, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(180f, 66f), DinoPalette.UiPill, DinoPalette.UiBronzeBorder, 2.5f);
            countPill.pivot = new Vector2(1f, 0.5f); countPill.anchoredPosition = Vector2.zero;
            _achCountBadge = MakeText("CountTxt", countPill, "0 / 4", 26, DinoPalette.AmberBright, Vector2.zero, new Vector2(160f, 44f), FontStyles.Bold);

            // Overall Progress Bar Card (PROGRESSO GERAL)
            var overallCard = MakeStyledPanel("OverallCard", frame, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(960f, 134f), DinoPalette.UiWoodDark, DinoPalette.UiBronzeBorder, 3.5f);
            overallCard.pivot = new Vector2(0.5f, 1f);
            overallCard.anchoredPosition = new Vector2(0f, -142f);

            MakeText("OvLbl", overallCard, "★  PROGRESSO GERAL", 26, DinoPalette.UiTextLight, new Vector2(-140f, 34f), new Vector2(600f, 38f), FontStyles.Bold, TextAlignmentOptions.Left);
            _achOverallPctText = MakeText("OvPct", overallCard, "0%", 34, DinoPalette.UiCtaAmberGlow, new Vector2(360f, 0f), new Vector2(160f, 54f), FontStyles.Bold, TextAlignmentOptions.Right);
            AddTextOutline(_achOverallPctText, DinoPalette.UiOutlineDark, 2f);

            var ovTrack = MakeStyledPanel("OvTrack", overallCard, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(720f, 30f), DinoPalette.UiDeepNight, DinoPalette.UiBronzeBorder, 2f);
            ovTrack.pivot = new Vector2(0f, 0f);
            ovTrack.anchoredPosition = new Vector2(42f, 24f);
            var ovFillRt = MakeRect("OvFill", ovTrack, Vector2.zero, new Vector2(0.05f, 1f), new Vector2(3f, 3f), new Vector2(-3f, -3f));
            _achOverallFill = ovFillRt.gameObject.AddComponent<Image>();
            _achOverallFill.sprite = _roundedSprite;
            _achOverallFill.type = Image.Type.Sliced;
            _achOverallFill.color = DinoPalette.UiCtaAmber;

            // 4 Achievement Rows (matching reference)
            var listArea = MakeRect("AchListArea", frame, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 168f), new Vector2(-24f, -298f));
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float yAnchor = 1f - (i + 0.5f) / 4f;
                var row = MakeStyledPanel($"AchRow_{i}", listArea, new Vector2(0.5f, yAnchor), new Vector2(0.5f, yAnchor), new Vector2(960f, 230f), DinoPalette.UiWoodDark, DinoPalette.UiBronzeBorder, 3.5f);

                // Left Medal Emblem
                var medal = MakeStyledPanel("Medal", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(124f, 124f), DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, 3f);
                medal.pivot = new Vector2(0f, 0.5f); medal.anchoredPosition = new Vector2(24f, 0f);
                var mTxt = MakeText("Icon", medal, i == 0 ? "★" : i == 1 ? "◆" : i == 2 ? "⚡" : "▲", 46, DinoPalette.UiTextDark, Vector2.zero, new Vector2(100f, 80f), FontStyles.Bold);

                // Center Title + Description + Orange Progress Bar
                var tTxt = MakeText("Title", row, DinoSaveSystem.AchievementTitles[i], 28, DinoPalette.UiTextLight, new Vector2(-30f, 58f), new Vector2(540f, 40f), FontStyles.Bold, TextAlignmentOptions.Left);
                AddTextOutline(tTxt, DinoPalette.UiOutlineDark, 2f);
                MakeText("Desc", row, DinoSaveSystem.AchievementDescs[i], 19, DinoPalette.UiTextMuted, new Vector2(-30f, 18f), new Vector2(540f, 30f), FontStyles.Normal, TextAlignmentOptions.Left);

                var rTrack = MakeStyledPanel("RowTrack", row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(520f, 28f), DinoPalette.UiDeepNight, DinoPalette.UiBronzeBorder, 2f);
                rTrack.anchoredPosition = new Vector2(-40f, -34f);
                var rFillRt = MakeRect("RowFill", rTrack, Vector2.zero, new Vector2(0.05f, 1f), new Vector2(3f, 3f), new Vector2(-3f, -3f));
                _achRowFills[i] = rFillRt.gameObject.AddComponent<Image>();
                _achRowFills[i].sprite = _roundedSprite;
                _achRowFills[i].type = Image.Type.Sliced;
                _achRowFills[i].color = DinoPalette.UiCtaAmber;

                _achRowProgTexts[i] = MakeText("ProgTxt", row, "0 / 0", 20, DinoPalette.AmberBright, new Vector2(-40f, -72f), new Vector2(520f, 30f), FontStyles.Bold, TextAlignmentOptions.Right);

                // Right Reward Claim Box
                var claimBtn = MakeStyledButton("ClaimBtn", row, $"+{DinoSaveSystem.AchievementRewards[i]} ◆", DinoPalette.UiCard, DinoPalette.UiBronzeBorder, DinoPalette.AmberGold, new Vector2(354f, 0f), new Vector2(204f, 134f), 22, () =>
                {
                    if (DinoSaveSystem.TryClaimAchievement(idx))
                    {
                        DinoAudioManager.Instance?.PlayEgg();
                        ShowToast($"CONQUISTA RESGATADA! +{DinoSaveSystem.AchievementRewards[idx]} ◆");
                        RefreshAchievementsModal();
                        RefreshTitleStats();
                    }
                });
                _achRowClaimBtns[i] = claimBtn;
                _achRowClaimLabels[i] = claimBtn.GetComponentInChildren<TMP_Text>();
            }

            // Bottom Footer: RESGATAR TUDO
            var claimAllBtn = MakeStyledButton("ClaimAllAchBtn", frame, "RESGATAR TUDO", DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, DinoPalette.UiTextDark, Vector2.zero, new Vector2(780f, 96f), 34, () =>
            {
                int n = DinoSaveSystem.ClaimAllAchievements();
                if (n > 0)
                {
                    DinoAudioManager.Instance?.PlayEgg();
                    ShowToast($"{n} CONQUISTA(S) RESGATADA(S)!");
                    RefreshAchievementsModal();
                    RefreshTitleStats();
                }
                else
                {
                    ShowToast("Nenhuma conquista pronta para resgate ainda!");
                }
            });
            var caRt = claimAllBtn.GetComponent<RectTransform>();
            caRt.anchorMin = new Vector2(0.5f, 0f); caRt.anchorMax = new Vector2(0.5f, 0f); caRt.pivot = new Vector2(0.5f, 0f);
            caRt.anchoredPosition = new Vector2(0f, 36f);

            _achievementsModal.SetActive(false);
        }

        // =====================================================================
        // 03 — COLEÇÃO (ANDROID 9:16 PORTRAIT: 2x3 RARITY GRID + FILTER TABS)
        // =====================================================================
        private void BuildCollectionModal(RectTransform root)
        {
            _collectionModal = MakeRect("CollectionModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _collectionModal.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.94f);

            var frame = MakeStyledPanel("ColFrame", _collectionModal.transform, Vector2.zero, Vector2.one, Vector2.zero, DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 4f);
            frame.offsetMin = new Vector2(20f, 20f);
            frame.offsetMax = new Vector2(-20f, -20f);

            // Header: Back + COLEÇÃO + Amber Pill
            var header = MakeRect("ColHeader", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -124f), new Vector2(-20f, -16f));
            var backBtn = MakeStyledButton("ColBack", header, "◄", DinoPalette.UiWood, DinoPalette.UiAmberBorder, DinoPalette.UiTextLight, Vector2.zero, new Vector2(88f, 88f), 36, () => OpenCollection(false));
            var bRt = backBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f); bRt.anchorMax = new Vector2(0f, 0.5f); bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = Vector2.zero;

            var titlePlaque = MakeStyledPanel("ColPlaque", header, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400f, 88f), DinoPalette.UiWoodDark, DinoPalette.UiBronzeBorder, 3.5f);
            titlePlaque.anchoredPosition = new Vector2(-40f, 0f);
            var cTitle = MakeText("ColTitle", titlePlaque, "COLEÇÃO", 44, DinoPalette.UiCtaAmberGlow, Vector2.zero, new Vector2(360f, 66f), FontStyles.Bold);
            AddTextOutline(cTitle, DinoPalette.UiOutlineDark, 3f);

            var ambPill = MakeStyledPanel("ColAmb", header, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(240f, 66f), DinoPalette.UiPill, DinoPalette.UiBronzeBorder, 2.5f);
            ambPill.pivot = new Vector2(1f, 0.5f); ambPill.anchoredPosition = Vector2.zero;
            _colAmberText = MakeText("Txt", ambPill, "◆ 150", 24, DinoPalette.AmberGold, Vector2.zero, new Vector2(220f, 44f), FontStyles.Bold);

            // Filter Tabs: TUDO | MOEDAS | ITENS | RARO
            var tabRow = MakeRect("ColTabs", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -206f), new Vector2(-24f, -138f));
            string[] fLabels = { "TUDO", "MOEDAS", "ITENS", "RARO" };
            for (int f = 0; f < 4; f++)
            {
                int fIdx = f;
                float x = (f - 1.5f) * 242f;
                var fBtn = MakeStyledButton($"ColTab_{f}", tabRow, fLabels[f], DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.UiTextLight, new Vector2(x, 0f), new Vector2(230f, 62f), 22, () => SelectCollectionFilter(fIdx));
                _colTabBgs[f] = fBtn.GetComponent<Image>();
            }

            // 2x3 Rarity Cards Grid (Lendário Ouro / Raro Prata / Comum Bronze)
            var gridArea = MakeRect("ColGrid", frame, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 186f), new Vector2(-24f, -222f));
            string[] rarityLabels = { "COMUM", "RARO", "LENDÁRIO" };
            Color[] rarityColors = { DinoPalette.RarityCommon, DinoPalette.RarityRare, DinoPalette.RarityLegendary };
            string[] itemGlyphs = { "★", "◆", "●", "☄", "♣", "⚡" };

            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                int rar = DinoSaveSystem.CollectionRarities[i];
                Color rarCol = rarityColors[rar];

                float xAnchor = col == 0 ? 0.255f : 0.745f;
                float yAnchor = row == 0 ? 0.83f : row == 1 ? 0.50f : 0.17f;

                var card = MakeStyledPanel($"ColCard_{i}", gridArea, new Vector2(xAnchor, yAnchor), new Vector2(xAnchor, yAnchor), new Vector2(464f, 340f), DinoPalette.UiWoodDark, rarCol, 5f);
                _colCards[i] = card.gameObject;

                // Top-Right Counter
                _colCardCounts[i] = MakeText("Count", card, $"0 / {DinoSaveSystem.CollectionTargets[i]}", 22, DinoPalette.UiTextLight, new Vector2(115f, 134f), new Vector2(190f, 34f), FontStyles.Bold, TextAlignmentOptions.Right);

                // Center Emblem Circle
                var emblem = MakeStyledPanel("Emblem", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(150f, 150f), new Color(rarCol.r, rarCol.g, rarCol.b, 0.25f), rarCol, 3.5f);
                emblem.anchoredPosition = new Vector2(0f, 24f);
                var gTxt = MakeText("Glyph", emblem, itemGlyphs[i], 64, rarCol, Vector2.zero, new Vector2(130f, 110f), FontStyles.Bold);
                AddTextOutline(gTxt, DinoPalette.UiOutlineDark, 2.5f);

                // Item Name
                var nTxt = MakeText("Name", card, DinoSaveSystem.CollectionNames[i], 24, DinoPalette.UiTextLight, new Vector2(0f, -84f), new Vector2(430f, 38f), FontStyles.Bold);
                AddTextOutline(nTxt, DinoPalette.UiOutlineDark, 2f);

                // Bottom Rarity Tag Banner
                var tag = MakeStyledPanel("RarityTag", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(260f, 44f), rarCol, DinoPalette.UiOutlineDark, 2f);
                tag.pivot = new Vector2(0.5f, 0f);
                tag.anchoredPosition = new Vector2(0f, 14f);
                MakeText("TagTxt", tag, rarityLabels[rar], 22, DinoPalette.UiTextDark, Vector2.zero, new Vector2(240f, 36f), FontStyles.Bold);
            }

            // Bottom Footer: VER RECOMPENSAS + Rarity Legend
            var rewBtn = MakeStyledButton("ColRewardsBtn", frame, "VER RECOMPENSAS", DinoPalette.UiWood, DinoPalette.UiAmberBorder, DinoPalette.UiTextLight, Vector2.zero, new Vector2(760f, 84f), 30, () =>
            {
                OpenCollection(false);
                OpenAchievements(true);
            });
            var rwRt = rewBtn.GetComponent<RectTransform>();
            rwRt.anchorMin = new Vector2(0.5f, 0f); rwRt.anchorMax = new Vector2(0.5f, 0f); rwRt.pivot = new Vector2(0.5f, 0f);
            rwRt.anchoredPosition = new Vector2(0f, 70f);

            var leg = MakeText("RarityLegend", frame, "◆ LENDÁRIO     ◆ RARO     ◆ COMUM", 22, DinoPalette.AmberBright, Vector2.zero, new Vector2(820f, 38f), FontStyles.Bold);
            var lgRt = leg.GetComponent<RectTransform>();
            lgRt.anchorMin = new Vector2(0.5f, 0f); lgRt.anchorMax = new Vector2(0.5f, 0f); lgRt.pivot = new Vector2(0.5f, 0f);
            lgRt.anchoredPosition = new Vector2(0f, 20f);

            _collectionModal.SetActive(false);
        }

        private void OpenShop(bool open)
        {
            DinoAudioManager.Instance?.PlayUiClick();
            _shopModal.SetActive(open);
            if (open)
            {
                SelectShopTab(0);
                RefreshShopModal();
            }
        }

        private void SelectShopTab(int tabIdx)
        {
            DinoAudioManager.Instance?.PlayUiClick();
            if (_shopDinosTab != null) _shopDinosTab.SetActive(tabIdx == 0);
            if (_shopPowersTab != null) _shopPowersTab.SetActive(tabIdx == 1);
            if (_shopOffersTab != null) _shopOffersTab.SetActive(tabIdx == 2);
            for (int i = 0; i < 3; i++)
            {
                if (_shopTabBgs[i] != null)
                    _shopTabBgs[i].color = (i == tabIdx) ? DinoPalette.UiCtaAmber : DinoPalette.UiStoneLight;
            }
            RefreshShopModal();
        }

        private void RefreshShopModal()
        {
            if (_shopAmberText != null) _shopAmberText.text = $"◆ {DinoSaveSystem.TotalAmber:N0}";
            if (_shopDnaText != null) _shopDnaText.text = $"DNA {DinoSaveSystem.TotalDna}";

            int sel = _gm != null && _gm.Player != null ? _gm.Player.SelectedDinoIndex : DinoSaveSystem.SelectedDino;
            for (int i = 0; i < DinoPalette.Dinos.Length; i++)
            {
                bool unl = DinoSaveSystem.IsDinoUnlocked(i);
                bool eq = unl && i == sel;
                int avgLv = (DinoSaveSystem.GetUpgradeLevel(i, 0) + DinoSaveSystem.GetUpgradeLevel(i, 1) + DinoSaveSystem.GetUpgradeLevel(i, 2)) / 3;
                if (_shopDinoStars[i] != null)
                    _shopDinoStars[i].text = $"{new string('★', avgLv)}{new string('☆', 5 - avgLv)}  Nv {avgLv}";

                if (_shopDinoActionLabels[i] != null && _shopDinoActionBgs[i] != null)
                {
                    if (eq)
                    {
                        _shopDinoActionLabels[i].text = "✔ EQUIPADO";
                        _shopDinoActionBgs[i].color = DinoPalette.UiCtaAmber;
                    }
                    else if (unl)
                    {
                        _shopDinoActionLabels[i].text = "EQUIPAR";
                        _shopDinoActionBgs[i].color = DinoPalette.UiWood;
                    }
                    else
                    {
                        int cost = DinoSaveSystem.DinoAmberCosts[i];
                        _shopDinoActionLabels[i].text = $"DESBLOQUEAR\n{cost} ◆";
                        _shopDinoActionBgs[i].color = DinoPalette.UiEmerald;
                    }
                }
            }

            string[] statNames = { "FÚRIA", "AGILIDADE", "COLETA" };
            for (int p = 0; p < 3; p++)
            {
                if (_shopPowerLabels[p] == null) continue;
                int lv = DinoSaveSystem.GetUpgradeLevel(sel, p);
                int cost = DinoSaveSystem.GetNextUpgradeCost(sel, p);
                _shopPowerLabels[p].text = lv >= 5 ? $"{statNames[p]}\nMÁXIMO" : $"EVOLUIR Nv{lv}\n({cost} ◆)";
            }

            if (_shopSkinLabel != null)
            {
                int sk = _gm != null && _gm.Player != null ? (int)_gm.Player.SelectedSkin : DinoSaveSystem.SelectedSkin;
                _shopSkinLabel.text = $"SKIN ATUAL: {DinoPalette.SkinNames[Mathf.Clamp(sk, 0, DinoPalette.SkinNames.Length - 1)]} (TOCAR P/ TROCAR)";
            }

            if (_shopOfferBtn != null && _shopOfferBtnLabel != null)
            {
                bool claimed = DinoSaveSystem.IsDailyOfferClaimed;
                _shopOfferBtn.interactable = !claimed;
                _shopOfferBtnLabel.text = claimed ? "OFERTA DE HOJE RESGATADA ✔" : "RESGATAR OFERTA GRÁTIS";
            }
        }

        private void ClaimDailyOffer()
        {
            if (DinoSaveSystem.TryClaimDailyOffer())
            {
                DinoAudioManager.Instance?.PlayEgg();
                ShowToast("OFERTA RESGATADA! +75 ◆ + 1 OVO!");
                RefreshShopModal();
                RefreshTitleStats();
            }
        }

        private void OpenAchievements(bool open)
        {
            DinoAudioManager.Instance?.PlayUiClick();
            _achievementsModal.SetActive(open);
            if (open) RefreshAchievementsModal();
        }

        private void RefreshAchievementsModal()
        {
            int done = DinoSaveSystem.GetCompletedAchievementCount();
            if (_achCountBadge != null) _achCountBadge.text = $"{done} / 4";

            float ratio = DinoSaveSystem.GetOverallAchievementRatio();
            if (_achOverallFill != null) _achOverallFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.04f, ratio), 1f);
            if (_achOverallPctText != null) _achOverallPctText.text = $"{Mathf.RoundToInt(ratio * 100f)}%";

            for (int i = 0; i < 4; i++)
            {
                int cur = Mathf.Min(DinoSaveSystem.GetAchievementProgress(i), DinoSaveSystem.AchievementTargets[i]);
                int tgt = DinoSaveSystem.AchievementTargets[i];
                float r = Mathf.Clamp01((float)cur / tgt);
                bool claimed = DinoSaveSystem.IsAchievementClaimed(i);
                bool ready = !claimed && cur >= tgt;

                if (_achRowFills[i] != null) _achRowFills[i].rectTransform.anchorMax = new Vector2(Mathf.Max(0.04f, r), 1f);
                if (_achRowProgTexts[i] != null) _achRowProgTexts[i].text = $"{cur:N0} / {tgt:N0}";

                if (_achRowClaimBtns[i] != null && _achRowClaimLabels[i] != null)
                {
                    _achRowClaimBtns[i].interactable = ready;
                    var img = _achRowClaimBtns[i].GetComponent<Image>();
                    if (claimed)
                    {
                        _achRowClaimLabels[i].text = "✔\nRESGATADO";
                        if (img != null) img.color = DinoPalette.UiEmerald;
                    }
                    else if (ready)
                    {
                        _achRowClaimLabels[i].text = $"RESGATAR\n+{DinoSaveSystem.AchievementRewards[i]} ◆";
                        if (img != null) img.color = DinoPalette.UiCtaAmber;
                    }
                    else
                    {
                        _achRowClaimLabels[i].text = $"x{DinoSaveSystem.AchievementRewards[i]} ◆\nBLOQUEADO";
                        if (img != null) img.color = DinoPalette.UiCard;
                    }
                }
            }
        }

        private void OpenCollection(bool open)
        {
            DinoAudioManager.Instance?.PlayUiClick();
            _collectionModal.SetActive(open);
            if (open) SelectCollectionFilter(_colFilterIdx);
        }

        private void SelectCollectionFilter(int filterIdx)
        {
            _colFilterIdx = filterIdx;
            DinoAudioManager.Instance?.PlayUiClick();
            for (int f = 0; f < 4; f++)
            {
                if (_colTabBgs[f] != null)
                    _colTabBgs[f].color = (f == filterIdx) ? DinoPalette.UiCtaAmber : DinoPalette.UiStoneLight;
            }
            RefreshCollectionModal();
        }

        private void RefreshCollectionModal()
        {
            if (_colAmberText != null) _colAmberText.text = $"◆ {DinoSaveSystem.TotalAmber:N0}";
            for (int i = 0; i < 6; i++)
            {
                if (_colCardCounts[i] != null)
                    _colCardCounts[i].text = $"{DinoSaveSystem.GetCollectionCount(i)} / {DinoSaveSystem.CollectionTargets[i]}";

                if (_colCards[i] != null)
                {
                    bool show = _colFilterIdx == 0
                        || (_colFilterIdx == 1 && DinoSaveSystem.CollectionCategories[i] == 0)
                        || (_colFilterIdx == 2 && DinoSaveSystem.CollectionCategories[i] == 1)
                        || (_colFilterIdx == 3 && DinoSaveSystem.CollectionRarities[i] >= 1);
                    _colCards[i].SetActive(show);
                }
            }
        }

        private void BuildPauseScreen(RectTransform root)
        {
            _pausePanel = MakeRect("PausePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _pausePanel.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.78f);

            var card = MakeStyledPanel("PauseCard", _pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(840f, 760f), DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 4f);
            var pTitle = MakeText("PauseTitle", card, "PAUSADO", 58, DinoPalette.AmberBright, new Vector2(0f, 296f), new Vector2(740f, 74f), FontStyles.Bold);
            AddTextOutline(pTitle, DinoPalette.UiOutlineDark, 2.5f);

            MakeText("MusicLbl", card, "MÚSICA", 26, DinoPalette.UiTextMuted, new Vector2(-250f, 186f), new Vector2(220f, 40f), FontStyles.Bold, TextAlignmentOptions.Left);
            _musicSlider = MakeSlider("MusicSlider", card, new Vector2(110f, 186f), new Vector2(440f, 40f), DinoSaveSystem.MusicVol, v => DinoAudioManager.Instance?.SetMusicVolume(v));

            MakeText("SfxLbl", card, "EFEITOS", 26, DinoPalette.UiTextMuted, new Vector2(-250f, 108f), new Vector2(220f, 40f), FontStyles.Bold, TextAlignmentOptions.Left);
            _sfxSlider = MakeSlider("SfxSlider", card, new Vector2(110f, 108f), new Vector2(440f, 40f), DinoSaveSystem.SfxVol, v => DinoAudioManager.Instance?.SetSfxVolume(v));

            var toggleBtn = MakeStyledButton("TouchToggle", card, "BOTÕES NA TELA: ON", DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.UiTextLight, new Vector2(0f, 10f), new Vector2(680f, 76f), 24, () =>
            {
                DinoSaveSystem.ShowTouchButtons = !DinoSaveSystem.ShowTouchButtons;
                RefreshTouchToggle();
            });
            _touchToggleLabel = toggleBtn.GetComponentInChildren<TMP_Text>();
            RefreshTouchToggle();

            MakeStyledButton("ResumeBtn", card, "CONTINUAR", DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, DinoPalette.UiTextDark, new Vector2(0f, -102f), new Vector2(680f, 92f), 34, () => _gm.TogglePause());
            MakeStyledButton("RestartBtn", card, "REINICIAR", DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.UiTextLight, new Vector2(0f, -208f), new Vector2(680f, 78f), 28, () => _gm.StartRun(_gm.IsDailyChallengeRun));
            MakeStyledButton("TitleBtn", card, "VOLTAR AO HANGAR", DinoPalette.UiPill, DinoPalette.UiBronzeBorder, DinoPalette.UiTextMuted, new Vector2(0f, -304f), new Vector2(680f, 70f), 24, () => _gm.EnterTitle());
        }

        private void BuildGameOverScreen(RectTransform root)
        {
            _gameOverPanel = MakeRect("GameOverPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _gameOverPanel.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.82f);

            var card = MakeStyledPanel("GameOverCard", _gameOverPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(920f, 940f), DinoPalette.UiStoneDark, DinoPalette.UiBronzeBorder, 4f);

            var recBadge = MakeStyledPanel("NewRecordBadge", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(390f, 50f), DinoPalette.AmberGold, DinoPalette.UiOutlineDark, 2f);
            recBadge.anchoredPosition = new Vector2(0f, 412f);
            MakeText("NewRecTxt", recBadge, "★ NOVO RECORDE! ★", 24, DinoPalette.UiTextDark, Vector2.zero, new Vector2(360f, 40f), FontStyles.Bold);
            _newRecordObj = recBadge.gameObject;

            var goTitle = MakeText("GoTitle", card, "EXTINÇÃO!", 64, DinoPalette.FrenzyFlame, new Vector2(0f, 336f), new Vector2(780f, 78f), FontStyles.Bold);
            AddTextOutline(goTitle, DinoPalette.UiOutlineDark, 3f);
            _goReasonText = MakeText("GoReason", card, "", 24, DinoPalette.UiTextMuted, new Vector2(0f, 272f), new Vector2(820f, 44f), FontStyles.Normal);

            _goScoreText = MakeSummaryBox(card, "PONTUAÇÃO", new Vector2(-204f, 166f), DinoPalette.UiTextLight);
            _goDistText = MakeSummaryBox(card, "DISTÂNCIA", new Vector2(204f, 166f), DinoPalette.UiTextLight);
            _goAmberText = MakeSummaryBox(card, "ÂMBARES", new Vector2(-204f, 34f), DinoPalette.AmberGold);
            _goSmashedText = MakeSummaryBox(card, "ESMAGADOS", new Vector2(204f, 34f), DinoPalette.AccentOrange);

            _goMissionsSummary = MakeText("GoMissions", card, "", 20, DinoPalette.EmeraldRex, new Vector2(0f, -72f), new Vector2(840f, 84f), FontStyles.Bold);

            _goReviveBtn = MakeStyledButton("ReviveBtn", card, "REVIVER (1x)", DinoPalette.ShieldCyan, DinoPalette.UiOutlineDark, DinoPalette.UiTextDark, new Vector2(-204f, -172f), new Vector2(384f, 80f), 25, () => _gm.TryRevive());
            _goDoubleAmberBtn = MakeStyledButton("DoubleBtn", card, "2x ÂMBAR", DinoPalette.UiEmerald, DinoPalette.UiEmeraldBorder, DinoPalette.UiTextLight, new Vector2(204f, -172f), new Vector2(384f, 80f), 25, () => _gm.ClaimDoubleAmber());

            MakeStyledButton("RetryBtn", card, "CORRER DE NOVO", DinoPalette.UiCtaAmber, DinoPalette.UiAmberBorder, DinoPalette.UiTextDark, new Vector2(0f, -284f), new Vector2(792f, 96f), 36, () => _gm.StartRun(_gm.IsDailyChallengeRun));
            MakeStyledButton("GoMenuBtn", card, "VOLTAR AO HANGAR", DinoPalette.UiStoneLight, DinoPalette.UiBronzeBorder, DinoPalette.UiTextLight, new Vector2(0f, -390f), new Vector2(792f, 76f), 26, () => _gm.EnterTitle());
        }

        private TMP_Text MakeSummaryBox(Transform parent, string label, Vector2 pos, Color valColor)
        {
            var box = MakeStyledPanel($"Box_{label}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(384f, 114f), DinoPalette.UiCard, DinoPalette.UiBronzeBorder, 2.5f);
            box.anchoredPosition = pos;
            MakeText("Lbl", box, label, 20, DinoPalette.UiTextMuted, new Vector2(0f, 28f), new Vector2(350f, 28f), FontStyles.Bold);
            var val = MakeText("Val", box, "0", 40, valColor, new Vector2(0f, -18f), new Vector2(350f, 52f), FontStyles.Bold);
            AddTextOutline(val, DinoPalette.UiOutlineDark, 2f);
            return val;
        }

        // =====================================================================
        // 4. STATE & HUD UPDATES
        // =====================================================================
        private void OpenMissions(bool open)
        {
            DinoAudioManager.Instance?.PlayUiClick();
            _missionsModal.SetActive(open);
            if (open) RefreshMissionsModal();
        }

        private void OpenIncubator(bool open)
        {
            DinoAudioManager.Instance?.PlayUiClick();
            _incubatorModal.SetActive(open);
            if (open) RefreshIncubatorModal();
        }

        private void RefreshMissionsModal()
        {
            for (int i = 0; i < 3; i++)
            {
                int prog = Mathf.Min(DinoSaveSystem.GetMissionProgress(i), MissionTargets[i]);
                bool claimed = DinoSaveSystem.IsMissionClaimed(i);
                bool ready = !claimed && prog >= MissionTargets[i];
                _missionRows[i].text = $"{MissionTitles[i]}: {prog}/{MissionTargets[i]}\nRecompensa: +{MissionRewards[i]} ◆ + 1 Fóssil";
                _missionClaimBtns[i].interactable = ready;
                _missionClaimBtns[i].GetComponentInChildren<TMP_Text>().text = claimed ? "CONCLUÍDA" : ready ? "RESGATAR" : "EM PROGRESSO";
            }
        }

        private void RefreshIncubatorModal()
        {
            int eggs = DinoSaveSystem.EggsInIncubator;
            _incubatorStatusText.text = eggs > 0
                ? $"Você tem {eggs} Ovo(s) Pré-Histórico(s)!\nChoque para ganhar DNA (Ankylo / Ptera) e Âmbar extra."
                : "Nenhum ovo na incubadora.\nSuba nas Pontes de Cipó ou vença chefes para encontrar Ovos Raros!";
        }

        public void ShowToast(string msg)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastText.gameObject.SetActive(true);
            _toastTimer = 2.4f;
        }

        public void ShowTitle()
        {
            TriggerFadeFlash();
            _titlePanel.SetActive(true);
            _hudPanel.SetActive(false);
            _pausePanel.SetActive(false);
            _gameOverPanel.SetActive(false);
            _missionsModal.SetActive(false);
            _incubatorModal.SetActive(false);
            if (_shopModal != null) _shopModal.SetActive(false);
            if (_achievementsModal != null) _achievementsModal.SetActive(false);
            if (_collectionModal != null) _collectionModal.SetActive(false);
            RefreshTitleStats();
        }

        public void ShowPlaying()
        {
            TriggerFadeFlash();
            _titlePanel.SetActive(false);
            _hudPanel.SetActive(true);
            _pausePanel.SetActive(false);
            _gameOverPanel.SetActive(false);
            if (_touchBar != null) _touchBar.SetActive(DinoSaveSystem.ShowTouchButtons);
            UpdateMuteLabel();
            UpdateHud();
        }

        public void ShowPaused()
        {
            _pausePanel.SetActive(true);
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(DinoSaveSystem.MusicVol);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(DinoSaveSystem.SfxVol);
        }

        public void ShowGameOver()
        {
            TriggerFadeFlash();
            _hudPanel.SetActive(false);
            _pausePanel.SetActive(false);
            _gameOverPanel.SetActive(true);

            _newRecordObj.SetActive(_gm.LastRunWasRecord);
            _goReasonText.text = _gm.LastGameOverReason;
            _goScoreText.text = Mathf.FloorToInt(_gm.Score).ToString("N0");
            _goDistText.text = $"{Mathf.FloorToInt(_gm.Distance)} m";
            _goAmberText.text = $"◆ {_gm.RunAmber}";
            _goSmashedText.text = _gm.SmashedCount.ToString();

            _goMissionsSummary.text =
                $"MISSÕES: Distância {Mathf.Min(DinoSaveSystem.GetMissionProgress(0), 500)}/500m  •  " +
                $"Âmbar {Mathf.Min(DinoSaveSystem.GetMissionProgress(1), 40)}/40  •  " +
                $"Smash {Mathf.Min(DinoSaveSystem.GetMissionProgress(2), 5)}/5";

            _goReviveBtn.interactable = !_gm.ReviveUsedThisRun;
            _goDoubleAmberBtn.interactable = !_gm.DoubleAmberClaimed && _gm.RunAmber > 0;
        }

        public void RefreshTitleStats()
        {
            if (_menuBestText != null) _menuBestText.text = $"★ RECORDE: {DinoSaveSystem.BestScore:N0}";
            if (_menuAmberText != null) _menuAmberText.text = $"◆ {DinoSaveSystem.TotalAmber:N0} ÂMBAR";
            if (_menuDnaText != null) _menuDnaText.text = $"DNA: {DinoSaveSystem.TotalDna}  •  FÓSSEIS: {DinoSaveSystem.TotalFossils}  •  DIÁRIO: {DinoSaveSystem.DailyBestScore:N0}";
            if (_menuEggsBadge != null) _menuEggsBadge.text = $"INCUBADORA ({DinoSaveSystem.EggsInIncubator})";

            int sel = _gm != null && _gm.Player != null ? _gm.Player.SelectedDinoIndex : DinoSaveSystem.SelectedDino;
            for (int i = 0; i < _dinoCardBgs.Length; i++)
            {
                bool isSel = i == sel;
                if (_dinoCardBgs[i] != null)
                    _dinoCardBgs[i].color = isSel ? DinoPalette.UiCardSelected : DinoPalette.UiCard;
                if (_dinoCardBorders[i] != null)
                    _dinoCardBorders[i].effectColor = isSel ? DinoPalette.UiAmberBorder : DinoPalette.UiBronzeBorder;
                if (_dinoCostLabels[i] != null)
                {
                    bool unl = DinoSaveSystem.IsDinoUnlocked(i);
                    _dinoCostLabels[i].text = isSel && unl ? "SELECIONADO"
                        : unl ? "LIVRE"
                        : DinoSaveSystem.DinoDnaCosts[i] > 0 ? $"{DinoSaveSystem.DinoAmberCosts[i]} ◆\n{DinoSaveSystem.DinoDnaCosts[i]} DNA"
                        : $"{DinoSaveSystem.DinoAmberCosts[i]} ◆";
                    _dinoCostLabels[i].color = isSel && unl ? DinoPalette.AmberBright : unl ? DinoPalette.EmeraldRex : DinoPalette.AmberGold;
                }
            }

            string[] statNames = { "FÚRIA", "AGILIDADE", "COLETA" };
            for (int s = 0; s < 3; s++)
            {
                if (_upgradeLabels[s] == null) continue;
                int lv = DinoSaveSystem.GetUpgradeLevel(sel, s);
                int cost = DinoSaveSystem.GetNextUpgradeCost(sel, s);
                _upgradeLabels[s].text = lv >= 5 ? $"{statNames[s]} MÁX" : $"{statNames[s]} Nv{lv} ({cost} ◆)";
            }

            if (_skinBtnLabel != null)
            {
                int sk = _gm != null && _gm.Player != null ? (int)_gm.Player.SelectedSkin : DinoSaveSystem.SelectedSkin;
                _skinBtnLabel.text = $"SKIN: {DinoPalette.SkinNames[Mathf.Clamp(sk, 0, DinoPalette.SkinNames.Length - 1)]}";
            }

            if (_playBtnLabel != null)
            {
                bool unl = DinoSaveSystem.IsDinoUnlocked(sel);
                _playBtnLabel.text = unl ? "CORRER AGORA" : $"DESBLOQUEAR ({DinoSaveSystem.DinoAmberCosts[sel]} ◆)";
            }
        }

        private void RefreshTouchToggle()
        {
            bool on = DinoSaveSystem.ShowTouchButtons;
            if (_touchToggleLabel != null) _touchToggleLabel.text = on ? "BOTÕES NA TELA: ATIVADOS" : "BOTÕES NA TELA: GESTOS LIVRES";
            if (_touchBar != null) _touchBar.SetActive(on);
        }

        private void UpdateMuteLabel()
        {
            if (_muteBtnLabel != null)
                _muteBtnLabel.text = (DinoAudioManager.Instance != null && DinoAudioManager.Instance.IsMuted) ? "MUDO" : "SOM";
        }

        public void UpdateHud()
        {
            if (_gm == null || _gm.Player == null) return;
            _hudScoreText.text = Mathf.FloorToInt(_gm.Score).ToString("N0");
            _hudDistText.text = $"{Mathf.FloorToInt(_gm.Distance)} m";
            _hudAmberText.text = $"◆ {_gm.RunAmber}";

            bool showCombo = _gm.Combo >= 2;
            _hudComboObj.SetActive(showCombo);
            if (showCombo) _hudComboText.text = $"COMBO x{_gm.Combo}";

            int bIdx = _gm.World != null ? _gm.World.CurrentBiomeIndex : 0;
            if (_gm.World != null && _gm.World.IsBossChaseActive)
            {
                _hudBiomeText.text = _gm.World.ActiveBoss == BossKind.Quetzalcoatlus ? "⚠ QUETZALCOATLUS!"
                    : _gm.World.ActiveBoss == BossKind.ColossoEruption ? "⚠ ERUPÇÃO DO COLOSSO!"
                    : "⚠ APEX ALPHA!";
            }
            else if (_gm.World != null && _gm.World.CurrentWave == PacingWave.Respite)
            {
                _hudBiomeText.text = $"{DinoPalette.Biomes[bIdx].Name} • ÂMBAR!";
            }
            else if (_gm.World != null && _gm.World.ActiveClimate != ClimateEvent.None)
            {
                string clim = _gm.World.ActiveClimate == ClimateEvent.StormWind ? "VENTO FORTE"
                    : _gm.World.ActiveClimate == ClimateEvent.AshRain ? "CHUVA DE CINZAS"
                    : "TREMOR SÍSMICO";
                _hudBiomeText.text = $"{DinoPalette.Biomes[bIdx].Name} • {clim}";
            }
            else
            {
                _hudBiomeText.text = DinoPalette.Biomes[bIdx].Name;
            }

            // Fiery Meteor Progress Bar (cycles every 400m per biome wave or pulses full during Boss Chase)
            if (_meteorProgressFill != null)
            {
                float progress = (_gm.World != null && _gm.World.IsBossChaseActive)
                    ? 1f
                    : Mathf.Clamp01((_gm.Distance % 400f) / 400f);
                _meteorProgressFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.06f, progress), 1f);
                _meteorProgressFill.color = (_gm.World != null && _gm.World.IsBossChaseActive)
                    ? DinoPalette.UiCtaAmberGlow
                    : Color.Lerp(DinoPalette.FrenzyFlame, DinoPalette.UiCtaAmber, progress);
            }

            string pu = "";
            if (_gm.Player.IsGliding) pu += "[PLANANDO] ";
            if (_gm.Player.HasShield) pu += "[ESCUDO] ";
            if (_gm.Player.MagnetTimer > 0f) pu += $"[ÍMÃ {Mathf.CeilToInt(_gm.Player.MagnetTimer)}s] ";
            if (_gm.Player.FrenzyTimer > 0f) pu += $"[FRENESI {Mathf.CeilToInt(_gm.Player.FrenzyTimer)}s]";
            _hudPowerupsText.text = pu;

            float f01 = Mathf.Clamp01(_gm.Player.Fury / 100f);
            _furyFillImg.GetComponent<RectTransform>().anchorMax = new Vector2(f01, 1f);
            bool ready = _gm.Player.IsDashReady;
            bool active = _gm.Player.DashTimer > 0f;
            _dashBtn.interactable = ready;
            _furyFillImg.color = (ready || active) ? DinoPalette.UiCtaAmberGlow : DinoPalette.UiCtaAmber;
            _furyLabelText.color = (ready || active) ? DinoPalette.UiTextDark : DinoPalette.UiTextLight;
            _furyLabelText.text = active ? "FÚRIA ATIVA!"
                : ready ? "⚡ FÚRIA!" : $"FÚRIA {Mathf.FloorToInt(_gm.Player.Fury)}%";
        }

        /// <summary>
        /// Spawns floating callouts strictly OFF-CENTER (alternating upper-right / upper-left safe zone)
        /// with max 2 stacked popups so they NEVER cover the dinosaur! (THEME_GUIDE.md P0)
        /// </summary>
        public void SpawnFloatingCallout(Vector3 worldPos, string text, Color color)
        {
            if (_floaterContainer == null) return;

            while (_floaters.Count >= 2)
            {
                if (_floaters[0].Label != null) Destroy(_floaters[0].Label.gameObject);
                _floaters.RemoveAt(0);
            }

            bool rightSide = (_calloutSideToggle++ % 2) == 0;
            float xOffset = rightSide ? 265f : -265f;
            float yOffset = 250f + (_floaters.Count * 78f);

            var lbl = MakeText("Callout", _floaterContainer, text, 32, color, new Vector2(xOffset, yOffset), new Vector2(460f, 56f), FontStyles.Bold);
            AddTextOutline(lbl, DinoPalette.UiOutlineDark, 2.8f);
            lbl.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rightSide ? -6f : 6f);
            lbl.rectTransform.localScale = Vector3.one * 0.55f;

            _floaters.Add(new FloatingItem
            {
                Label = lbl,
                StartPos = new Vector2(xOffset, yOffset),
                Life = 1.05f,
                MaxLife = 1.05f
            });
        }

        private void TriggerFadeFlash() { _fadeAlpha = 0.50f; _fadeTarget = 0f; }

        private void Update()
        {
            ApplySafeArea(false);

            float udt = Time.unscaledDeltaTime;

            if (_fadeOverlay != null && Mathf.Abs(_fadeAlpha - _fadeTarget) > 0.005f)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, _fadeTarget, udt * 2.2f);
                _fadeOverlay.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, _fadeAlpha);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= udt;
                if (_toastTimer <= 0f && _toastText != null) _toastText.gameObject.SetActive(false);
            }

            if (_shopModal != null && _shopModal.activeSelf && _shopOfferTimerText != null)
            {
                var now = System.DateTime.Now;
                var rem = now.Date.AddDays(1) - now;
                _shopOfferTimerText.text = $"TERMINA EM {rem.Hours:00}:{rem.Minutes:00}:{rem.Seconds:00}";
            }

            // Subtle tactile pulse on FÚRIA! CTA when 100% ready
            if (_dashBtn != null && _gm != null && _gm.Player != null && _gm.Player.IsDashReady && _hudPanel != null && _hudPanel.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 7.5f) * 0.035f;
                _dashBtn.transform.localScale = new Vector3(pulse, pulse, 1f);
            }
            else if (_dashBtn != null)
            {
                _dashBtn.transform.localScale = Vector3.one;
            }

            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                f.Life -= udt;
                if (f.Life <= 0f || f.Label == null)
                {
                    if (f.Label != null) Destroy(f.Label.gameObject);
                    _floaters.RemoveAt(i);
                    continue;
                }

                float elapsed = f.MaxLife - f.Life;
                float norm = Mathf.Clamp01(elapsed / f.MaxLife);
                float scale = elapsed < 0.12f
                    ? Mathf.Lerp(0.55f, 1.16f, elapsed / 0.12f)
                    : elapsed < 0.22f
                        ? Mathf.Lerp(1.16f, 1.0f, (elapsed - 0.12f) / 0.10f)
                        : 1.0f;
                f.Label.rectTransform.localScale = Vector3.one * scale;
                f.Label.rectTransform.anchoredPosition = f.StartPos + new Vector2(0f, norm * 78f);

                Color c = f.Label.color;
                c.a = f.Life < 0.35f ? Mathf.Clamp01(f.Life / 0.35f) : 1f;
                f.Label.color = c;
            }
        }

        // =====================================================================
        // 5. UI BUILDER HELPERS (PREHISTORIC BEVEL & OUTLINE STYLE)
        // =====================================================================
        private static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        private RectTransform MakePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return rt;
        }

        private RectTransform MakeStyledPanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color bgColor, Color borderColor, float borderThickness = 3f)
        {
            var rt = MakePanel(name, parent, anchorMin, anchorMax, size, bgColor);
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(borderThickness, -borderThickness);
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(DinoPalette.UiOutlineDark.r, DinoPalette.UiOutlineDark.g, DinoPalette.UiOutlineDark.b, 0.72f);
            shadow.effectDistance = new Vector2(0f, -5f);
            return rt;
        }

        private TMP_Text MakeText(string name, Transform parent, string content, float fontSize, Color color, Vector2 pos, Vector2 size, FontStyles style, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.enableAutoSizing = false;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void AddTextOutline(TMP_Text txt, Color outlineColor, float dist)
        {
            if (txt == null || txt.font == null || txt.fontSharedMaterial == null) return;
            if (!txt.fontSharedMaterial.HasProperty("_OutlineWidth")) return;
            var mat = txt.fontMaterial;
            if (mat == null) return;
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat("_OutlineWidth", Mathf.Clamp(dist * 0.09f, 0.14f, 0.30f));
            mat.SetColor("_OutlineColor", outlineColor);
            if (mat.HasProperty("_UnderlayColor"))
            {
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor("_UnderlayColor", new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.78f));
                mat.SetFloat("_UnderlayOffsetX", 0f);
                mat.SetFloat("_UnderlayOffsetY", -0.65f);
                mat.SetFloat("_UnderlaySoftness", 0.25f);
            }
        }

        private Button MakeStyledButton(string name, Transform parent, string label, Color bgColor, Color borderColor, Color txtColor, Vector2 pos, Vector2 size, float fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var rt = MakeStyledPanel(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, bgColor, borderColor, 3f);
            rt.anchoredPosition = pos;
            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.85f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);
            MakeText("Label", rt, label, fontSize, txtColor, Vector2.zero, size - new Vector2(14f, 6f), FontStyles.Bold);
            return btn;
        }

        private Slider MakeSlider(string name, Transform parent, Vector2 pos, Vector2 size, float initialVal, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var rt = MakeStyledPanel(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, DinoPalette.UiDeepNight, DinoPalette.UiBronzeBorder, 2f);
            rt.anchoredPosition = pos;
            var slider = rt.gameObject.AddComponent<Slider>();
            var fillArea = MakeRect("FillArea", rt, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            var fill = MakeRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.sprite = _roundedSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = DinoPalette.UiCtaAmber;
            slider.fillRect = fill;
            var handleArea = MakeRect("HandleArea", rt, Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));
            var handle = MakeStyledPanel("Handle", handleArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(34f, 46f), DinoPalette.AmberBright, DinoPalette.UiOutlineDark, 2f);
            slider.handleRect = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initialVal;
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private static void AddPointerDownUp(GameObject go, System.Action onDown, System.Action onUp)
        {
            var trig = go.AddComponent<EventTrigger>();
            if (onDown != null)
            {
                var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                entry.callback.AddListener(_ => onDown());
                trig.triggers.Add(entry);
            }
            if (onUp != null)
            {
                var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                entry.callback.AddListener(_ => onUp());
                trig.triggers.Add(entry);
            }
        }
    }
}
