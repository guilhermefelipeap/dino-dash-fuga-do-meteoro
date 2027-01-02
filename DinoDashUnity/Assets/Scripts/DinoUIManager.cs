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

        // Nano Banana 3 Artwork Sprites (loaded from Resources/UI/*.png)
        private Sprite _sprStonePlaque;
        private Sprite _sprGoldCta;
        private Sprite _sprJumpWood;
        private Sprite _sprSlideStone;
        private Sprite _sprPauseStone;
        private Sprite _sprWoodCard;
        private Sprite _sprFrameLegendary;
        private Sprite _sprFrameRare;
        private Sprite _sprFrameCommon;
        private Sprite _sprIconCoin;
        private Sprite _sprIconAmber;
        private Sprite _sprIconEgg;
        private Sprite _sprIconMeteor;
        private Sprite _sprIconLeaf;
        private Sprite _sprIconMagnet;
        private Sprite _sprIconTrophy;
        private readonly Sprite[] _sprDinoPortraits = new Sprite[5];
        private readonly Sprite[] _sprDinoPlates = new Sprite[5];

        // Exact UI Sprites extracted directly from User's Approved Reference Images
        private Sprite _sprBtnBackWood;
        private Sprite _sprHeaderLoja;
        private Sprite _sprHeaderConquistas;
        private Sprite _sprHeaderColecao;
        private Sprite _sprBtnOfertaDia;
        private Sprite _sprBtnResgatarTudo;
        private readonly Sprite[] _sprAchMedals = new Sprite[4];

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
        private RectTransform _shopScrollContent;
        private GameObject _shopPowersTab;
        private GameObject _shopOffersTab;
        private readonly Image[] _shopTabBgs = new Image[3];
        private readonly TMP_Text[] _shopDinoActionLabels = new TMP_Text[5];
        private readonly Image[] _shopDinoActionBgs = new Image[5];
        private readonly TMP_Text[] _shopDinoPrices = new TMP_Text[5];
        private readonly Button[] _shopDinoButtons = new Button[5];
        private readonly Button[] _shopPowerButtons = new Button[3];
        private int _offerDay;
        private int _offerSecond = -1;
        private readonly TMP_Text[] _shopDinoStars = new TMP_Text[5];
        private readonly TMP_Text[] _shopPowerLabels = new TMP_Text[3];
        private TMP_Text _shopSkinLabel;
        private TMP_Text _shopOfferTimerText;
        private Button _shopOfferBtn;
        private TMP_Text _shopOfferBtnLabel;

        // Achievements (02 - CONQUISTAS) refs
        private TMP_Text _achCountBadge;
        private Button _achClaimAll;
        private Image _achOverallFill;
        private TMP_Text _achOverallPctText;
        private readonly Image[] _achRowFills = new Image[4];
        private readonly TMP_Text[] _achRowProgTexts = new TMP_Text[4];
        private readonly Button[] _achRowClaimBtns = new Button[4];
        private readonly TMP_Text[] _achRowClaimLabels = new TMP_Text[4];

        // Collection (03 - COLEÇÃO) refs
        private TMP_Text _colAmberText;
        private TMP_Text _colDnaText;
        private GameObject _colRewardsPanel;
        private GameObject _colGrid;
        private GameObject _colTabs;
        private Button _colRewardsButton;
        private TMP_Text _colRewardsButtonLabel;
        private readonly TMP_Text[] _colRewardLabels = new TMP_Text[6];
        private readonly Button[] _colRewardButtons = new Button[6];
        private readonly Image[] _colProgressFills = new Image[6];
        private readonly RectTransform[] _hubFrames = new RectTransform[3];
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
            LoadUiAssets();
            BuildUiHierarchy();
            RefreshTitleStats();
        }

        private static Sprite LoadUiSprite(string name, Vector4 border = default)
        {
            var tex = Resources.Load<Texture2D>($"UI/{name}");
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            }
            return Resources.Load<Sprite>($"UI/{name}");
        }

        private void LoadUiAssets()
        {
            _sprStonePlaque = LoadUiSprite("panel_stone_plaque", new Vector4(68f, 44f, 68f, 44f));
            _sprGoldCta = LoadUiSprite("btn_gold_cta", new Vector4(64f, 40f, 64f, 40f));
            _sprJumpWood = LoadUiSprite("btn_jump_wood");
            _sprSlideStone = LoadUiSprite("btn_slide_stone");
            _sprPauseStone = LoadUiSprite("btn_pause_stone");
            _sprWoodCard = LoadUiSprite("panel_wood_card", new Vector4(60f, 54f, 60f, 54f));
            _sprFrameLegendary = LoadUiSprite("frame_legendary", new Vector4(64f, 64f, 64f, 64f));
            _sprFrameRare = LoadUiSprite("frame_rare", new Vector4(64f, 64f, 64f, 64f));
            _sprFrameCommon = LoadUiSprite("frame_common", new Vector4(64f, 64f, 64f, 64f));

            _sprIconCoin = LoadUiSprite("icon_coin");
            _sprIconAmber = LoadUiSprite("icon_amber");
            _sprIconEgg = LoadUiSprite("icon_egg");
            _sprIconMeteor = LoadUiSprite("icon_meteor");
            _sprIconLeaf = LoadUiSprite("icon_leaf");
            _sprIconMagnet = LoadUiSprite("icon_magnet");
            _sprIconTrophy = LoadUiSprite("icon_trophy");

            // Order matches DinoId: 0=Rex, 1=Veloci, 2=Trike, 3=Ankylo, 4=Ptero
            _sprDinoPortraits[0] = LoadUiSprite("portrait_rex");
            _sprDinoPortraits[1] = LoadUiSprite("portrait_veloci");
            _sprDinoPortraits[2] = LoadUiSprite("portrait_trike");
            _sprDinoPortraits[3] = LoadUiSprite("portrait_ankylo");
            _sprDinoPortraits[4] = LoadUiSprite("portrait_ptero");

            _sprDinoPlates[0] = LoadUiSprite("plate_rex");
            _sprDinoPlates[1] = LoadUiSprite("plate_veloci");
            _sprDinoPlates[2] = LoadUiSprite("plate_trike");
            _sprDinoPlates[3] = LoadUiSprite("plate_ankylo");
            _sprDinoPlates[4] = LoadUiSprite("plate_ptero");

            // Exact assets extracted from user's approved 3-screen reference
            _sprBtnBackWood = LoadUiSprite("btn_back_wood");
            _sprHeaderLoja = LoadUiSprite("header_loja");
            _sprHeaderConquistas = LoadUiSprite("header_conquistas");
            _sprHeaderColecao = LoadUiSprite("header_colecao");
            _sprBtnOfertaDia = LoadUiSprite("btn_oferta_dia");
            _sprBtnResgatarTudo = LoadUiSprite("btn_resgatar_tudo");

            _sprAchMedals[0] = LoadUiSprite("medal_dino");
            _sprAchMedals[1] = LoadUiSprite("medal_dino");
            _sprAchMedals[2] = LoadUiSprite("medal_combo");
            _sprAchMedals[3] = LoadUiSprite("medal_volcano");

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
            FitHubFrames(Screen.safeArea);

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
            FitHubFrames(sa);
        }

        private RectTransform MakeHubFrame(string name, Transform parent, int index)
        {
            var frame = MakeStyledPanel(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(1040f, 1880f), new Color(0.17f, 0.10f, 0.08f, 0.60f), DinoPalette.UiBronzeBorder, 4f);
            _hubFrames[index] = frame;
            return frame;
        }

        private void FitHubFrames(Rect safeArea)
        {
            if (Screen.width <= 0 || Screen.height <= 0 || safeArea.width <= 0 || safeArea.height <= 0) return;
            // CanvasScaler MatchWidthOrHeight = 0.5 uses the geometric mean.
            // Keep the original gameplay/HUD scaling; only fit the three fixed-ratio hub panels.
            float canvasScale = Mathf.Sqrt(Screen.width / 1080f * Screen.height / 1920f);
            float scale = Mathf.Min(safeArea.width / (1080f * canvasScale), safeArea.height / (1920f * canvasScale));
            foreach (var frame in _hubFrames)
                if (frame != null) frame.localScale = Vector3.one * scale;
        }

        // =====================================================================
        // 1. TITLE / HANGAR SCREEN (ANDROID 9:16 PORTRAIT)
        // =====================================================================
        private void BuildTitleScreen(RectTransform root)
        {
            _titlePanel = MakeRect("TitlePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            // --- TOP CURRENCY BAR (Record + Amber with Nano Banana 3 Stone Plaques & Icons) ---
            var topBar = MakeRect("TopCurrencyBar", _titlePanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -124f), new Vector2(-24f, -16f));

            var recPill = MakeSpritePanel("RecordPill", topBar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(430f, 92f), _sprStonePlaque, DinoPalette.UiStoneDark, true);
            recPill.pivot = new Vector2(0f, 0.5f);
            recPill.anchoredPosition = new Vector2(0f, 0f);
            MakeIcon("RecIcon", recPill, _sprIconTrophy, new Vector2(-150f, 2f), new Vector2(64f, 64f));
            _menuBestText = MakeText("BestScore", recPill, "0", 30, DinoPalette.UiTextLight, new Vector2(34f, 0f), new Vector2(290f, 56f), FontStyles.Bold, TextAlignmentOptions.Left);
            AddTextOutline(_menuBestText, DinoPalette.UiOutlineDark, 2.2f);

            var ambPill = MakeSpritePanel("AmberPill", topBar, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(430f, 92f), _sprStonePlaque, DinoPalette.UiStoneDark, true);
            ambPill.pivot = new Vector2(1f, 0.5f);
            ambPill.anchoredPosition = new Vector2(0f, 0f);
            MakeIcon("AmbIcon", ambPill, _sprIconAmber, new Vector2(-150f, 2f), new Vector2(64f, 64f));
            _menuAmberText = MakeText("TotalAmber", ambPill, "150", 30, DinoPalette.AmberGold, new Vector2(34f, 0f), new Vector2(290f, 56f), FontStyles.Bold, TextAlignmentOptions.Left);
            AddTextOutline(_menuAmberText, DinoPalette.UiOutlineDark, 2.2f);

            // --- HERO TITLE LOGO (Upper Third, leaves center 3D T-Rex completely clear) ---
            var logoBox = MakeRect("HeroLogo", _titlePanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-460f, -330f), new Vector2(460f, -130f));
            var titleTxt = MakeText("GameTitle", logoBox, "DINO DASH", 94, DinoPalette.UiCtaAmberGlow, new Vector2(0f, 30f), new Vector2(880f, 108f), FontStyles.Bold);
            AddTextOutline(titleTxt, DinoPalette.UiOutlineDark, 4f);

            var ribbon = MakeStyledPanel("SubtitleRibbon", logoBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(540f, 52f), DinoPalette.UiBannerRed, DinoPalette.UiBronzeBorder, 2.5f);
            ribbon.anchoredPosition = new Vector2(0f, -46f);
            var subTxt = MakeText("Subtitle", ribbon, "FUGA DO METEORO", 26, DinoPalette.UiTextLight, Vector2.zero, new Vector2(510f, 42f), FontStyles.Bold);
            AddTextOutline(subTxt, DinoPalette.UiOutlineDark, 2f);

            _menuDnaText = MakeText("TotalDna", logoBox, "DNA: 0  •  FÓSSEIS: 0", 20, DinoPalette.ShieldCyan, new Vector2(0f, -94f), new Vector2(640f, 34f), FontStyles.Bold);
            AddTextOutline(_menuDnaText, DinoPalette.UiOutlineDark, 1.5f);

            // --- NAVIGATION BAR ABOVE DOCK (01 LOJA | 02 CONQUISTAS | 03 COLEÇÃO) ---
            var navRow = MakeRect("HubNavRow", _titlePanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-506f, 610f), new Vector2(506f, 692f));
            var shopNav = MakeSpriteButton("BtnOpenShop", navRow, "LOJA", _sprGoldCta, DinoPalette.UiCtaAmber, DinoPalette.UiTextLight, new Vector2(-336f, 0f), new Vector2(322f, 78f), 26, () => OpenShop(true));
            MakeIcon("ShopIco", shopNav.transform, _sprIconCoin, new Vector2(-110f, 0f), new Vector2(46f, 46f));
            var achNav = MakeSpriteButton("BtnOpenAch", navRow, "CONQUISTAS", _sprWoodCard, DinoPalette.UiWoodDark, DinoPalette.AmberBright, new Vector2(0f, 0f), new Vector2(322f, 78f), 22, () => OpenAchievements(true));
            MakeIcon("AchIco", achNav.transform, _sprIconTrophy, new Vector2(-120f, 0f), new Vector2(44f, 44f));
            var colNav = MakeSpriteButton("BtnOpenCol", navRow, "COLEÇÃO", _sprWoodCard, DinoPalette.UiWoodDark, DinoPalette.AmberBright, new Vector2(336f, 0f), new Vector2(322f, 78f), 24, () => OpenCollection(true));
            MakeIcon("ColIco", colNav.transform, _sprIconEgg, new Vector2(-114f, 0f), new Vector2(44f, 44f));

            // --- BOTTOM SHEET HANGAR DOCK (Carved Dark Wood Panel) ---
            var dock = MakeSpritePanel("BottomHangarDock", _titlePanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1024f, 586f), _sprWoodCard, DinoPalette.UiWoodDark, true);
            dock.pivot = new Vector2(0.5f, 0f);
            dock.anchoredPosition = new Vector2(0f, 16f);

            // Metagame Quick Strip (Missões | Incubadora | Desafio Diário)
            var metaRow = MakeRect("MetaRow", dock, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-470f, -94f), new Vector2(470f, -26f));
            MakeSpriteButton("BtnMissions", metaRow, "MISSÕES", _sprWoodCard, DinoPalette.UiStoneLight, DinoPalette.AmberBright, new Vector2(-316f, 0f), new Vector2(298f, 64f), 21, () => OpenMissions(true));
            var incBtn = MakeSpriteButton("BtnIncubator", metaRow, "INCUBADORA (1)", _sprWoodCard, DinoPalette.UiStoneLight, DinoPalette.EmeraldRex, new Vector2(0f, 0f), new Vector2(298f, 64f), 19, () => OpenIncubator(true));
            _menuEggsBadge = incBtn.GetComponentInChildren<TMP_Text>();
            MakeSpriteButton("BtnDaily", metaRow, "DESAFIO DIÁRIO", _sprGoldCta, DinoPalette.AccentOrange, DinoPalette.UiTextLight, new Vector2(316f, 0f), new Vector2(298f, 64f), 20, () => _gm.StartRun(true));

            // 5 Dino Character Portrait Cards Row (Real Dino Art + Rarity Frames!)
            for (int i = 0; i < DinoPalette.Dinos.Length; i++)
            {
                int idx = i;
                var spec = DinoPalette.Dinos[i];
                float xPos = (i - 2) * 188f;
                var cardRt = MakeSpritePanel($"DinoCard_{spec.Name}", dock, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(178f, 178f), _sprFrameRare, DinoPalette.UiCard, true);
                cardRt.pivot = new Vector2(0.5f, 1f);
                cardRt.anchoredPosition = new Vector2(xPos, -102f);
                _dinoCardBgs[i] = cardRt.GetComponent<Image>();

                // Official Dino Portrait + Official Name Plate inside the frame
                MakeIcon("Portrait", cardRt, _sprDinoPortraits[i], new Vector2(0f, 16f), new Vector2(126f, 126f));
                MakeIcon("NamePlate", cardRt, _sprDinoPlates[i], new Vector2(0f, -48f), new Vector2(148f, 52f));

                var btn = cardRt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => _gm.SelectDino(idx));

                _dinoCostLabels[i] = MakeText("Cost", cardRt, "LIVRE", 13, DinoPalette.AmberGold, new Vector2(0f, -76f), new Vector2(162f, 22f), FontStyles.Bold);
                AddTextOutline(_dinoCostLabels[i], DinoPalette.UiOutlineDark, 1.5f);
            }

            // Upgrades Row (Fúria | Agilidade | Coleta)
            string[] statNames = { "FÚRIA", "AGILIDADE", "COLETA" };
            for (int s = 0; s < 3; s++)
            {
                int statIdx = s;
                float xPos = (s - 1) * 314f;
                var uBtn = MakeStyledButton($"Upg_{s}", dock, $"{statNames[s]} Nv1 (80 ◆)", DinoPalette.UiEmerald, DinoPalette.UiEmeraldBorder, DinoPalette.UiTextLight, new Vector2(xPos, -24f), new Vector2(298f, 64f), 19, () => _gm.TryUpgradeSelectedDino(statIdx));
                _upgradeLabels[s] = uBtn.GetComponentInChildren<TMP_Text>();
                AddTextOutline(_upgradeLabels[s], DinoPalette.UiOutlineDark, 1.5f);
            }

            // Skin Selector Button
            var skinBtn = MakeSpriteButton("SkinBtn", dock, "SKIN: CLÁSSICO", _sprWoodCard, DinoPalette.UiStoneLight, DinoPalette.AmberBright, new Vector2(0f, -96f), new Vector2(920f, 58f), 21, () => _gm.CycleSkin());
            _skinBtnLabel = skinBtn.GetComponentInChildren<TMP_Text>();

            // Massive Glossy Amber-Gold Primary Play CTA (Nano Banana 3 Gold Button!)
            var playBtn = MakeSpriteButton("PlayBtn", dock, "CORRER AGORA", _sprGoldCta, DinoPalette.UiCtaAmber, DinoPalette.UiTextLight, new Vector2(0f, -196f), new Vector2(920f, 118f), 44, () =>
            {
                if (DinoSaveSystem.IsDinoUnlocked(_gm.Player.SelectedDinoIndex)) _gm.StartRun(false);
                else _gm.TryUnlockSelectedDino();
            });
            _playBtnLabel = playBtn.GetComponentInChildren<TMP_Text>();
            AddTextOutline(_playBtnLabel, DinoPalette.UiOutlineDark, 3f);

            MakeText("ControlsHint", dock, "SWIPE ←/→ PISTAS  •  ↑ PULAR  •  ↓ DESLIZAR  •  BOTÃO FÚRIA", 16, DinoPalette.UiTextMuted, new Vector2(0f, -266f), new Vector2(920f, 26f), FontStyles.Bold);
        }

        // =====================================================================
        // 2. IN-GAME HUD (ANDROID 9:16 PORTRAIT — ONE-HAND ERGONOMICS)
        // =====================================================================
        private void BuildHudScreen(RectTransform root)
        {
            _hudPanel = MakeRect("HudPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            // --- TOP-LEFT: Volcanic Stone Distance/Score, Amber Gem & Emerald Combo (Nano Banana 3 Sprites) ---
            var scorePill = MakeSpritePanel("ScorePill", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(292f, 104f), _sprStonePlaque, DinoPalette.UiStoneDark, true);
            scorePill.pivot = new Vector2(0f, 1f);
            scorePill.anchoredPosition = new Vector2(18f, -16f);
            MakeIcon("ScoreIco", scorePill, _sprIconCoin, new Vector2(-96f, 0f), new Vector2(58f, 58f));
            _hudScoreText = MakeText("ScoreVal", scorePill, "0", 34, DinoPalette.UiTextLight, new Vector2(36f, 16f), new Vector2(188f, 40f), FontStyles.Bold, TextAlignmentOptions.Left);
            AddTextOutline(_hudScoreText, DinoPalette.UiOutlineDark, 2f);
            _hudDistText = MakeText("DistVal", scorePill, "0 m", 22, DinoPalette.AmberBright, new Vector2(36f, -20f), new Vector2(188f, 30f), FontStyles.Bold, TextAlignmentOptions.Left);
            AddTextOutline(_hudDistText, DinoPalette.UiOutlineDark, 1.5f);

            var amberPill = MakeSpritePanel("AmberPill", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(236f, 66f), _sprWoodCard, DinoPalette.UiStoneDark, false);
            amberPill.pivot = new Vector2(0f, 1f);
            amberPill.anchoredPosition = new Vector2(18f, -124f);
            MakeIcon("HudAmbIco", amberPill, _sprIconAmber, new Vector2(-72f, 0f), new Vector2(46f, 46f));
            _hudAmberText = MakeText("AmberVal", amberPill, "0", 28, DinoPalette.AmberGold, new Vector2(28f, 0f), new Vector2(146f, 42f), FontStyles.Bold, TextAlignmentOptions.Left);
            AddTextOutline(_hudAmberText, DinoPalette.UiOutlineDark, 2f);

            var comboRt = MakeStyledPanel("ComboChip", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(176f, 50f), DinoPalette.UiEmerald, DinoPalette.UiEmeraldBorder, 2.5f);
            comboRt.pivot = new Vector2(0f, 1f);
            comboRt.anchoredPosition = new Vector2(20f, -200f);
            _hudComboText = MakeText("ComboTxt", comboRt, "x2", 24, DinoPalette.UiTextLight, Vector2.zero, new Vector2(164f, 42f), FontStyles.Bold);
            AddTextOutline(_hudComboText, DinoPalette.UiOutlineDark, 1.8f);
            _hudComboObj = comboRt.gameObject;
            _hudComboObj.SetActive(false);

            // --- TOP-CENTER: Carved Volcanic Biome Plaque + Fiery Meteor Progress Bar ---
            var biomePill = MakeSpritePanel("BiomePill", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(436f, 128f), _sprStonePlaque, DinoPalette.UiStoneDark, true);
            biomePill.pivot = new Vector2(0.5f, 1f);
            biomePill.anchoredPosition = new Vector2(0f, -14f);
            _hudBiomeText = MakeText("BiomeTxt", biomePill, "SELVA JURÁSSICA", 23, DinoPalette.AmberBright, new Vector2(0f, 22f), new Vector2(360f, 42f), FontStyles.Bold);
            AddTextOutline(_hudBiomeText, DinoPalette.UiOutlineDark, 2.2f);

            // Meteor threat / biome progress bar inside lower half of plaque
            var mTrack = MakeStyledPanel("MeteorTrack", biomePill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(310f, 24f), DinoPalette.UiDeepNight, DinoPalette.UiBronzeBorder, 2f);
            mTrack.pivot = new Vector2(0.5f, 0f);
            mTrack.anchoredPosition = new Vector2(-10f, 22f);
            var mFillRt = MakeRect("MeteorFill", mTrack, Vector2.zero, new Vector2(0.15f, 1f), new Vector2(3f, 3f), new Vector2(-3f, -3f));
            _meteorProgressFill = mFillRt.gameObject.AddComponent<Image>();
            _meteorProgressFill.sprite = _roundedSprite;
            _meteorProgressFill.type = Image.Type.Sliced;
            _meteorProgressFill.color = DinoPalette.FrenzyFlame;
            MakeIcon("MeteorBarIco", biomePill, _sprIconMeteor, new Vector2(154f, -30f), new Vector2(46f, 46f));

            // Active Power-ups Strip cleanly below biome plaque
            _hudPowerupsText = MakeText("PowerupsStrip", _hudPanel.transform, "", 22, DinoPalette.ShieldCyan, Vector2.zero, new Vector2(540f, 40f), FontStyles.Bold);
            AddTextOutline(_hudPowerupsText, DinoPalette.UiOutlineDark, 1.8f);
            var puRt = _hudPowerupsText.GetComponent<RectTransform>();
            puRt.anchorMin = new Vector2(0.5f, 1f); puRt.anchorMax = new Vector2(0.5f, 1f);
            puRt.anchoredPosition = new Vector2(0f, -162f);

            // --- TOP-RIGHT: Real Carved Stone/Bronze Pause Button + Sound Toggle ---
            var pauseBtn = MakeSpriteButton("PauseBtn", _hudPanel.transform, "", _sprPauseStone, DinoPalette.UiStoneDark, DinoPalette.UiTextLight, Vector2.zero, new Vector2(104f, 104f), 28, () => _gm.TogglePause(), false);
            var pRt = pauseBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 1f); pRt.anchorMax = new Vector2(1f, 1f); pRt.pivot = new Vector2(1f, 1f);
            pRt.anchoredPosition = new Vector2(-18f, -16f);

            var muteBtn = MakeSpriteButton("MuteBtn", _hudPanel.transform, "SOM", _sprWoodCard, DinoPalette.UiStoneDark, DinoPalette.AmberBright, Vector2.zero, new Vector2(114f, 54f), 20, () =>
            {
                DinoAudioManager.Instance?.ToggleMute();
                UpdateMuteLabel();
            });
            var mRt = muteBtn.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(1f, 1f); mRt.anchorMax = new Vector2(1f, 1f); mRt.pivot = new Vector2(1f, 1f);
            mRt.anchoredPosition = new Vector2(-18f, -126f);
            _muteBtnLabel = muteBtn.GetComponentInChildren<TMP_Text>();

            // --- BOTTOM THUMB ZONE (Exact Match to Portrait HUD Mockup: PULAR Wood | FÚRIA! Gold | DESLIZAR Stone) ---
            _touchBar = MakeRect("TouchControlsBar", _hudPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(22f, 24f), new Vector2(-22f, 212f)).gameObject;

            // Left Circular Carved Wood Jump Button
            var jumpBtn = MakeSpriteButton("BtnJump", _touchBar.transform, "", _sprJumpWood, DinoPalette.UiWood, DinoPalette.UiTextLight, Vector2.zero, new Vector2(180f, 180f), 24, null, false);
            var jRt = jumpBtn.GetComponent<RectTransform>();
            jRt.anchorMin = new Vector2(0f, 0.5f); jRt.anchorMax = new Vector2(0f, 0.5f); jRt.pivot = new Vector2(0f, 0.5f);
            jRt.anchoredPosition = new Vector2(0f, 0f);
            var jLbl = MakeText("JumpLbl", jRt, "PULAR", 22, DinoPalette.UiTextLight, new Vector2(0f, -54f), new Vector2(140f, 32f), FontStyles.Bold);
            AddTextOutline(jLbl, DinoPalette.UiOutlineDark, 2.2f);
            AddPointerDownUp(jumpBtn.gameObject, () => _gm.Player.RequestJump(true), () => _gm.Player.ReleaseJumpHold());

            // Center Chunky Glossy Amber-Gold Fury CTA Pill (Nano Banana 3 Gold Button!)
            var dashRt = MakeSpritePanel("BtnDash", _touchBar.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(468f, 168f), _sprGoldCta, DinoPalette.UiCtaAmber, true);
            dashRt.anchoredPosition = Vector2.zero;
            var fillRt = MakeRect("FuryFill", dashRt, new Vector2(0.06f, 0.14f), new Vector2(0.06f, 0.86f), Vector2.zero, Vector2.zero);
            _furyFillImg = fillRt.gameObject.AddComponent<Image>();
            _furyFillImg.sprite = _roundedSprite;
            _furyFillImg.type = Image.Type.Sliced;
            _furyFillImg.color = new Color(1f, 0.92f, 0.45f, 0.35f);
            _furyLabelText = MakeText("FuryLbl", dashRt, "FÚRIA!", 44, DinoPalette.UiTextLight, Vector2.zero, new Vector2(420f, 76f), FontStyles.Bold);
            AddTextOutline(_furyLabelText, DinoPalette.UiOutlineDark, 3f);
            _dashBtn = dashRt.gameObject.AddComponent<Button>();
            _dashBtn.onClick.AddListener(() => _gm.Player.RequestDash());

            // Right Circular Volcanic Stone Slide/Roll Button
            var rollBtn = MakeSpriteButton("BtnRoll", _touchBar.transform, "", _sprSlideStone, DinoPalette.UiStoneLight, DinoPalette.UiTextLight, Vector2.zero, new Vector2(180f, 180f), 22, () => _gm.Player.RequestRollOrFastFall(), false);
            var rRt = rollBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(1f, 0.5f); rRt.anchorMax = new Vector2(1f, 0.5f); rRt.pivot = new Vector2(1f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, 0f);
            var rLbl = MakeText("RollLbl", rRt, "DESLIZAR", 20, DinoPalette.UiTextLight, new Vector2(0f, -54f), new Vector2(150f, 32f), FontStyles.Bold);
            AddTextOutline(rLbl, DinoPalette.UiOutlineDark, 2.2f);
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
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.42f);

            var frame = MakeHubFrame("ShopFrame", _shopModal.transform, 0);

            // Header: Exact Wood Back Button + Exact "LOJA" Plaque + Currency Pills
            var header = MakeRect("ShopHeader", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -130f), new Vector2(-20f, -16f));
            var backBtn = MakeSpriteButton("ShopBack", header, _sprBtnBackWood == null ? "‹" : "", _sprBtnBackWood, DinoPalette.UiWood, DinoPalette.UiTextLight, Vector2.zero, new Vector2(92f, 92f), 36, () => OpenShop(false), false);
            var bRt = backBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f); bRt.anchorMax = new Vector2(0f, 0.5f); bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = Vector2.zero;

            var titlePlaque = MakeSpritePanel("ShopTitlePlaque", header, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(390f, 114f), _sprHeaderLoja, DinoPalette.UiWoodDark, false);
            titlePlaque.anchoredPosition = new Vector2(-55f, 0f);
            if (_sprHeaderLoja == null) MakeText("TitleFallback", titlePlaque, "LOJA", 40, DinoPalette.AmberBright, Vector2.zero, new Vector2(390f, 90f), FontStyles.Bold);

            var curCol = MakeRect("ShopCurCol", header, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-260f, -46f), new Vector2(0f, 46f));
            var ambPill = MakeStyledPanel("ShopAmb", curCol, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(250f, 42f), DinoPalette.UiPill, DinoPalette.UiBronzeBorder, 2f);
            ambPill.pivot = new Vector2(0.5f, 1f); ambPill.anchoredPosition = Vector2.zero;
            MakeIcon("AmberIcon", ambPill, _sprIconAmber, new Vector2(-98f, 0f), new Vector2(38f, 38f));
            _shopAmberText = MakeText("Txt", ambPill, "150", 24, DinoPalette.AmberGold, new Vector2(18f, 0f), new Vector2(180f, 34f), FontStyles.Bold);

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
                var tBtn = MakeSpriteButton($"ShopTab_{t}", tabRow, tabLabels[t], _sprWoodCard, DinoPalette.UiStoneLight, DinoPalette.UiTextLight, new Vector2(x, 0f), new Vector2(314f, 62f), 22, () => SelectShopTab(tabIdx));
                _shopTabBgs[t] = tBtn.GetComponent<Image>();
            }

            // Content Area
            var contentArea = MakeRect("ShopContent", frame, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 210f), new Vector2(-24f, -222f));

            // TAB 0: DINOSSAUROS (5 Horizontal Wood/Stone Cards matching reference)
            _shopDinosTab = MakeRect("ShopDinosTab", contentArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var viewport = MakeRect("Viewport", _shopDinosTab.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            _shopScrollContent = MakeRect("DinoCards", viewport, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _shopScrollContent.pivot = new Vector2(0.5f, 1f);
            _shopScrollContent.sizeDelta = new Vector2(0f, DinoPalette.Dinos.Length * 476f);
            _shopScrollContent.anchoredPosition = Vector2.zero;
            var scroll = _shopDinosTab.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = _shopScrollContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 100f;
            for (int i = 0; i < DinoPalette.Dinos.Length; i++)
            {
                int idx = i;
                var spec = DinoPalette.Dinos[i];
                var row = MakeSpritePanel($"ShopDinoRow_{spec.Name}", _shopScrollContent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(960f, 448f), _sprWoodCard, DinoPalette.UiWoodDark);
                row.anchoredPosition = new Vector2(0f, -238f - i * 476f);
                var swatch = MakeSpritePanel("PortraitFrame", row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(394f, 394f), _sprFrameLegendary, spec.PrimaryColor);
                swatch.anchoredPosition = new Vector2(-252f, 0f);
                MakeIcon("DinoPortrait", swatch, _sprDinoPortraits[i], Vector2.zero, new Vector2(350f, 350f));

                var nm = MakeText("DinoName", row, spec.Name.ToUpper(), 35, DinoPalette.UiCtaAmberGlow, new Vector2(215f, 157f), new Vector2(458f, 54f), FontStyles.Bold, TextAlignmentOptions.Left);
                AddTextOutline(nm, DinoPalette.UiOutlineDark, 2f);
                MakeText("DinoRole", row, spec.Role, 24, DinoPalette.UiTextLight, new Vector2(215f, 108f), new Vector2(458f, 40f), FontStyles.Bold, TextAlignmentOptions.Left);
                MakeText("DinoPerk", row, spec.Perk, 22, DinoPalette.UiTextMuted, new Vector2(215f, 37f), new Vector2(458f, 90f), FontStyles.Normal, TextAlignmentOptions.Left);
                _shopDinoStars[i] = MakeText("DinoStars", row, "★☆☆☆☆ Nv 1", 26, DinoPalette.RarityLegendary, new Vector2(215f, -40f), new Vector2(458f, 42f), FontStyles.Bold, TextAlignmentOptions.Left);
                _shopDinoPrices[i] = MakeText("Price", row, "", 24, DinoPalette.AmberBright, new Vector2(215f, -88f), new Vector2(458f, 42f), FontStyles.Bold, TextAlignmentOptions.Left);
                _shopDinoPrices[i].enableAutoSizing = true;
                _shopDinoPrices[i].fontSizeMin = 16f;
                _shopDinoPrices[i].fontSizeMax = 24f;
                var actBtn = MakeSpriteButton("ActionBtn", row, "EQUIPAR", _sprGoldCta, DinoPalette.UiWood, DinoPalette.UiTextLight, new Vector2(215f, -158f), new Vector2(440f, 94f), 24, () =>
                {
                    if (!DinoSaveSystem.IsDinoUnlocked(idx))
                    {
                        if (!DinoSaveSystem.TryUnlockDino(idx))
                        {
                            ShowToast("Âmbar ou DNA insuficiente!");
                            return;
                        }
                        DinoAudioManager.Instance?.PlayEgg();
                        ShowToast($"{spec.Name.ToUpper()} DESBLOQUEADO!");
                    }
                    _gm.SelectDino(idx);
                    RefreshShopModal();
                    RefreshTitleStats();
                });
                _shopDinoButtons[i] = actBtn;
                _shopDinoActionBgs[i] = actBtn.GetComponent<Image>();
                _shopDinoActionLabels[i] = actBtn.GetComponentInChildren<TMP_Text>();
            }

            // TAB 1: PODERES (Upgrades Nv 1-5 + Skins)
            _shopPowersTab = MakeRect("ShopPowersTab", contentArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            string[] powerTitles = { "FÚRIA DE METEORO", "AGILIDADE & PULO", "ÍMÃ & COLETA" };
            string[] powerDescs = { "Carrega a barra de Fúria mais rápido e amplia o Dash", "Melhora resposta lateral e impulsão do pulo", "Aumenta o alcance de coleta de âmbares e moedas" };
            for (int p = 0; p < 3; p++)
            {
                int statIdx = p;
                var pCard = MakeSpritePanel($"PowerCard_{p}", _shopPowersTab.transform, new Vector2(0.5f, 0.80f - p * 0.24f), new Vector2(0.5f, 0.80f - p * 0.24f), new Vector2(960f, 250f), _sprWoodCard, DinoPalette.UiWoodDark);
                var pt = MakeText("Title", pCard, powerTitles[p], 30, DinoPalette.AmberBright, new Vector2(-130f, 40f), new Vector2(620f, 44f), FontStyles.Bold, TextAlignmentOptions.Left);
                AddTextOutline(pt, DinoPalette.UiOutlineDark, 2f);
                MakeText("Desc", pCard, powerDescs[p], 20, DinoPalette.UiTextMuted, new Vector2(-130f, -20f), new Vector2(620f, 56f), FontStyles.Normal, TextAlignmentOptions.Left);

                var uBtn = MakeStyledButton("UpgradeBtn", pCard, "EVOLUIR", DinoPalette.UiEmerald, DinoPalette.UiEmeraldBorder, DinoPalette.UiTextLight, new Vector2(315f, 0f), new Vector2(276f, 84f), 22, () =>
                {
                    _gm.TryUpgradeSelectedDino(statIdx);
                    RefreshShopModal();
                });
                _shopPowerButtons[p] = uBtn;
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
            var offerHero = MakeSpritePanel("OfferHero", _shopOffersTab.transform, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(920f, 440f), _sprWoodCard, DinoPalette.UiWoodDark);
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

            // Bottom Footer: Exact OFERTA DO DIA art button + Countdown
            var footerBtn = MakeSpriteButton("ShopFooterOffer", frame, _sprBtnOfertaDia == null ? "OFERTA DO DIA" : "", _sprBtnOfertaDia, DinoPalette.UiCtaAmber, DinoPalette.UiTextLight, Vector2.zero, new Vector2(680f, 126f), 36, () => SelectShopTab(2), false);
            var fRt = footerBtn.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.5f, 0f); fRt.anchorMax = new Vector2(0.5f, 0f); fRt.pivot = new Vector2(0.5f, 0f);
            fRt.anchoredPosition = new Vector2(0f, 64f);
            _shopOfferTimerText = MakeText("OfferTimer", frame, "", 22, DinoPalette.UiTextLight, Vector2.zero, new Vector2(600f, 36f), FontStyles.Bold);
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
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.42f);

            var frame = MakeHubFrame("AchFrame", _achievementsModal.transform, 1);

            // Header: Exact Wood Back + Exact CONQUISTAS Plaque + Counter Badge
            var header = MakeRect("AchHeader", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -130f), new Vector2(-20f, -16f));
            var backBtn = MakeSpriteButton("AchBack", header, _sprBtnBackWood == null ? "‹" : "", _sprBtnBackWood, DinoPalette.UiWood, DinoPalette.UiTextLight, Vector2.zero, new Vector2(92f, 92f), 36, () => OpenAchievements(false), false);
            var bRt = backBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f); bRt.anchorMax = new Vector2(0f, 0.5f); bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = Vector2.zero;

            var titlePlaque = MakeSpritePanel("AchPlaque", header, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(460f, 118f), _sprHeaderConquistas, DinoPalette.UiWoodDark, false);
            if (_sprHeaderConquistas == null) MakeText("TitleFallback", titlePlaque, "CONQUISTAS", 40, DinoPalette.AmberBright, Vector2.zero, new Vector2(390f, 90f), FontStyles.Bold);

            var countPill = MakeStyledPanel("AchCountPill", header, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(180f, 66f), DinoPalette.UiPill, DinoPalette.UiBronzeBorder, 2.5f);
            countPill.pivot = new Vector2(1f, 0.5f); countPill.anchoredPosition = Vector2.zero;
            _achCountBadge = MakeText("CountTxt", countPill, "0 / 4", 26, DinoPalette.AmberBright, Vector2.zero, new Vector2(160f, 44f), FontStyles.Bold);

            // Overall Progress Bar Card (PROGRESSO GERAL with Trophy + Meteor Icons)
            var overallCard = MakeSpritePanel("OverallCard", frame, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(960f, 146f), _sprWoodCard, DinoPalette.UiWoodDark, true);
            overallCard.pivot = new Vector2(0.5f, 1f);
            overallCard.anchoredPosition = new Vector2(0f, -138f);

            MakeIcon("OvTrophy", overallCard, _sprIconTrophy, new Vector2(-406f, 0f), new Vector2(88f, 88f));
            MakeText("OvLbl", overallCard, "PROGRESSO GERAL", 26, DinoPalette.UiTextLight, new Vector2(-70f, 32f), new Vector2(540f, 38f), FontStyles.Bold, TextAlignmentOptions.Left);
            _achOverallPctText = MakeText("OvPct", overallCard, "0%", 34, DinoPalette.UiCtaAmberGlow, new Vector2(368f, 0f), new Vector2(150f, 54f), FontStyles.Bold, TextAlignmentOptions.Right);
            AddTextOutline(_achOverallPctText, DinoPalette.UiOutlineDark, 2f);

            var ovTrack = MakeStyledPanel("OvTrack", overallCard, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(600f, 30f), DinoPalette.UiDeepNight, DinoPalette.UiBronzeBorder, 2f);
            ovTrack.pivot = new Vector2(0f, 0f);
            ovTrack.anchoredPosition = new Vector2(138f, 28f);
            var ovFillRt = MakeRect("OvFill", ovTrack, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 3f), new Vector2(0f, -3f));
            _achOverallFill = ovFillRt.gameObject.AddComponent<Image>();
            _achOverallFill.sprite = _roundedSprite;
            _achOverallFill.type = Image.Type.Sliced;
            _achOverallFill.color = DinoPalette.UiCtaAmber;
            MakeIcon("OvMeteor", overallCard, _sprIconMeteor, new Vector2(280f, -18f), new Vector2(52f, 52f));

            // 4 Achievement Rows (Wood Cards + Exact Medals from Reference)
            var listArea = MakeRect("AchListArea", frame, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 168f), new Vector2(-24f, -298f));
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float yAnchor = 1f - (i + 0.5f) / 4f;
                var row = MakeSpritePanel($"AchRow_{i}", listArea, new Vector2(0.5f, yAnchor), new Vector2(0.5f, yAnchor), new Vector2(960f, 320f), _sprWoodCard, DinoPalette.UiWoodDark, true);

                // Left Exact Medal Art from User Reference
                MakeIcon($"AchIcon_{i}", row, _sprAchMedals[i], new Vector2(-369f, 0f), new Vector2(180f, 180f));

                // Center Title + Description + Orange Progress Bar
                var tTxt = MakeText("Title", row, DinoSaveSystem.AchievementTitles[i], 28, DinoPalette.UiTextLight, new Vector2(-55f, 83f), new Vector2(436f, 48f), FontStyles.Bold, TextAlignmentOptions.Left);
                AddTextOutline(tTxt, DinoPalette.UiOutlineDark, 2f);
                MakeText("Desc", row, DinoSaveSystem.AchievementDescs[i], 19, DinoPalette.UiTextMuted, new Vector2(-55f, 27f), new Vector2(436f, 60f), FontStyles.Normal, TextAlignmentOptions.Left);

                var rTrack = MakeStyledPanel("RowTrack", row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(436f, 32f), DinoPalette.UiDeepNight, DinoPalette.UiBronzeBorder, 2f);
                rTrack.anchoredPosition = new Vector2(-55f, -34f);
                var rFillRt = MakeRect("RowFill", rTrack, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 3f), new Vector2(0f, -3f));
                _achRowFills[i] = rFillRt.gameObject.AddComponent<Image>();
                _achRowFills[i].sprite = _roundedSprite;
                _achRowFills[i].type = Image.Type.Sliced;
                _achRowFills[i].color = DinoPalette.UiCtaAmber;

                _achRowProgTexts[i] = MakeText("ProgTxt", row, "0 / 0", 20, DinoPalette.AmberBright, new Vector2(-55f, -78f), new Vector2(436f, 34f), FontStyles.Bold, TextAlignmentOptions.Right);

                // Right Reward Claim Box
                var claimBtn = MakeStyledButton("ClaimBtn", row, $"+{DinoSaveSystem.AchievementRewards[i]} ◆", DinoPalette.UiCard, DinoPalette.UiBronzeBorder, DinoPalette.AmberGold, new Vector2(335f, -24f), new Vector2(224f, 146f), 22, () =>
                {
                    if (DinoSaveSystem.TryClaimAchievement(idx))
                    {
                        DinoAudioManager.Instance?.PlayEgg();
                        ShowToast($"CONQUISTA RESGATADA! {AchievementRewardText(idx)}");
                        RefreshAchievementsModal();
                        RefreshTitleStats();
                    }
                });
                MakeIcon("RewardAmber", row, _sprIconAmber, new Vector2(335f, 83f), new Vector2(78f, 78f));
                _achRowClaimBtns[i] = claimBtn;
                _achRowClaimLabels[i] = claimBtn.GetComponentInChildren<TMP_Text>();
                _achRowClaimLabels[i].enableAutoSizing = true;
                _achRowClaimLabels[i].fontSizeMin = 16f;
                _achRowClaimLabels[i].fontSizeMax = 22f;
            }

            // Bottom Footer: Exact RESGATAR TUDO art button
            var claimAllBtn = MakeSpriteButton("ClaimAllAchBtn", frame, _sprBtnResgatarTudo == null ? "RESGATAR TUDO" : "", _sprBtnResgatarTudo, DinoPalette.UiCtaAmber, DinoPalette.UiTextLight, Vector2.zero, new Vector2(680f, 132f), 36, () =>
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
            _achClaimAll = claimAllBtn;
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
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.42f);

            var frame = MakeHubFrame("ColFrame", _collectionModal.transform, 2);

            // Header: Exact Wood Back + Exact COLEÇÃO Plaque + Amber Pill
            var header = MakeRect("ColHeader", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -130f), new Vector2(-20f, -16f));
            var backBtn = MakeSpriteButton("ColBack", header, _sprBtnBackWood == null ? "‹" : "", _sprBtnBackWood, DinoPalette.UiWood, DinoPalette.UiTextLight, Vector2.zero, new Vector2(92f, 92f), 36, () => CloseHubModal(), false);
            var bRt = backBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f); bRt.anchorMax = new Vector2(0f, 0.5f); bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = Vector2.zero;

            var titlePlaque = MakeSpritePanel("ColPlaque", header, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(420f, 118f), _sprHeaderColecao, DinoPalette.UiWoodDark, false);
            titlePlaque.anchoredPosition = new Vector2(-40f, 0f);
            if (_sprHeaderColecao == null) MakeText("TitleFallback", titlePlaque, "COLEÇÃO", 40, DinoPalette.AmberBright, Vector2.zero, new Vector2(390f, 90f), FontStyles.Bold);

            var ambPill = MakeStyledPanel("ColAmb", header, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(240f, 44f), DinoPalette.UiPill, DinoPalette.UiBronzeBorder, 2.5f);
            ambPill.pivot = new Vector2(1f, 0.5f); ambPill.anchoredPosition = new Vector2(0f, 26f);
            MakeIcon("AmberIcon", ambPill, _sprIconAmber, new Vector2(-96f, 0f), new Vector2(38f, 38f));
            _colAmberText = MakeText("Txt", ambPill, "", 24, DinoPalette.AmberGold, new Vector2(12f, 0f), new Vector2(180f, 38f), FontStyles.Bold);
            var dnaPill = MakeStyledPanel("ColDna", header, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(240f, 44f), DinoPalette.UiPill, DinoPalette.UiBronzeBorder, 2.5f);
            dnaPill.pivot = new Vector2(1f, 0.5f); dnaPill.anchoredPosition = new Vector2(0f, -26f);
            _colDnaText = MakeText("Txt", dnaPill, "", 22, DinoPalette.ShieldCyan, Vector2.zero, new Vector2(220f, 38f), FontStyles.Bold);

            // Filter Tabs: TUDO | MOEDAS | ITENS | RARO
            var tabRow = MakeRect("ColTabs", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -206f), new Vector2(-24f, -138f));
            string[] fLabels = { "TUDO", "MOEDAS", "ITENS", "RARO" };
            for (int f = 0; f < 4; f++)
            {
                int fIdx = f;
                float x = (f - 1.5f) * 242f;
                var fBtn = MakeSpriteButton($"ColTab_{f}", tabRow, fLabels[f], _sprWoodCard, DinoPalette.UiStoneLight, DinoPalette.UiTextLight, new Vector2(x, 0f), new Vector2(230f, 62f), 22, () => SelectCollectionFilter(fIdx));
                _colTabBgs[f] = fBtn.GetComponent<Image>();
            }

            _colTabs = tabRow.gameObject;
            var gridArea = MakeRect("ColGrid", frame, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 186f), new Vector2(-24f, -222f));
            _colGrid = gridArea.gameObject;
            Sprite[] icons = { _sprIconCoin, _sprIconAmber, _sprIconEgg, _sprIconMeteor, _sprIconLeaf, _sprIconMagnet };
            string[] rarities = { "COMUM", "RARO", "LENDÁRIO" };
            Color[] rarityColors = { DinoPalette.RarityCommon, DinoPalette.RarityRare, DinoPalette.RarityLegendary };
            Sprite[] rarityFrames = { _sprFrameCommon, _sprFrameRare, _sprFrameLegendary };
            for (int i = 0; i < 6; i++)
            {
                int rarity = DinoSaveSystem.CollectionRarities[i];
                var card = MakeSpritePanel($"ColCard_{i}", gridArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(470f, 456f), rarityFrames[rarity], DinoPalette.UiWoodDark);
                _colCards[i] = card.gameObject;
                MakeIcon("ItemArt", card, icons[i], new Vector2(0f, 37f), new Vector2(258f, 258f));
                var cntPill = MakeStyledPanel("CountPill", card, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(176f, 48f), DinoPalette.UiDeepNight, rarityColors[rarity], 1.5f);
                cntPill.pivot = new Vector2(1f, 1f);
                cntPill.anchoredPosition = new Vector2(-25f, -25f);
                _colCardCounts[i] = MakeText("Count", cntPill, "", 25, DinoPalette.UiTextLight, Vector2.zero, new Vector2(164f, 40f), FontStyles.Bold);
                var title = MakeText("ItemName", card, DinoSaveSystem.CollectionNames[i], 29, DinoPalette.UiTextLight, new Vector2(0f, -103f), new Vector2(414f, 50f), FontStyles.Bold);
                AddTextOutline(title, DinoPalette.UiOutlineDark, 2f);
                var track = MakeStyledPanel("Progress", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(320f, 18f), DinoPalette.UiDeepNight, rarityColors[rarity], 1f);
                track.anchoredPosition = new Vector2(0f, -144f);
                var fillRt = MakeRect("Fill", track, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                _colProgressFills[i] = fillRt.gameObject.AddComponent<Image>();
                _colProgressFills[i].color = rarityColors[rarity];
                var badge = MakeStyledPanel("Rarity", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300f, 46f), rarityColors[rarity], DinoPalette.UiOutlineDark, 2f);
                badge.anchoredPosition = new Vector2(0f, -184f);
                MakeText("Label", badge, rarities[rarity], 24, DinoPalette.UiTextDark, Vector2.zero, new Vector2(280f, 40f), FontStyles.Bold);
            }

            // Rewards are a collection-specific screen, independent from achievements.
            _colRewardsPanel = MakeRect("CollectionRewards", frame, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 186f), new Vector2(-24f, -138f)).gameObject;
            MakeText("RewardsTitle", _colRewardsPanel.transform, "RECOMPENSAS DA COLEÇÃO", 36, DinoPalette.AmberBright, new Vector2(0f, 742f), new Vector2(950f, 64f), FontStyles.Bold);
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var row = MakeSpritePanel($"Reward_{i}", _colRewardsPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(960f, 216f), _sprWoodCard, DinoPalette.UiWoodDark);
                row.anchoredPosition = new Vector2(0f, 580f - i * 236f);
                MakeIcon("RewardItem", row, icons[i], new Vector2(-364f, 0f), new Vector2(164f, 164f));
                MakeText("Name", row, DinoSaveSystem.CollectionNames[i], 28, DinoPalette.UiTextLight, new Vector2(-45f, 52f), new Vector2(440f, 52f), FontStyles.Bold, TextAlignmentOptions.Left);
                MakeText("Source", row, DinoSaveSystem.CollectionSources[i], 23, DinoPalette.UiTextMuted, new Vector2(-45f, -10f), new Vector2(440f, 64f), FontStyles.Normal, TextAlignmentOptions.Left);
                _colRewardButtons[i] = MakeSpriteButton("Claim", row, "RESGATAR", _sprGoldCta, DinoPalette.UiCtaAmber, DinoPalette.UiTextLight, new Vector2(333f, 0f), new Vector2(242f, 104f), 24, () =>
                {
                    if (DinoSaveSystem.TryClaimCollectionReward(idx))
                    {
                        DinoAudioManager.Instance?.PlayEgg();
                        ShowToast($"+{DinoSaveSystem.GetCollectionReward(idx)} ÂMBAR!");
                        RefreshCollectionModal();
                        RefreshTitleStats();
                    }
                });
                _colRewardLabels[i] = _colRewardButtons[i].GetComponentInChildren<TMP_Text>();
            }
            _colRewardsPanel.SetActive(false);
            _colRewardsButton = MakeSpriteButton("ColRewardsBtn", frame, "VER RECOMPENSAS", _sprGoldCta, DinoPalette.UiWood, DinoPalette.UiTextLight, Vector2.zero, new Vector2(680f, 118f), 34, () => SetCollectionRewardsVisible(!_colRewardsPanel.activeSelf));
            _colRewardsButtonLabel = _colRewardsButton.GetComponentInChildren<TMP_Text>();
            var rwRt = _colRewardsButton.GetComponent<RectTransform>();
            rwRt.anchorMin = new Vector2(0.5f, 0f); rwRt.anchorMax = new Vector2(0.5f, 0f); rwRt.pivot = new Vector2(0.5f, 0f);
            rwRt.anchoredPosition = new Vector2(0f, 70f);

            var leg = MakeText("RarityLegend", frame, "<color=#FFD23F>◆ LENDÁRIO</color>     <color=#B8C4D4>◆ RARO</color>     <color=#C77442>◆ COMUM</color>", 22, DinoPalette.AmberBright, Vector2.zero, new Vector2(820f, 38f), FontStyles.Bold);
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
                _offerSecond = -1;
                SelectShopTab(0);
                _shopScrollContent.anchoredPosition = Vector2.zero;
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
                    {
                    var tab = _shopTabBgs[i];
                    tab.sprite = (i == tabIdx ? _sprGoldCta : _sprWoodCard) ?? _roundedSprite;
                    tab.color = tab.sprite == _roundedSprite ? (i == tabIdx ? DinoPalette.UiCtaAmber : DinoPalette.UiStoneLight) : Color.white;
                }
            }
            RefreshShopModal();
        }

        private void RefreshShopModal()
        {
            if (_shopAmberText != null) _shopAmberText.text = $"{DinoSaveSystem.TotalAmber:N0}";
            if (_shopDnaText != null) _shopDnaText.text = $"DNA {DinoSaveSystem.TotalDna}";

            int sel = _gm != null && _gm.Player != null ? _gm.Player.SelectedDinoIndex : DinoSaveSystem.SelectedDino;
            for (int i = 0; i < DinoPalette.Dinos.Length; i++)
            {
                bool unl = DinoSaveSystem.IsDinoUnlocked(i);
                bool eq = unl && i == sel;
                int amberCost = DinoSaveSystem.DinoAmberCosts[i];
                int dnaCost = DinoSaveSystem.DinoDnaCosts[i];
                _shopDinoPrices[i].text = unl ? "DESBLOQUEADO" : dnaCost > 0 ? $"{dnaCost} DNA ou {amberCost:N0} ÂMBAR" : $"{amberCost:N0} ÂMBAR";
                _shopDinoButtons[i].interactable = !eq && (unl || DinoSaveSystem.TotalAmber >= amberCost || (dnaCost > 0 && DinoSaveSystem.TotalDna >= dnaCost));
                int avgLv = (DinoSaveSystem.GetUpgradeLevel(i, 0) + DinoSaveSystem.GetUpgradeLevel(i, 1) + DinoSaveSystem.GetUpgradeLevel(i, 2)) / 3;
                if (_shopDinoStars[i] != null)
                    _shopDinoStars[i].text = $"{new string('★', avgLv)}{new string('☆', 5 - avgLv)}  Nv {avgLv}";

                if (_shopDinoActionLabels[i] != null && _shopDinoActionBgs[i] != null)
                {
                    if (eq)
                    {
                        _shopDinoActionLabels[i].text = "✔ EQUIPADO";
                        if (_sprGoldCta != null) { _shopDinoActionBgs[i].sprite = _sprGoldCta; _shopDinoActionBgs[i].color = Color.white; }
                        else _shopDinoActionBgs[i].color = DinoPalette.UiCtaAmber;
                    }
                    else if (unl)
                    {
                        _shopDinoActionLabels[i].text = "EQUIPAR";
                        if (_sprWoodCard != null) { _shopDinoActionBgs[i].sprite = _sprWoodCard; _shopDinoActionBgs[i].color = Color.white; }
                        else _shopDinoActionBgs[i].color = DinoPalette.UiWood;
                    }
                    else
                    {
                        _shopDinoActionLabels[i].text = _shopDinoButtons[i].interactable ? "DESBLOQUEAR" : "BLOQUEADO";
                        if (_sprGoldCta != null) { _shopDinoActionBgs[i].sprite = _sprGoldCta; _shopDinoActionBgs[i].color = Color.white; }
                        else _shopDinoActionBgs[i].color = DinoPalette.UiCtaAmber;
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
                _shopPowerButtons[p].interactable = lv < 5 && DinoSaveSystem.IsDinoUnlocked(sel) && DinoSaveSystem.TotalAmber >= cost;
            }

            if (_shopSkinLabel != null)
            {
                int sk = _gm != null && _gm.Player != null ? (int)_gm.Player.SelectedSkin : DinoSaveSystem.SelectedSkin;
                _shopSkinLabel.text = $"SKIN ATUAL: {DinoPalette.SkinNames[Mathf.Clamp(sk, 0, DinoPalette.SkinNames.Length - 1)]} (TOCAR P/ TROCAR)";
            }

            if (_shopOfferBtn != null && _shopOfferBtnLabel != null)
            {
                _offerDay = DinoSaveSystem.TodaySeed;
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
                _offerSecond = -1;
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
            if (_achCountBadge != null) _achCountBadge.text = $"{done} / {DinoSaveSystem.AchievementTargets.Length}";
            bool anyReady = false;

            float ratio = DinoSaveSystem.GetOverallAchievementRatio();
            SetHubProgress(_achOverallFill, ratio);
            if (_achOverallPctText != null) _achOverallPctText.text = $"{Mathf.RoundToInt(ratio * 100f)}%";

            for (int i = 0; i < 4; i++)
            {
                int cur = Mathf.Min(DinoSaveSystem.GetAchievementProgress(i), DinoSaveSystem.AchievementTargets[i]);
                int tgt = DinoSaveSystem.AchievementTargets[i];
                float r = Mathf.Clamp01((float)cur / tgt);
                bool claimed = DinoSaveSystem.IsAchievementClaimed(i);
                bool ready = !claimed && cur >= tgt;

                anyReady |= ready;
                SetHubProgress(_achRowFills[i], r);
                if (_achRowProgTexts[i] != null) _achRowProgTexts[i].text = i == 3 ? $"{cur / 60}:{cur % 60:00} / 2:00" : $"{cur:N0} / {tgt:N0}";

                if (_achRowClaimBtns[i] != null && _achRowClaimLabels[i] != null)
                {
                    _achRowClaimBtns[i].interactable = ready;
                    _achRowClaimLabels[i].color = ready ? DinoPalette.UiTextDark :
                        claimed ? DinoPalette.UiTextLight : DinoPalette.AmberGold;
                    var img = _achRowClaimBtns[i].GetComponent<Image>();
                    if (claimed)
                    {
                        _achRowClaimLabels[i].text = "✔\nRESGATADO";
                        if (img != null) img.color = DinoPalette.UiEmerald;
                    }
                    else if (ready)
                    {
                        _achRowClaimLabels[i].text = $"RESGATAR\n{AchievementRewardText(i)}";
                        if (img != null) img.color = DinoPalette.UiCtaAmber;
                    }
                    else
                    {
                        _achRowClaimLabels[i].text = $"{AchievementRewardText(i)}\nEM PROGRESSO";
                        if (img != null) img.color = DinoPalette.UiCard;
                    }
                }
            }
            if (_achClaimAll != null) _achClaimAll.interactable = anyReady;
        }

        private static string AchievementRewardText(int i)
        {
            string extra = i == 2 ? " +5 DNA" : i == 3 ? " +1 OVO" : "";
            return $"+{DinoSaveSystem.AchievementRewards[i]} ◆{extra}";
        }

        private static void SetHubProgress(Image fill, float ratio)
        {
            if (fill == null) return;
            float v = Mathf.Clamp01(ratio);
            fill.enabled = v > 0f;
            fill.rectTransform.anchorMax = new Vector2(v, 1f);
        }

        private void OpenCollection(bool open)
        {
            DinoAudioManager.Instance?.PlayUiClick();
            _collectionModal.SetActive(open);
            if (open) { SetCollectionRewardsVisible(false); SelectCollectionFilter(_colFilterIdx); }
        }

        private void SelectCollectionFilter(int filterIdx)
        {
            _colFilterIdx = filterIdx;
            DinoAudioManager.Instance?.PlayUiClick();
            for (int f = 0; f < 4; f++)
            {
                if (_colTabBgs[f] != null)
                    {
                    var tab = _colTabBgs[f];
                    tab.sprite = (f == filterIdx ? _sprGoldCta : _sprWoodCard) ?? _roundedSprite;
                    tab.color = tab.sprite == _roundedSprite ? (f == filterIdx ? DinoPalette.UiCtaAmber : DinoPalette.UiStoneLight) : Color.white;
                }
            }
            RefreshCollectionModal();
        }

        private void SetCollectionRewardsVisible(bool visible)
        {
            _colRewardsPanel.SetActive(visible);
            _colGrid.SetActive(!visible);
            _colTabs.SetActive(!visible);
            RefreshCollectionModal();
        }

        private void RefreshCollectionModal()
        {
            if (_colAmberText != null) _colAmberText.text = $"{DinoSaveSystem.TotalAmber:N0}";
            if (_colDnaText != null) _colDnaText.text = $"DNA {DinoSaveSystem.TotalDna}";
            int visibleIndex = 0;
            int readyCount = 0;
            for (int i = 0; i < 6; i++)
            {
                int count = DinoSaveSystem.GetCollectionCount(i);
                int target = DinoSaveSystem.CollectionTargets[i];
                _colCardCounts[i].text = $"{count} / {target}";
                SetHubProgress(_colProgressFills[i], (float)count / target);
                bool claimed = DinoSaveSystem.IsCollectionRewardClaimed(i);
                bool ready = !claimed && count >= target;
                if (ready) readyCount++;
                _colRewardButtons[i].interactable = ready;
                _colRewardLabels[i].text = claimed ? "RESGATADO" : $"{count}/{target}\n+{DinoSaveSystem.GetCollectionReward(i)} ÂMBAR";
                bool show = _colFilterIdx == 0
                    || (_colFilterIdx == 1 && DinoSaveSystem.CollectionCategories[i] == 0)
                    || (_colFilterIdx == 2 && DinoSaveSystem.CollectionCategories[i] == 1)
                    || (_colFilterIdx == 3 && DinoSaveSystem.CollectionRarities[i] >= 1);
                _colCards[i].SetActive(show);
                if (show)
                {
                    var rt = (RectTransform)_colCards[i].transform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(visibleIndex % 2 == 0 ? -244f : 244f, -244f - (visibleIndex / 2) * 482f);
                    visibleIndex++;
                }
            }
            _colRewardsButtonLabel.text = _colRewardsPanel.activeSelf ? "VOLTAR À COLEÇÃO" : readyCount > 0 ? $"VER RECOMPENSAS ({readyCount})" : "VER RECOMPENSAS";
        }

        public bool IsHubModalOpen => IsOpen(_shopModal) || IsOpen(_achievementsModal) || IsOpen(_collectionModal)
            || IsOpen(_missionsModal) || IsOpen(_incubatorModal);

        private static bool IsOpen(GameObject panel) => panel != null && panel.activeSelf;

        public void CloseHubModal()
        {
            if (IsOpen(_collectionModal) && IsOpen(_colRewardsPanel)) { SetCollectionRewardsVisible(false); return; }
            HideHubModals();
            RefreshTitleStats();
        }

        private void HideHubModals()
        {
            foreach (var modal in new[] { _shopModal, _achievementsModal, _collectionModal, _missionsModal, _incubatorModal })
                if (modal != null) modal.SetActive(false);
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
            HideHubModals();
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
            _goAmberText.text = $"◆ {_gm.RunAmber + _gm.RunAmberBonus}";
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
            if (_menuBestText != null) _menuBestText.text = $"{DinoSaveSystem.BestScore:N0}";
            if (_menuAmberText != null) _menuAmberText.text = $"{DinoSaveSystem.TotalAmber:N0}";
            if (_menuDnaText != null) _menuDnaText.text = $"DNA: {DinoSaveSystem.TotalDna}  •  FÓSSEIS: {DinoSaveSystem.TotalFossils}  •  DIÁRIO: {DinoSaveSystem.DailyBestScore:N0}";
            if (_menuEggsBadge != null) _menuEggsBadge.text = $"INCUBADORA ({DinoSaveSystem.EggsInIncubator})";

            int sel = _gm != null && _gm.Player != null ? _gm.Player.SelectedDinoIndex : DinoSaveSystem.SelectedDino;
            for (int i = 0; i < _dinoCardBgs.Length; i++)
            {
                bool isSel = i == sel;
                bool unl = DinoSaveSystem.IsDinoUnlocked(i);
                if (_dinoCardBgs[i] != null)
                {
                    if (_sprFrameLegendary != null)
                    {
                        _dinoCardBgs[i].sprite = isSel ? _sprFrameLegendary : unl ? _sprFrameRare : _sprFrameCommon;
                        _dinoCardBgs[i].color = Color.white;
                    }
                    else
                    {
                        _dinoCardBgs[i].color = isSel ? DinoPalette.UiCardSelected : DinoPalette.UiCard;
                    }
                }
                if (_dinoCostLabels[i] != null)
                {
                    _dinoCostLabels[i].text = isSel && unl ? "SELECIONADO"
                        : unl ? "LIVRE"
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
            _furyFillImg.GetComponent<RectTransform>().anchorMax = new Vector2(Mathf.Lerp(0.06f, 0.94f, f01), 0.86f);
            bool ready = _gm.Player.IsDashReady;
            bool active = _gm.Player.DashTimer > 0f;
            _dashBtn.interactable = ready;
            _furyFillImg.color = (ready || active)
                ? new Color(1f, 0.95f, 0.55f, 0.48f)
                : new Color(1f, 0.85f, 0.35f, 0.25f);
            _furyLabelText.color = DinoPalette.UiTextLight;
            _furyLabelText.text = active ? "FÚRIA ATIVA!"
                : ready ? "FÚRIA!" : $"FÚRIA {Mathf.FloorToInt(_gm.Player.Fury)}%";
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
                if (_offerDay != DinoSaveSystem.TodaySeed) RefreshShopModal();
                int second = Mathf.Max(0, (int)rem.TotalSeconds);
                if (second != _offerSecond)
                {
                    _offerSecond = second;
                    string countdown = $"{(int)rem.TotalHours:00}:{rem.Minutes:00}:{rem.Seconds:00}";
                    _shopOfferTimerText.text = DinoSaveSystem.IsDailyOfferClaimed ? $"NOVA OFERTA EM {countdown}" : $"TERMINA EM {countdown}";
                }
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
            btn.targetGraphic = rt.GetComponent<Image>();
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

        private RectTransform MakeSpritePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Sprite sprite, Color fallbackColor, bool sliced = true)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                img.preserveAspect = !sliced;
                img.color = Color.white;
            }
            else
            {
                img.sprite = _roundedSprite;
                img.type = Image.Type.Sliced;
                img.color = fallbackColor;
            }
            return rt;
        }

        private Button MakeSpriteButton(string name, Transform parent, string label, Sprite sprite, Color fallbackColor, Color txtColor, Vector2 pos, Vector2 size, float fontSize, UnityEngine.Events.UnityAction onClick, bool sliced = true)
        {
            var rt = MakeSpritePanel(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, sprite, fallbackColor, sliced);
            rt.anchoredPosition = pos;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.85f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);
            if (!string.IsNullOrEmpty(label))
            {
                var lbl = MakeText("Label", rt, label, fontSize, txtColor, Vector2.zero, size - new Vector2(22f, 10f), FontStyles.Bold);
                AddTextOutline(lbl, DinoPalette.UiOutlineDark, 2f);
            }
            return btn;
        }

        private Image MakeIcon(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = false;
            return img;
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

