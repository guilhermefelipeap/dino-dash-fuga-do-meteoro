using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace DinoDash
{
    /// <summary>
    /// Full Subway Surfers + CONCEPT.md Section 11 Mobile-First UI Shell:
    /// Live 3D Hangar with 5-Dino Unlocks, Nv 1-5 Upgrades, Skins, Daily Missions, Egg Incubator,
    /// Daily Seed Challenge, Subway Surfers 3-Lane HUD, Pause/Audio Sliders, and Game Over with Revive & 2x Amber!
    /// </summary>
    public class DinoUIManager : MonoBehaviour
    {
        public Canvas MainCanvas;
        public Camera UICamera;

        private DinoGameManager _gm;
        private Sprite _roundedSprite;

        // Screens & Modals
        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _pausePanel;
        private GameObject _gameOverPanel;
        private GameObject _missionsModal;
        private GameObject _incubatorModal;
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
        private readonly TMP_Text[] _dinoCostLabels = new TMP_Text[5];
        private readonly TMP_Text[] _upgradeLabels = new TMP_Text[3];

        // Missions & Incubator refs
        private readonly TMP_Text[] _missionRows = new TMP_Text[3];
        private readonly Button[] _missionClaimBtns = new Button[3];
        private TMP_Text _incubatorStatusText;

        // HUD refs
        private TMP_Text _hudScoreText;
        private TMP_Text _hudDistText;
        private TMP_Text _hudAmberText;
        private TMP_Text _hudComboText;
        private GameObject _hudComboObj;
        private TMP_Text _hudBiomeText;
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
        private readonly List<FloatingItem> _floaters = new List<FloatingItem>();
        private RectTransform _floaterContainer;

        private class FloatingItem
        {
            public TMP_Text Label;
            public Vector3 WorldPos;
            public float Life;
            public float MaxLife;
        }

        private static readonly string[] MissionTitles = { "Corra 500m", "Colete 40 Âmbares", "Esmague 5 Obstáculos" };
        private static readonly int[] MissionTargets = { 500, 40, 5 };
        private static readonly int[] MissionRewards = { 120, 150, 180 };

        public void Initialize(DinoGameManager gm)
        {
            _gm = gm;
            if (_roundedSprite == null) _roundedSprite = GenerateRoundedSprite(64, 16);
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
                var scaler = cGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 0.5f;
                cGo.AddComponent<GraphicRaycaster>();
            }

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

            RectTransform root = MainCanvas.GetComponent<RectTransform>();
            _floaterContainer = MakeRect("Floaters", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            BuildTitleScreen(root);
            BuildHudScreen(root);
            BuildPauseScreen(root);
            BuildGameOverScreen(root);
            BuildMissionsModal(root);
            BuildIncubatorModal(root);

            // Toast notification banner
            _toastText = MakeText("Toast", root, "", 24, DinoPalette.AmberBright, new Vector2(0f, 430f), new Vector2(780f, 50f), FontStyles.Bold);
            _toastText.gameObject.SetActive(false);

            var fadeRt = MakeRect("FadeOverlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _fadeOverlay = fadeRt.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0f);
            _fadeOverlay.raycastTarget = false;
        }

        private void BuildTitleScreen(RectTransform root)
        {
            _titlePanel = MakeRect("TitlePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            // Top Economy + Title Header
            var topCard = MakePanel("TitleHeader", _titlePanel.transform, new Vector2(0.5f, 0.89f), new Vector2(0.5f, 0.89f), new Vector2(880f, 155f), new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.78f));
            MakeText("GameTitle", topCard, "DINO DASH", 64, DinoPalette.AmberBright, new Vector2(-210f, 22f), new Vector2(420f, 72f), FontStyles.Bold, TextAlignmentOptions.Left);
            MakeText("Subtitle", topCard, "FUGA DO METEORO • 3 PISTAS", 20, DinoPalette.UiTextMuted, new Vector2(-210f, -34f), new Vector2(420f, 32f), FontStyles.Bold, TextAlignmentOptions.Left);

            _menuBestText = MakeText("BestScore", topCard, "RECORDE: 0", 20, DinoPalette.UiTextLight, new Vector2(215f, 34f), new Vector2(360f, 32f), FontStyles.Bold, TextAlignmentOptions.Right);
            _menuAmberText = MakeText("TotalAmber", topCard, "◆ 150 ÂMBAR", 24, DinoPalette.AmberGold, new Vector2(215f, 0f), new Vector2(360f, 34f), FontStyles.Bold, TextAlignmentOptions.Right);
            _menuDnaText = MakeText("TotalDna", topCard, "DNA: 0  •  FÓSSEIS: 0", 18, DinoPalette.ShieldCyan, new Vector2(215f, -36f), new Vector2(360f, 30f), FontStyles.Bold, TextAlignmentOptions.Right);

            // Side Metagame Action Buttons (Missões | Incubadora | Desafio Diário)
            var metaBar = MakePanel("MetaBar", _titlePanel.transform, new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.76f), new Vector2(880f, 64f), DinoPalette.UiPill);
            MakeButton("BtnMissions", metaBar, "MISSÕES DIÁRIAS", DinoPalette.UiCard, DinoPalette.AmberBright, new Vector2(-285f, 0f), new Vector2(265f, 48f), 19, () => OpenMissions(true));
            var incBtn = MakeButton("BtnIncubator", metaBar, "INCUBADORA (1)", DinoPalette.UiCard, DinoPalette.EmeraldRex, new Vector2(0f, 0f), new Vector2(265f, 48f), 19, () => OpenIncubator(true));
            _menuEggsBadge = incBtn.GetComponentInChildren<TMP_Text>();
            MakeButton("BtnDaily", metaBar, "DESAFIO DIÁRIO", DinoPalette.AccentOrange, DinoPalette.UiTextDark, new Vector2(285f, 0f), new Vector2(265f, 48f), 19, () => _gm.StartRun(true));

            // Bottom Hangar Dock (5 Dinos + Upgrades Nv 1-5 + Skin + CORRER AGORA)
            var dock = MakePanel("BottomDock", _titlePanel.transform, new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.19f), new Vector2(1010f, 355f), DinoPalette.UiPanel);

            for (int i = 0; i < DinoPalette.Dinos.Length; i++)
            {
                int idx = i;
                var spec = DinoPalette.Dinos[i];
                float xPos = (i - 2) * 194f;
                var cardRt = MakePanel($"DinoCard_{spec.Name}", dock, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(182f, 110f), DinoPalette.UiCard);
                cardRt.anchoredPosition = new Vector2(xPos, 106f);
                _dinoCardBgs[i] = cardRt.GetComponent<Image>();

                var btn = cardRt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => _gm.SelectDino(idx));

                MakeText("Name", cardRt, spec.Name.ToUpper(), 22, spec.PrimaryColor, new Vector2(0f, 32f), new Vector2(170f, 30f), FontStyles.Bold);
                MakeText("Role", cardRt, spec.Role, 12, DinoPalette.UiTextMuted, new Vector2(0f, 6f), new Vector2(170f, 18f), FontStyles.Bold);
                _dinoCostLabels[i] = MakeText("Cost", cardRt, "LIVRE", 14, DinoPalette.AmberGold, new Vector2(0f, -24f), new Vector2(172f, 32f), FontStyles.Bold);
            }

            // Upgrades Nv 1-5 Row (Fúria | Agilidade | Coleta)
            string[] statNames = { "FÚRIA", "AGILIDADE", "COLETA" };
            for (int s = 0; s < 3; s++)
            {
                int statIdx = s;
                float xPos = (s - 1) * 320f;
                var uBtn = MakeButton($"Upg_{s}", dock, $"{statNames[s]} Nv1 (80 ◆)", DinoPalette.UiCard, DinoPalette.UiTextLight, new Vector2(xPos, 10f), new Vector2(302f, 54f), 17, () => _gm.TryUpgradeSelectedDino(statIdx));
                _upgradeLabels[s] = uBtn.GetComponentInChildren<TMP_Text>();
            }

            // Skin Toggle + Primary Play/Unlock CTA
            var skinBtn = MakeButton("SkinBtn", dock, "SKIN: CLÁSSICO", DinoPalette.UiCard, DinoPalette.AmberBright, new Vector2(-285f, -72f), new Vector2(320f, 70f), 21, () => _gm.CycleSkin());
            _skinBtnLabel = skinBtn.GetComponentInChildren<TMP_Text>();

            var playBtn = MakeButton("PlayBtn", dock, "CORRER AGORA", DinoPalette.AmberGold, DinoPalette.UiTextDark, new Vector2(165f, -72f), new Vector2(540f, 70f), 32, () =>
            {
                if (DinoSaveSystem.IsDinoUnlocked(_gm.Player.SelectedDinoIndex)) _gm.StartRun(false);
                else _gm.TryUnlockSelectedDino();
            });
            _playBtnLabel = playBtn.GetComponentInChildren<TMP_Text>();

            MakeText("ControlsHint", dock, "A/D ou SWIPE ←/→: PISTAS  •  W/↑/ESPAÇO: PULAR (x2)  •  S/↓: ROLAR/SLAM  •  SHIFT: INVESTIDA", 15, DinoPalette.UiTextMuted, new Vector2(0f, -138f), new Vector2(960f, 26f), FontStyles.Bold);
        }

        private void BuildHudScreen(RectTransform root)
        {
            _hudPanel = MakeRect("HudPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            var leftPill = MakePanel("ScorePill", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(290f, 118f), DinoPalette.UiPill);
            leftPill.pivot = new Vector2(0f, 1f);
            leftPill.anchoredPosition = new Vector2(34f, -34f);
            _hudScoreText = MakeText("ScoreVal", leftPill, "0", 46, DinoPalette.UiTextLight, new Vector2(0f, 18f), new Vector2(260f, 54f), FontStyles.Bold, TextAlignmentOptions.Left);
            _hudDistText = MakeText("DistVal", leftPill, "0m", 24, DinoPalette.UiTextMuted, new Vector2(-60f, -32f), new Vector2(120f, 34f), FontStyles.Bold, TextAlignmentOptions.Left);
            _hudAmberText = MakeText("AmberVal", leftPill, "◆ 0", 24, DinoPalette.AmberGold, new Vector2(68f, -32f), new Vector2(130f, 34f), FontStyles.Bold, TextAlignmentOptions.Right);

            var comboRt = MakePanel("ComboChip", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, 44f), DinoPalette.AccentOrange);
            comboRt.pivot = new Vector2(0f, 1f);
            comboRt.anchoredPosition = new Vector2(34f, -162f);
            _hudComboText = MakeText("ComboTxt", comboRt, "COMBO x2", 22, DinoPalette.UiTextDark, Vector2.zero, new Vector2(140f, 38f), FontStyles.Bold);
            _hudComboObj = comboRt.gameObject;
            _hudComboObj.SetActive(false);

            var biomePill = MakePanel("BiomePill", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(400f, 52f), DinoPalette.UiPill);
            biomePill.pivot = new Vector2(0.5f, 1f);
            biomePill.anchoredPosition = new Vector2(0f, -34f);
            _hudBiomeText = MakeText("BiomeTxt", biomePill, "SELVA JURÁSSICA", 21, DinoPalette.AmberBright, Vector2.zero, new Vector2(380f, 40f), FontStyles.Bold);

            _hudPowerupsText = MakeText("PowerupsStrip", _hudPanel.transform, "", 24, DinoPalette.ShieldCyan, Vector2.zero, new Vector2(480f, 40f), FontStyles.Bold);
            var puRt = _hudPowerupsText.GetComponent<RectTransform>();
            puRt.anchorMin = new Vector2(0.5f, 1f); puRt.anchorMax = new Vector2(0.5f, 1f);
            puRt.anchoredPosition = new Vector2(0f, -110f);

            var pauseBtn = MakeButton("PauseBtn", _hudPanel.transform, "||", DinoPalette.UiPill, DinoPalette.UiTextLight, Vector2.zero, new Vector2(76f, 76f), 28, () => _gm.TogglePause());
            var pRt = pauseBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 1f); pRt.anchorMax = new Vector2(1f, 1f); pRt.pivot = new Vector2(1f, 1f);
            pRt.anchoredPosition = new Vector2(-34f, -34f);

            var muteBtn = MakeButton("MuteBtn", _hudPanel.transform, "SOM", DinoPalette.UiPill, DinoPalette.UiTextLight, Vector2.zero, new Vector2(88f, 76f), 20, () =>
            {
                DinoAudioManager.Instance?.ToggleMute();
                UpdateMuteLabel();
            });
            var mRt = muteBtn.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(1f, 1f); mRt.anchorMax = new Vector2(1f, 1f); mRt.pivot = new Vector2(1f, 1f);
            mRt.anchoredPosition = new Vector2(-122f, -34f);
            _muteBtnLabel = muteBtn.GetComponentInChildren<TMP_Text>();

            // Subway Surfers 3-Lane Mobile Thumb Controls Bar (◄ | ▼ | ⚡ FÚRIA | ▲ | ►)
            _touchBar = MakeRect("TouchControlsBar", _hudPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-510f, 20f), new Vector2(510f, 126f)).gameObject;

            var leftBtn = MakeButton("BtnLeft", _touchBar.transform, "◄", DinoPalette.UiPill, DinoPalette.UiTextLight, new Vector2(-410f, 0f), new Vector2(140f, 92f), 34, () => _gm.Player.SwitchLane(-1));
            var rollBtn = MakeButton("BtnRoll", _touchBar.transform, "▼ ROLAR", DinoPalette.UiPill, DinoPalette.UiTextLight, new Vector2(-240f, 0f), new Vector2(170f, 92f), 20, () => _gm.Player.RequestRollOrFastFall());

            var dashRt = MakePanel("BtnDash", _touchBar.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(270f, 92f), DinoPalette.UiPill);
            dashRt.anchoredPosition = Vector2.zero;
            var fillRt = MakeRect("FuryFill", dashRt, Vector2.zero, new Vector2(0f, 1f), new Vector2(4f, 4f), new Vector2(-4f, -4f));
            _furyFillImg = fillRt.gameObject.AddComponent<Image>();
            _furyFillImg.sprite = _roundedSprite;
            _furyFillImg.type = Image.Type.Sliced;
            _furyFillImg.color = DinoPalette.AccentOrange;
            _furyLabelText = MakeText("FuryLbl", dashRt, "FÚRIA 0%", 22, DinoPalette.UiTextLight, Vector2.zero, new Vector2(250f, 48f), FontStyles.Bold);
            _dashBtn = dashRt.gameObject.AddComponent<Button>();
            _dashBtn.onClick.AddListener(() => _gm.Player.RequestDash());

            var jumpBtn = MakeButton("BtnJump", _touchBar.transform, "▲ PULAR", DinoPalette.UiPill, DinoPalette.AmberBright, new Vector2(240f, 0f), new Vector2(170f, 92f), 20, null);
            AddPointerDownUp(jumpBtn.gameObject, () => _gm.Player.RequestJump(true), () => _gm.Player.ReleaseJumpHold());
            var rightBtn = MakeButton("BtnRight", _touchBar.transform, "►", DinoPalette.UiPill, DinoPalette.UiTextLight, new Vector2(410f, 0f), new Vector2(140f, 92f), 34, () => _gm.Player.SwitchLane(1));
        }

        private void BuildMissionsModal(RectTransform root)
        {
            _missionsModal = MakeRect("MissionsModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _missionsModal.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.78f);

            var card = MakePanel("MissionsCard", _missionsModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(680f, 560f), DinoPalette.UiPanel);
            MakeText("MTitle", card, "MISSÕES DIÁRIAS", 42, DinoPalette.AmberBright, new Vector2(0f, 215f), new Vector2(600f, 56f), FontStyles.Bold);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float y = 100f - i * 115f;
                var row = MakePanel($"MRow_{i}", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(610f, 92f), DinoPalette.UiCard);
                row.anchoredPosition = new Vector2(0f, y);
                _missionRows[i] = MakeText("Txt", row, "", 20, DinoPalette.UiTextLight, new Vector2(-100f, 0f), new Vector2(390f, 70f), FontStyles.Bold, TextAlignmentOptions.Left);
                _missionClaimBtns[i] = MakeButton("Claim", row, "RESGATAR", DinoPalette.AmberGold, DinoPalette.UiTextDark, new Vector2(195f, 0f), new Vector2(180f, 58f), 19, () =>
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

            MakeButton("CloseMissions", card, "FECHAR", DinoPalette.UiCard, DinoPalette.UiTextLight, new Vector2(0f, -215f), new Vector2(300f, 64f), 24, () => OpenMissions(false));
            _missionsModal.SetActive(false);
        }

        private void BuildIncubatorModal(RectTransform root)
        {
            _incubatorModal = MakeRect("IncubatorModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _incubatorModal.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.78f);

            var card = MakePanel("IncCard", _incubatorModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(620f, 440f), DinoPalette.UiPanel);
            MakeText("ITitle", card, "INCUBADORA DE OVOS", 40, DinoPalette.EmeraldRex, new Vector2(0f, 155f), new Vector2(560f, 52f), FontStyles.Bold);
            _incubatorStatusText = MakeText("IStatus", card, "", 24, DinoPalette.UiTextLight, new Vector2(0f, 40f), new Vector2(540f, 110f), FontStyles.Bold);

            MakeButton("HatchBtn", card, "CHOCAR OVO AGORA", DinoPalette.AmberGold, DinoPalette.UiTextDark, new Vector2(0f, -68f), new Vector2(440f, 74f), 26, () =>
            {
                string res = DinoSaveSystem.HatchOneEgg();
                DinoAudioManager.Instance?.PlayEgg();
                ShowToast(res);
                RefreshIncubatorModal();
                RefreshTitleStats();
            });
            MakeButton("CloseInc", card, "FECHAR", DinoPalette.UiCard, DinoPalette.UiTextLight, new Vector2(0f, -158f), new Vector2(300f, 60f), 22, () => OpenIncubator(false));
            _incubatorModal.SetActive(false);
        }

        private void BuildPauseScreen(RectTransform root)
        {
            _pausePanel = MakeRect("PausePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _pausePanel.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.72f);

            var card = MakePanel("PauseCard", _pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600f, 640f), DinoPalette.UiPanel);
            MakeText("PauseTitle", card, "PAUSADO", 52, DinoPalette.AmberBright, new Vector2(0f, 245f), new Vector2(520f, 66f), FontStyles.Bold);

            MakeText("MusicLbl", card, "MÚSICA", 22, DinoPalette.UiTextMuted, new Vector2(-180f, 150f), new Vector2(180f, 36f), FontStyles.Bold, TextAlignmentOptions.Left);
            _musicSlider = MakeSlider("MusicSlider", card, new Vector2(80f, 150f), new Vector2(290f, 34f), DinoSaveSystem.MusicVol, v => DinoAudioManager.Instance?.SetMusicVolume(v));

            MakeText("SfxLbl", card, "EFEITOS", 22, DinoPalette.UiTextMuted, new Vector2(-180f, 84f), new Vector2(180f, 36f), FontStyles.Bold, TextAlignmentOptions.Left);
            _sfxSlider = MakeSlider("SfxSlider", card, new Vector2(80f, 84f), new Vector2(290f, 34f), DinoSaveSystem.SfxVol, v => DinoAudioManager.Instance?.SetSfxVolume(v));

            var toggleBtn = MakeButton("TouchToggle", card, "BOTÕES NA TELA: ON", DinoPalette.UiCard, DinoPalette.UiTextLight, new Vector2(0f, 4f), new Vector2(460f, 64f), 22, () =>
            {
                DinoSaveSystem.ShowTouchButtons = !DinoSaveSystem.ShowTouchButtons;
                RefreshTouchToggle();
            });
            _touchToggleLabel = toggleBtn.GetComponentInChildren<TMP_Text>();
            RefreshTouchToggle();

            MakeButton("ResumeBtn", card, "CONTINUAR", DinoPalette.AmberGold, DinoPalette.UiTextDark, new Vector2(0f, -92f), new Vector2(460f, 76f), 30, () => _gm.TogglePause());
            MakeButton("RestartBtn", card, "REINICIAR", DinoPalette.UiCard, DinoPalette.UiTextLight, new Vector2(0f, -182f), new Vector2(460f, 68f), 26, () => _gm.StartRun(_gm.IsDailyChallengeRun));
            MakeButton("TitleBtn", card, "VOLTAR AO HANGAR", DinoPalette.UiPill, DinoPalette.UiTextMuted, new Vector2(0f, -264f), new Vector2(460f, 60f), 22, () => _gm.EnterTitle());
        }

        private void BuildGameOverScreen(RectTransform root)
        {
            _gameOverPanel = MakeRect("GameOverPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _gameOverPanel.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.78f);

            var card = MakePanel("GameOverCard", _gameOverPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(680f, 790f), DinoPalette.UiPanel);

            var recBadge = MakePanel("NewRecordBadge", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300f, 42f), DinoPalette.AmberGold);
            recBadge.anchoredPosition = new Vector2(0f, 340f);
            MakeText("NewRecTxt", recBadge, "★ NOVO RECORDE! ★", 21, DinoPalette.UiTextDark, Vector2.zero, new Vector2(280f, 36f), FontStyles.Bold);
            _newRecordObj = recBadge.gameObject;

            MakeText("GoTitle", card, "EXTINÇÃO!", 54, DinoPalette.FrenzyFlame, new Vector2(0f, 276f), new Vector2(580f, 64f), FontStyles.Bold);
            _goReasonText = MakeText("GoReason", card, "", 20, DinoPalette.UiTextMuted, new Vector2(0f, 222f), new Vector2(600f, 40f), FontStyles.Normal);

            _goScoreText = MakeSummaryBox(card, "PONTUAÇÃO", new Vector2(-150f, 134f), DinoPalette.UiTextLight);
            _goDistText = MakeSummaryBox(card, "DISTÂNCIA", new Vector2(150f, 134f), DinoPalette.UiTextLight);
            _goAmberText = MakeSummaryBox(card, "ÂMBARES", new Vector2(-150f, 24f), DinoPalette.AmberGold);
            _goSmashedText = MakeSummaryBox(card, "ESMAGADOS", new Vector2(150f, 24f), DinoPalette.AccentOrange);

            _goMissionsSummary = MakeText("GoMissions", card, "", 17, DinoPalette.EmeraldRex, new Vector2(0f, -66f), new Vector2(610f, 76f), FontStyles.Bold);

            // Optional ethical rewarded bonuses (CONCEPT.md Section 11: 1x Revive or 2x Amber!)
            _goReviveBtn = MakeButton("ReviveBtn", card, "REVIVER (1x)", DinoPalette.ShieldCyan, DinoPalette.UiTextDark, new Vector2(-148f, -152f), new Vector2(276f, 66f), 22, () => _gm.TryRevive());
            _goDoubleAmberBtn = MakeButton("DoubleBtn", card, "2x ÂMBAR", DinoPalette.EmeraldRex, DinoPalette.UiTextDark, new Vector2(148f, -152f), new Vector2(276f, 66f), 22, () => _gm.ClaimDoubleAmber());

            MakeButton("RetryBtn", card, "CORRER DE NOVO", DinoPalette.AmberGold, DinoPalette.UiTextDark, new Vector2(0f, -242f), new Vector2(560f, 78f), 30, () => _gm.StartRun(_gm.IsDailyChallengeRun));
            MakeButton("GoMenuBtn", card, "VOLTAR AO HANGAR", DinoPalette.UiCard, DinoPalette.UiTextLight, new Vector2(0f, -330f), new Vector2(560f, 62f), 22, () => _gm.EnterTitle());
        }

        private TMP_Text MakeSummaryBox(Transform parent, string label, Vector2 pos, Color valColor)
        {
            var box = MakePanel($"Box_{label}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(270f, 94f), DinoPalette.UiCard);
            box.anchoredPosition = pos;
            MakeText("Lbl", box, label, 17, DinoPalette.UiTextMuted, new Vector2(0f, 24f), new Vector2(240f, 24f), FontStyles.Bold);
            return MakeText("Val", box, "0", 34, valColor, new Vector2(0f, -15f), new Vector2(240f, 44f), FontStyles.Bold);
        }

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
            _goDistText.text = $"{Mathf.FloorToInt(_gm.Distance)}m";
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
            if (_menuBestText != null) _menuBestText.text = $"RECORDE: {DinoSaveSystem.BestScore:N0}  |  DIÁRIO: {DinoSaveSystem.DailyBestScore:N0}";
            if (_menuAmberText != null) _menuAmberText.text = $"◆ {DinoSaveSystem.TotalAmber:N0} ÂMBAR";
            if (_menuDnaText != null) _menuDnaText.text = $"DNA: {DinoSaveSystem.TotalDna}  •  FÓSSEIS: {DinoSaveSystem.TotalFossils}";
            if (_menuEggsBadge != null) _menuEggsBadge.text = $"INCUBADORA ({DinoSaveSystem.EggsInIncubator})";

            int sel = _gm != null && _gm.Player != null ? _gm.Player.SelectedDinoIndex : DinoSaveSystem.SelectedDino;
            for (int i = 0; i < _dinoCardBgs.Length; i++)
            {
                if (_dinoCardBgs[i] != null)
                    _dinoCardBgs[i].color = (i == sel) ? DinoPalette.UiCardSelected : DinoPalette.UiCard;
                if (_dinoCostLabels[i] != null)
                {
                    bool unl = DinoSaveSystem.IsDinoUnlocked(i);
                    _dinoCostLabels[i].text = unl ? "DESBLOQUEADO"
                        : DinoSaveSystem.DinoDnaCosts[i] > 0 ? $"{DinoSaveSystem.DinoAmberCosts[i]} ◆ / {DinoSaveSystem.DinoDnaCosts[i]} DNA"
                        : $"{DinoSaveSystem.DinoAmberCosts[i]} ◆";
                    _dinoCostLabels[i].color = unl ? DinoPalette.EmeraldRex : DinoPalette.AmberGold;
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
            _hudDistText.text = $"{Mathf.FloorToInt(_gm.Distance)}m";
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
                _hudBiomeText.text = $"{DinoPalette.Biomes[bIdx].Name} • CHUVA DE ÂMBAR!";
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

            string pu = "";
            if (_gm.Player.IsGliding) pu += "[PLANANDO] ";
            if (_gm.Player.HasShield) pu += "[ESCUDO] ";
            if (_gm.Player.MagnetTimer > 0f) pu += $"[ÍMÃ {Mathf.CeilToInt(_gm.Player.MagnetTimer)}s] ";
            if (_gm.Player.FrenzyTimer > 0f) pu += $"[FRENESI {Mathf.CeilToInt(_gm.Player.FrenzyTimer)}s]";
            _hudPowerupsText.text = pu;

            float f01 = Mathf.Clamp01(_gm.Player.Fury / 100f);
            _furyFillImg.GetComponent<RectTransform>().anchorMax = new Vector2(f01, 1f);
            bool ready = _gm.Player.IsDashReady;
            _dashBtn.interactable = ready;
            _furyFillImg.color = ready ? DinoPalette.AmberGold : DinoPalette.AccentOrange;
            _furyLabelText.text = _gm.Player.DashTimer > 0f ? "INVESTIDA!"
                : ready ? "⚡ INVESTIDA!" : $"FÚRIA {Mathf.FloorToInt(_gm.Player.Fury)}%";
        }

        public void SpawnFloatingCallout(Vector3 worldPos, string text, Color color)
        {
            if (_floaterContainer == null) return;
            var lbl = MakeText("Callout", _floaterContainer, text, 28, color, Vector2.zero, new Vector2(520f, 48f), FontStyles.Bold);
            _floaters.Add(new FloatingItem { Label = lbl, WorldPos = worldPos, Life = 1.05f, MaxLife = 1.05f });
        }

        private void TriggerFadeFlash() { _fadeAlpha = 0.55f; _fadeTarget = 0f; }

        private void Update()
        {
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

            Camera cam = UICamera != null ? UICamera : Camera.main;
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                f.Life -= udt;
                f.WorldPos += Vector3.up * (1.8f * udt);
                if (f.Life <= 0f || f.Label == null)
                {
                    if (f.Label != null) Destroy(f.Label.gameObject);
                    _floaters.RemoveAt(i);
                    continue;
                }
                if (cam != null)
                {
                    Vector3 sp = cam.WorldToScreenPoint(f.WorldPos);
                    if (sp.z > 0f)
                    {
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(_floaterContainer, sp, cam, out Vector2 lp);
                        f.Label.rectTransform.anchoredPosition = lp;
                    }
                }
                Color c = f.Label.color;
                c.a = Mathf.Clamp01(f.Life / f.MaxLife);
                f.Label.color = c;
            }
        }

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
            tmp.raycastTarget = false;
            return tmp;
        }

        private Button MakeButton(string name, Transform parent, string label, Color bgColor, Color txtColor, Vector2 pos, Vector2 size, float fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var rt = MakePanel(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, bgColor);
            rt.anchoredPosition = pos;
            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);
            MakeText("Label", rt, label, fontSize, txtColor, Vector2.zero, size - new Vector2(14f, 6f), FontStyles.Bold);
            return btn;
        }

        private Slider MakeSlider(string name, Transform parent, Vector2 pos, Vector2 size, float initialVal, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var rt = MakePanel(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, DinoPalette.UiDeepNight);
            rt.anchoredPosition = pos;
            var slider = rt.gameObject.AddComponent<Slider>();
            var fillArea = MakeRect("FillArea", rt, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            var fill = MakeRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.sprite = _roundedSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = DinoPalette.AmberGold;
            slider.fillRect = fill;
            var handleArea = MakeRect("HandleArea", rt, Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));
            var handle = MakePanel("Handle", handleArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28f, 38f), DinoPalette.AmberBright);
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
