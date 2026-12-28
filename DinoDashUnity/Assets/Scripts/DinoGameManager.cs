using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

namespace DinoDash
{
    /// <summary>
    /// Single unified run-state owner (Title -> Playing -> Paused -> Ended),
    /// scoring/combo/shockwave director, and Cinemachine 3.x reactive 2.5D camera feel controller.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class DinoGameManager : MonoBehaviour
    {
        public static DinoGameManager Instance { get; private set; }

        [Header("Core Systems (Wired by Scene Builder)")]
        public DinoPlayerController Player;
        public DinoWorldManager World;
        public DinoUIManager UI;
        public CinemachineCamera GameplayCamera;
        public CinemachineImpulseSource ImpulseSource;
        public Transform CameraFollowTarget;

        // Public observable run state
        public GameState State { get; private set; } = GameState.Title;
        public float WorldSpeed { get; private set; } = 12f;
        public float Distance { get; private set; }
        public float Score { get; private set; }
        public int RunAmber { get; private set; }
        public int SmashedCount { get; private set; }
        public int Combo { get; private set; }
        public float ShockwaveTension { get; private set; } // 0 = safe, 1 = engulfed!
        public string LastGameOverReason { get; private set; } = "";
        public bool LastRunWasRecord { get; private set; }

        private float _comboTimer;
        private float _hitstopTimer;
        private float _titleOrbitTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (Player != null) Player.Initialize(this);
            if (World != null) World.Initialize(this);
            if (UI != null) UI.Initialize(this);

            EnterTitle();
        }

        public void EnterTitle()
        {
            Time.timeScale = 1f;
            State = GameState.Title;
            DinoAudioManager.Instance?.SetPausedDuck(false);
            DinoAudioManager.Instance?.SetTensionPitch(0f);

            Distance = 0f;
            Score = 0f;
            RunAmber = 0;
            SmashedCount = 0;
            Combo = 0;
            ShockwaveTension = 0f;

            Player?.ResetForRun(false);
            World?.ResetWorld();
            UI?.ShowTitle();
        }

