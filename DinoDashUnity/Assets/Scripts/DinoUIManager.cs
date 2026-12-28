using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace DinoDash
{
    /// <summary>
    /// Complete mobile-first uGUI + TMP shell built on a ScreenSpaceCamera Canvas
    /// (ensures UI renders cleanly in every capture path and adheres 100% to DinoPalette).
    /// </summary>
    public class DinoUIManager : MonoBehaviour
    {
        public Canvas MainCanvas;
        public Camera UICamera;

        private DinoGameManager _gm;
        private Sprite _roundedSprite;

        // Screens
        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _pausePanel;
        private GameObject _gameOverPanel;
        private GameObject _touchBar;
        private Image _fadeOverlay;

        // Title UI refs
        private TMP_Text _titlePromptText;
        private TMP_Text _menuBestText;
        private TMP_Text _menuAmberText;
        private TMP_Text _skinBtnLabel;
        private readonly Image[] _dinoCardBgs = new Image[5];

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

        // Pause / Settings refs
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

        // Transition & floating callouts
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
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - d + 0.5f);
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

            // Ensure EventSystem exists for InputSystem UI clicks
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            // Clear old runtime UI children if re-initialized
            for (int i = MainCanvas.transform.childCount - 1; i >= 0; i--)
                Destroy(MainCanvas.transform.GetChild(i).gameObject);

            RectTransform root = MainCanvas.GetComponent<RectTransform>();

            // Floating callouts layer
            var flGo = MakeRect("Floaters", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _floaterContainer = flGo;

            BuildTitleScreen(root);
            BuildHudScreen(root);
            BuildPauseScreen(root);
            BuildGameOverScreen(root);

            // Transition fade scrim (palette deepest night, never pure harsh black)
            var fadeRt = MakeRect("FadeOverlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _fadeOverlay = fadeRt.gameObject.AddComponent<Image>();
            _fadeOverlay.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0f);
            _fadeOverlay.raycastTarget = false;
        }

        private void BuildTitleScreen(RectTransform root)
        {
            _titlePanel = MakeRect("TitlePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            // Subtle top-to-bottom dark vignette framing the live 2.5D Jurassic world
            var topCard = MakePanel("TitleHeader", _titlePanel.transform, new Vector2(0.5f, 0.87f), new Vector2(0.5f, 0.87f), new Vector2(640f, 185f), new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.72f));
            MakeText("Eyebrow", topCard, "RUNNER 2.5D CINEMATOGRÁFICO", 20, DinoPalette.AmberGold, new Vector2(0f, 62f), new Vector2(560f, 30f), FontStyles.Bold);
            MakeText("GameTitle", topCard, "DINO DASH", 74, DinoPalette.AmberBright, new Vector2(0f, 6f), new Vector2(600f, 82f), FontStyles.Bold);
            MakeText("Subtitle", topCard, "FUGA DO METEORO", 26, DinoPalette.UiTextLight, new Vector2(0f, -52f), new Vector2(520f, 36f), FontStyles.Bold);

            // Records bar
            var recBar = MakePanel("RecordsBar", _titlePanel.transform, new Vector2(0.5f, 0.74f), new Vector2(0.5f, 0.74f), new Vector2(520f, 64f), DinoPalette.UiPill);
            _menuBestText = MakeText("BestScore", recBar, "RECORDE: 0", 24, DinoPalette.UiTextLight, new Vector2(-125f, 0f), new Vector2(240f, 44f), FontStyles.Bold);
            _menuAmberText = MakeText("TotalAmber", recBar, "ÂMBAR: 0", 24, DinoPalette.AmberGold, new Vector2(125f, 0f), new Vector2(240f, 44f), FontStyles.Bold);

            // Compact Bottom Character Selector (All 5 Playable Dinos!) + Skin Toggle + Play CTA
            var bottomDock = MakePanel("BottomDock", _titlePanel.transform, new Vector2(0.5f, 0.17f), new Vector2(0.5f, 0.17f), new Vector2(1010f, 290f), DinoPalette.UiPanel);
            MakeText("ChooseLabel", bottomDock, "ESCOLHA SEU DINOSSAURO (5 ESPÉCIES)", 18, DinoPalette.UiTextMuted, new Vector2(0f, 122f), new Vector2(640f, 26f), FontStyles.Bold);

            for (int i = 0; i < DinoPalette.Dinos.Length; i++)
            {
                int idx = i;
                var spec = DinoPalette.Dinos[i];
                float xPos = (i - 2) * 194f;
                var cardRt = MakePanel($"DinoCard_{spec.Name}", bottomDock, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(182f, 114f), DinoPalette.UiCard);
                cardRt.anchoredPosition = new Vector2(xPos, 42f);
                _dinoCardBgs[i] = cardRt.GetComponent<Image>();

                var btn = cardRt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => _gm.SelectDino(idx));

                MakeText("Name", cardRt, spec.Name.ToUpper(), 24, spec.PrimaryColor, new Vector2(0f, 32f), new Vector2(170f, 32f), FontStyles.Bold);
                MakeText("Role", cardRt, spec.Role, 13, DinoPalette.AmberGold, new Vector2(0f, 4f), new Vector2(170f, 20f), FontStyles.Bold);
                MakeText("Perk", cardRt, spec.Perk, 13, DinoPalette.UiTextMuted, new Vector2(0f, -26f), new Vector2(172f, 36f), FontStyles.Normal);
            }

            // Skin Cycle Button + Primary CORRER AGORA CTA side-by-side
            var skinBtn = MakeButton("SkinBtn", bottomDock, "SKIN: CLÁSSICO", DinoPalette.UiCard, DinoPalette.AmberBright, new Vector2(-265f, -66f), new Vector2(280f, 68f), 22, () => _gm.CycleSkin());
            _skinBtnLabel = skinBtn.GetComponentInChildren<TMP_Text>();
            MakeButton("PlayBtn", bottomDock, "CORRER AGORA", DinoPalette.AmberGold, DinoPalette.UiTextDark, new Vector2(145f, -66f), new Vector2(490f, 68f), 32, () => _gm.StartRun());
            _titlePromptText = MakeText("ControlsHint", bottomDock, "ESPAÇO / TOQUE: PULAR (x2 / PLANAR)  •  ↓: DESLIZAR / SLAM  •  SHIFT / →: INVESTIDA", 16, DinoPalette.UiTextMuted, new Vector2(0f, -120f), new Vector2(960f, 26f), FontStyles.Bold);
        }

        private void BuildHudScreen(RectTransform root)
        {
            _hudPanel = MakeRect("HudPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            // Top-left score + stats pill
            var leftPill = MakePanel("ScorePill", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(290f, 118f), DinoPalette.UiPill);
            leftPill.pivot = new Vector2(0f, 1f);
            leftPill.anchoredPosition = new Vector2(34f, -34f);
            _hudScoreText = MakeText("ScoreVal", leftPill, "0", 46, DinoPalette.UiTextLight, new Vector2(0f, 18f), new Vector2(260f, 54f), FontStyles.Bold, TextAlignmentOptions.Left);
            _hudDistText = MakeText("DistVal", leftPill, "0m", 24, DinoPalette.UiTextMuted, new Vector2(-60f, -32f), new Vector2(120f, 34f), FontStyles.Bold, TextAlignmentOptions.Left);
            _hudAmberText = MakeText("AmberVal", leftPill, "◆ 0", 24, DinoPalette.AmberGold, new Vector2(68f, -32f), new Vector2(130f, 34f), FontStyles.Bold, TextAlignmentOptions.Right);

            // Combo chip under score
            var comboRt = MakePanel("ComboChip", _hudPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, 44f), DinoPalette.AccentOrange);
            comboRt.pivot = new Vector2(0f, 1f);
            comboRt.anchoredPosition = new Vector2(34f, -162f);
            _hudComboText = MakeText("ComboTxt", comboRt, "COMBO x2", 22, DinoPalette.UiTextDark, Vector2.zero, new Vector2(140f, 38f), FontStyles.Bold);
            _hudComboObj = comboRt.gameObject;
            _hudComboObj.SetActive(false);

            // Top-center Biome Pill + Powerups strip
            var biomePill = MakePanel("BiomePill", _hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(340f, 52f), DinoPalette.UiPill);
            biomePill.pivot = new Vector2(0.5f, 1f);
            biomePill.anchoredPosition = new Vector2(0f, -34f);
            _hudBiomeText = MakeText("BiomeTxt", biomePill, "SELVA JURÁSSICA", 22, DinoPalette.AmberBright, Vector2.zero, new Vector2(320f, 40f), FontStyles.Bold);

            _hudPowerupsText = MakeText("PowerupsStrip", _hudPanel.transform, "", 24, DinoPalette.ShieldCyan, new Vector2(0f, -106f), new Vector2(460f, 40f), FontStyles.Bold);
            var puRt = _hudPowerupsText.GetComponent<RectTransform>();
            puRt.anchorMin = new Vector2(0.5f, 1f);
            puRt.anchorMax = new Vector2(0.5f, 1f);
            puRt.anchoredPosition = new Vector2(0f, -110f);

            // Top-right Mute & Pause buttons
            var pauseBtn = MakeButton("PauseBtn", _hudPanel.transform, "||", DinoPalette.UiPill, DinoPalette.UiTextLight, new Vector2(-34f, -34f), new Vector2(76f, 76f), 28, () => _gm.TogglePause());
            var pRt = pauseBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 1f); pRt.anchorMax = new Vector2(1f, 1f); pRt.pivot = new Vector2(1f, 1f);
            pRt.anchoredPosition = new Vector2(-34f, -34f);

            var muteBtn = MakeButton("MuteBtn", _hudPanel.transform, "SOM", DinoPalette.UiPill, DinoPalette.UiTextLight, new Vector2(-122f, -34f), new Vector2(88f, 76f), 20, () =>
            {
                DinoAudioManager.Instance?.ToggleMute();
                UpdateMuteLabel();
            });
            var mRt = muteBtn.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(1f, 1f); mRt.anchorMax = new Vector2(1f, 1f); mRt.pivot = new Vector2(1f, 1f);
            mRt.anchoredPosition = new Vector2(-122f, -34f);
            _muteBtnLabel = muteBtn.GetComponentInChildren<TMP_Text>();

            // Bottom Thumb Controls Bar (Slide | Fury Dash | Jump)
            _touchBar = MakeRect("TouchControlsBar", _hudPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-460f, 24f), new Vector2(460f, 134f)).gameObject;

            var slideBtn = MakeButton("BtnSlide", _touchBar.transform, "▼ DESLIZAR", DinoPalette.UiPill, DinoPalette.UiTextLight, new Vector2(-300f, 0f), new Vector2(260f, 96f), 24, null);
            AddPointerDownUp(slideBtn.gameObject, () => _gm.Player.RequestSlideOrFastFall(true), () => _gm.Player.ReleaseSlideHold());

            // Fury Dash Gauge Button
            var dashRt = MakePanel("BtnDash", _touchBar.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300f, 96f), DinoPalette.UiPill);
            dashRt.anchoredPosition = Vector2.zero;
            var fillRt = MakeRect("FuryFill", dashRt, Vector2.zero, new Vector2(0f, 1f), new Vector2(4f, 4f), new Vector2(-4f, -4f));
            _furyFillImg = fillRt.gameObject.AddComponent<Image>();
            _furyFillImg.sprite = _roundedSprite;
            _furyFillImg.type = Image.Type.Sliced;
            _furyFillImg.color = DinoPalette.AccentOrange;
            _furyLabelText = MakeText("FuryLbl", dashRt, "FÚRIA 0%", 24, DinoPalette.UiTextLight, Vector2.zero, new Vector2(280f, 50f), FontStyles.Bold);
            _dashBtn = dashRt.gameObject.AddComponent<Button>();
            _dashBtn.onClick.AddListener(() => _gm.Player.RequestDash());

            var jumpBtn = MakeButton("BtnJump", _touchBar.transform, "▲ PULAR", DinoPalette.UiPill, DinoPalette.AmberBright, new Vector2(300f, 0f), new Vector2(260f, 96f), 24, null);
            AddPointerDownUp(jumpBtn.gameObject, () => _gm.Player.RequestJump(true), () => _gm.Player.ReleaseJumpHold());
        }

        private void BuildPauseScreen(RectTransform root)
        {
            _pausePanel = MakeRect("PausePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _pausePanel.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.72f);

            var card = MakePanel("PauseCard", _pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600f, 640f), DinoPalette.UiPanel);
            MakeText("PauseTitle", card, "PAUSADO", 52, DinoPalette.AmberBright, new Vector2(0f, 245f), new Vector2(520f, 66f), FontStyles.Bold);

            // Settings Sliders bound to DinoAudioManager (craft-game-floors audio/shell contract)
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
            MakeButton("RestartBtn", card, "REINICIAR", DinoPalette.UiCard, DinoPalette.UiTextLight, new Vector2(0f, -182f), new Vector2(460f, 68f), 26, () => _gm.StartRun());
            MakeButton("TitleBtn", card, "TROCAR DINOSSAURO", DinoPalette.UiPill, DinoPalette.UiTextMuted, new Vector2(0f, -264f), new Vector2(460f, 60f), 22, () => _gm.EnterTitle());
        }

        private void BuildGameOverScreen(RectTransform root)
        {
            _gameOverPanel = MakeRect("GameOverPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var dim = _gameOverPanel.AddComponent<Image>();
            dim.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, 0.76f);

            var card = MakePanel("GameOverCard", _gameOverPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(640f, 680f), DinoPalette.UiPanel);

            var recBadge = MakePanel("NewRecordBadge", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300f, 44f), DinoPalette.AmberGold);
            recBadge.anchoredPosition = new Vector2(0f, 275f);
            MakeText("NewRecTxt", recBadge, "★ NOVO RECORDE! ★", 22, DinoPalette.UiTextDark, Vector2.zero, new Vector2(280f, 38f), FontStyles.Bold);
            _newRecordObj = recBadge.gameObject;

            MakeText("GoTitle", card, "EXTINÇÃO!", 58, DinoPalette.FrenzyFlame, new Vector2(0f, 206f), new Vector2(560f, 70f), FontStyles.Bold);
            _goReasonText = MakeText("GoReason", card, "A onda de choque alcançou você.", 22, DinoPalette.UiTextMuted, new Vector2(0f, 146f), new Vector2(560f, 46f), FontStyles.Normal);

            // 2x2 Summary boxes
            _goScoreText = MakeSummaryBox(card, "PONTUAÇÃO", new Vector2(-140f, 48f), DinoPalette.UiTextLight);
            _goDistText = MakeSummaryBox(card, "DISTÂNCIA", new Vector2(140f, 48f), DinoPalette.UiTextLight);
            _goAmberText = MakeSummaryBox(card, "ÂMBARES", new Vector2(-140f, -68f), DinoPalette.AmberGold);
            _goSmashedText = MakeSummaryBox(card, "ESMAGADOS", new Vector2(140f, -68f), DinoPalette.AccentOrange);

            MakeButton("RetryBtn", card, "CORRER DE NOVO", DinoPalette.AmberGold, DinoPalette.UiTextDark, new Vector2(0f, -186f), new Vector2(490f, 82f), 32, () => _gm.StartRun());
            MakeButton("GoMenuBtn", card, "TROCAR DINOSSAURO", DinoPalette.UiCard, DinoPalette.UiTextLight, new Vector2(0f, -278f), new Vector2(490f, 66f), 24, () => _gm.EnterTitle());
        }

        private TMP_Text MakeSummaryBox(Transform parent, string label, Vector2 pos, Color valColor)
        {
            var box = MakePanel($"Box_{label}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(256f, 98f), DinoPalette.UiCard);
            box.anchoredPosition = pos;
            MakeText("Lbl", box, label, 18, DinoPalette.UiTextMuted, new Vector2(0f, 24f), new Vector2(230f, 26f), FontStyles.Bold);
            return MakeText("Val", box, "0", 36, valColor, new Vector2(0f, -16f), new Vector2(230f, 46f), FontStyles.Bold);
        }

        public void ShowTitle()
        {
            TriggerFadeFlash();
            _titlePanel.SetActive(true);
            _hudPanel.SetActive(false);
            _pausePanel.SetActive(false);
            _gameOverPanel.SetActive(false);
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
        }

        public void RefreshTitleStats()
        {
            if (_menuBestText != null) _menuBestText.text = $"RECORDE: {DinoSaveSystem.BestScore:N0}";
            if (_menuAmberText != null) _menuAmberText.text = $"ÂMBAR: {DinoSaveSystem.TotalAmber:N0}";
            int sel = _gm != null && _gm.Player != null ? _gm.Player.SelectedDinoIndex : DinoSaveSystem.SelectedDino;
            for (int i = 0; i < _dinoCardBgs.Length; i++)
            {
                if (_dinoCardBgs[i] != null)
                    _dinoCardBgs[i].color = (i == sel) ? DinoPalette.UiCardSelected : DinoPalette.UiCard;
            }
            if (_skinBtnLabel != null)
            {
                int sk = _gm != null && _gm.Player != null ? (int)_gm.Player.SelectedSkin : DinoSaveSystem.SelectedSkin;
                _skinBtnLabel.text = $"SKIN: {DinoPalette.SkinNames[Mathf.Clamp(sk, 0, DinoPalette.SkinNames.Length - 1)]}";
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
            var fillRt = _furyFillImg.GetComponent<RectTransform>();
            fillRt.anchorMax = new Vector2(f01, 1f);
            bool ready = _gm.Player.IsDashReady;
            _dashBtn.interactable = ready;
            _furyFillImg.color = ready ? DinoPalette.AmberGold : DinoPalette.AccentOrange;
            _furyLabelText.text = _gm.Player.DashTimer > 0f ? "INVESTIDA!"
                : ready ? "⚡ INVESTIDA!" : $"FÚRIA {Mathf.FloorToInt(_gm.Player.Fury)}%";
        }

        public void SpawnFloatingCallout(Vector3 worldPos, string text, Color color)
        {
            if (_floaterContainer == null) return;
            var lbl = MakeText("Callout", _floaterContainer, text, 30, color, Vector2.zero, new Vector2(460f, 50f), FontStyles.Bold);
            _floaters.Add(new FloatingItem { Label = lbl, WorldPos = worldPos, Life = 1.0f, MaxLife = 1.0f });
        }

        private void TriggerFadeFlash()
        {
            _fadeAlpha = 0.55f;
            _fadeTarget = 0f;
        }

        private void Update()
        {
            float udt = Time.unscaledDeltaTime;

            // Smooth 0.3s unscaled screen transition fade
            if (_fadeOverlay != null && Mathf.Abs(_fadeAlpha - _fadeTarget) > 0.005f)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, _fadeTarget, udt * 2.2f);
                _fadeOverlay.color = new Color(DinoPalette.UiDeepNight.r, DinoPalette.UiDeepNight.g, DinoPalette.UiDeepNight.b, _fadeAlpha);
            }

            // Pulse title prompt on unscaled time
            if (_titlePromptText != null && _titlePanel != null && _titlePanel.activeSelf)
            {
                float a = 0.58f + 0.42f * Mathf.Sin(Time.unscaledTime * 3.8f);
                Color c = DinoPalette.UiTextMuted;
                c.a = a;
                _titlePromptText.color = c;
            }

            // Animate floating world-to-screen callouts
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
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_floaterContainer, sp, cam, out Vector2 lp);
                    f.Label.rectTransform.anchoredPosition = lp;
                }
                Color c = f.Label.color;
                c.a = Mathf.Clamp01(f.Life / f.MaxLife);
                f.Label.color = c;
            }
        }

        // --- Styled UI Factory Helpers ---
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
            MakeText("Label", rt, label, fontSize, txtColor, Vector2.zero, size - new Vector2(16f, 8f), FontStyles.Bold);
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