        public void StartRun()
        {
            Time.timeScale = 1f;
            State = GameState.Playing;
            DinoAudioManager.Instance?.PlayUiClick();
            DinoAudioManager.Instance?.SetPausedDuck(false);

            Distance = 0f;
            Score = 0f;
            RunAmber = 0;
            SmashedCount = 0;
            Combo = 0;
            _comboTimer = 0f;
            ShockwaveTension = 0.08f;
            LastRunWasRecord = false;
            WorldSpeed = 12.2f * (Player != null ? Player.ActiveSpec.SpeedMult : 1f);

            Player?.ResetForRun(true);
            World?.ResetWorld();
            UI?.ShowPlaying();
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                Time.timeScale = 0f;
                DinoAudioManager.Instance?.PlayUiClick();
                DinoAudioManager.Instance?.SetPausedDuck(true);
                UI?.ShowPaused();
            }
            else if (State == GameState.Paused)
            {
                State = GameState.Playing;
                Time.timeScale = 1f;
                DinoAudioManager.Instance?.PlayUiClick();
                DinoAudioManager.Instance?.SetPausedDuck(false);
                UI?.ShowPlaying();
            }
        }

        public void SelectDino(int index)
        {
            DinoAudioManager.Instance?.PlayUiClick();
            Player?.SelectDino(index);
            UI?.RefreshTitleStats();
        }

        public void CycleSkin()
        {
            DinoAudioManager.Instance?.PlayUiClick();
            Player?.CycleSkin();
            UI?.RefreshTitleStats();
        }

        private void Update()
        {
            // Handle brief tactile hitstop on heavy rock smash
            if (_hitstopTimer > 0f)
            {
                _hitstopTimer -= Time.unscaledDeltaTime;
                if (_hitstopTimer <= 0f && State == GameState.Playing)
                    Time.timeScale = 1f;
                return;
            }

            // Desktop keyboard shortcuts for instant Start / Retry / Resume
            var kb = Keyboard.current;
            if (kb != null)
            {
                if ((State == GameState.Title || State == GameState.Ended) && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    StartRun();
                    return;
                }
                if (State == GameState.Paused && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
                {
                    TogglePause();
                    return;
                }
            }

            float dt = Time.deltaTime;
            UpdateCameraRig(dt);

            if (State == GameState.Title)
            {
                World?.TickWorld(dt, 2.2f, false);
                return;
            }

            if (State != GameState.Playing) return;

            var spec = Player.ActiveSpec;
            float baseSpeed = Mathf.Min(23.5f, (12.2f + Distance * 0.0065f) * spec.SpeedMult);
            float boost = Player.FrenzyTimer > 0f ? 1.38f : Player.DashTimer > 0f ? 1.52f : 1.0f;
            WorldSpeed = Mathf.Lerp(WorldSpeed, baseSpeed * boost, dt * 4.5f);

            float deltaMeters = WorldSpeed * dt * 1.15f;
            Distance += deltaMeters;
            float mult = Mathf.Max(1, Mathf.Min(8, 1 + Combo / 3));
            Score += deltaMeters * (Player.FrenzyTimer > 0f ? 4f : 2f) * (1f + (mult - 1) * 0.25f);

            // Shockwave tension slowly relaxes when running cleanly
            ShockwaveTension = Mathf.Max(0.05f, ShockwaveTension - dt * 0.035f);
            DinoAudioManager.Instance?.SetTensionPitch(ShockwaveTension);

            if (_comboTimer > 0f)
            {
                _comboTimer -= dt;
                if (_comboTimer <= 0f) Combo = 0;
            }

            World?.TickWorld(dt, WorldSpeed, true);
            UI?.UpdateHud();
        }

        private void UpdateCameraRig(float dt)
        {
            if (CameraFollowTarget == null || GameplayCamera == null) return;

            if (State == GameState.Title)
            {
                _titleOrbitTime += dt;
                // Scenic live 2.5D Hangar framing: hero stands fully visible in center-left showcase space above bottom dock
                float driftX = Mathf.Sin(_titleOrbitTime * 0.45f) * 0.35f;
                float driftY = Mathf.Cos(_titleOrbitTime * 0.35f) * 0.10f;
                CameraFollowTarget.position = Vector3.Lerp(CameraFollowTarget.position, new Vector3(0.45f + driftX, 0.72f + driftY, 0f), dt * 4f);
                GameplayCamera.Lens.FieldOfView = Mathf.Lerp(GameplayCamera.Lens.FieldOfView, 40f, dt * 4f);
                GameplayCamera.Lens.Dutch = Mathf.Lerp(GameplayCamera.Lens.Dutch, 0f, dt * 6f);
            }
            else if (State == GameState.Playing && Player != null)
            {
                // Look-ahead right along the 2.5D track + smooth vertical tracking on High Road platforms
                float targetY = 1.95f + Mathf.Clamp(Player.VerticalY * 0.55f, 0f, 2.4f);
                float targetX = 3.85f + (Player.IsSmashing ? 1.1f : 0f);
                CameraFollowTarget.position = Vector3.Lerp(CameraFollowTarget.position, new Vector3(targetX, targetY, 0f), dt * 6.5f);

                float targetFov = 48f + Mathf.Clamp((WorldSpeed - 12f) * 0.55f, 0f, 7f) + (Player.VerticalY > 1.8f ? 3.5f : 0f);
                GameplayCamera.Lens.FieldOfView = Mathf.Lerp(GameplayCamera.Lens.FieldOfView, targetFov, dt * 4f);

                float targetDutch = Player.IsSmashing ? -2.4f : 0f;
                GameplayCamera.Lens.Dutch = Mathf.Lerp(GameplayCamera.Lens.Dutch, targetDutch, dt * 8f);
            }
        }

        public void TriggerShake(float force = 0.28f)
        {
            if (ImpulseSource != null)
                ImpulseSource.GenerateImpulse(force);
        }

        private void TriggerHitstop(float seconds)
        {
            if (State != GameState.Playing) return;
            _hitstopTimer = seconds;
            Time.timeScale = 0.05f;
        }

        public void SpawnCallout(Vector3 worldPos, string text, Color color)
        {
            UI?.SpawnFloatingCallout(worldPos, text, color);
        }

        public void OnDashActivated()
        {
            ShockwaveTension = Mathf.Max(0f, ShockwaveTension - 0.35f);
            TriggerShake(0.32f);
            SpawnCallout(Player.transform.position + Vector3.up * 2.2f, "INVESTIDA!", DinoPalette.AmberGold);
        }

        public void OnShieldSaved()
        {
            TriggerShake(0.40f);
            SpawnCallout(Player.transform.position + Vector3.up * 2.2f, "ESCUDO SALVOU!", DinoPalette.ShieldCyan);
        }

        public void OnPlayerTripped(Vector3 pos)
        {
            Combo = 0;
            ShockwaveTension = Mathf.Min(1f, ShockwaveTension + 0.44f);
            WorldSpeed = Mathf.Max(9.5f, WorldSpeed * 0.72f);
            TriggerShake(0.28f);
            SpawnCallout(pos + Vector3.up * 1.4f, "TROPEÇO! A ONDA AVANÇA!", DinoPalette.AccentOrange);
        }

        public void OnObstacleSmashed(Vector3 pos, bool fromSlamBounce)
        {
            int bonus = Player.ActiveSpec.SmashBonus + (fromSlamBounce ? 40 : 0);
            Score += bonus;
            SmashedCount++;
            ShockwaveTension = Mathf.Max(0f, ShockwaveTension - 0.12f);
            Player.AddFury(fromSlamBounce ? 22f : 8f);
            Player.EmitBurst(DinoPalette.AmberGold, 18);
            DinoAudioManager.Instance?.PlaySmash();
            TriggerShake(0.34f);
            TriggerHitstop(0.032f);
            SpawnCallout(pos + Vector3.up * 1.6f, fromSlamBounce ? $"QUIQUE SÍSMICO +{bonus}!" : $"SMASH +{bonus}!", DinoPalette.AmberBright);
        }

        public void OnCloseCall(Vector3 pos)
        {
            Combo = Mathf.Min(24, Combo + 1);
            _comboTimer = 2.6f;
            Score += 35;
            Player.AddFury(15f);
            ShockwaveTension = Mathf.Max(0f, ShockwaveTension - 0.08f);
            DinoAudioManager.Instance?.PlayCloseCall();
            SpawnCallout(pos, "ESQUIVA PERFEITA!", DinoPalette.AmberBright);
        }

        public void OnCollectiblePicked(CollectibleKind kind, Vector3 pos)
        {
            if (kind == CollectibleKind.Amber)
            {
                Combo = Mathf.Min(24, Combo + 1);
                _comboTimer = 2.6f;
                RunAmber += 1;
                Score += 20 + Combo * 4;
                Player.AddFury(8f);
                Player.EmitBurst(DinoPalette.AmberGold, 7);
                DinoAudioManager.Instance?.PlayAmber(Combo);
                if (Combo >= 5 && Combo % 5 == 0)
                    SpawnCallout(pos + Vector3.up * 0.9f, $"COMBO x{Combo}!", DinoPalette.AmberGold);
            }
            else if (kind == CollectibleKind.RareEgg)
            {
                Combo = Mathf.Min(24, Combo + 2);
                _comboTimer = 3.0f;
                RunAmber += 5;
                Score += 150;
                Player.AddFury(25f);
                Player.EmitBurst(DinoPalette.AmberBright, 16);
                DinoAudioManager.Instance?.PlayEgg();
                SpawnCallout(pos + Vector3.up * 1.1f, "OVO RARO +150!", DinoPalette.AmberBright);
            }
            else if (kind == CollectibleKind.PowerMagnet)
            {
                DinoAudioManager.Instance?.PlayPowerup();
                Player.GrantMagnet(7.5f);
            }
            else if (kind == CollectibleKind.PowerShield)
            {
                DinoAudioManager.Instance?.PlayPowerup();
                Player.GrantShield(true);
            }
            else if (kind == CollectibleKind.PowerFrenzy)
            {
                DinoAudioManager.Instance?.PlayPowerup();
                Player.GrantFrenzy(5.0f);
            }
        }

        public void OnBiomeChanged(int newBiomeIdx)
        {
            DinoAudioManager.Instance?.PlayBiome();
            SpawnCallout(new Vector3(0f, 3.6f, 0f), DinoPalette.Biomes[newBiomeIdx].Name, DinoPalette.AmberBright);
            if (Player != null && Player.ActiveSpec.RegenShieldOnBiome && !Player.HasShield)
                Player.GrantShield(true);
        }

        public void OnBossChaseSurvived(BossKind boss)
        {
            int bonus = boss == BossKind.Quetzalcoatlus ? 650 : boss == BossKind.ColossoEruption ? 800 : 500;
            Score += bonus;
            Player?.AddFury(50f);
            ShockwaveTension = 0.05f;
            DinoAudioManager.Instance?.PlayBiome();
            string msg = boss == BossKind.Quetzalcoatlus ? $"QUETZALCOATLUS DERROTADO! +{bonus}"
                : boss == BossKind.ColossoEruption ? $"ERUPÇÃO SUPERADA! +{bonus}"
                : $"APEX ALPHA DERROTADO! +{bonus}";
            SpawnCallout(new Vector3(0f, 3.5f, 0f), msg, DinoPalette.AmberGold);
        }

        public void TriggerGameOver(ObstacleKind hitKind)
        {
            State = GameState.Ended;
            Time.timeScale = 1f;
            DinoAudioManager.Instance?.PlayGameOver();
            DinoAudioManager.Instance?.SetTensionPitch(0f);
            TriggerShake(0.55f);
            Player?.EmitBurst(DinoPalette.FrenzyFlame, 26);

            LastGameOverReason = hitKind switch
            {
                ObstacleKind.Log => "Tropeçou no tronco e a onda de choque alcançou você!",
                ObstacleKind.Boulder => "Colidiu com uma rocha jurássica!",
                ObstacleKind.RockPillar => "Bateu no pilar de rocha!",
                ObstacleKind.Pterodactyl => "Interceptado por um predador aéreo!",
                ObstacleKind.Meteor => "Atingido por um fragmento do meteoro!",
                ObstacleKind.LavaGeyser => "Queimado por um gêiser de lava!",
                _ => "A onda de choque alcançou você!"
            };

            int finalScore = Mathf.FloorToInt(Score);
            int finalDist = Mathf.FloorToInt(Distance);
            LastRunWasRecord = finalScore > DinoSaveSystem.BestScore;
            if (LastRunWasRecord) DinoSaveSystem.BestScore = finalScore;
            if (finalDist > DinoSaveSystem.BestDistance) DinoSaveSystem.BestDistance = finalDist;
            DinoSaveSystem.TotalAmber += RunAmber;

            UI?.ShowGameOver();
        }
    }
}
