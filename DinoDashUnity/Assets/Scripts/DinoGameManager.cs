using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

namespace DinoDash
{
    /// <summary>
    /// Unified State Machine (Title, Playing, Paused, Ended), Daily Challenge Seed,
    /// Mission Tracker, 1x Revive / 2x Amber, and Subway Surfers Behind-the-Dino Cinemachine 3.x Rig!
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
        public CinemachineFollow CameraFollow;
        public CinemachineImpulseSource ImpulseSource;
        public Transform CameraFollowTarget;

        [Header("Data-Driven ScriptableObjects (CONCEPT.md Section 12)")]
        public DinoProfileSO[] DinoProfiles;
        public BiomeConfigSO[] BiomeConfigs;
        public MissionSO[] DailyMissions;

        public GameState State { get; private set; } = GameState.Title;
        public bool IsDailyChallengeRun { get; private set; }
        public float WorldSpeed { get; private set; } = 15f;
        public float Distance { get; private set; }
        public float Score { get; private set; }
        public int RunAmber { get; private set; }
        public int RunAmberBonus { get; private set; }
        public int RunEggs { get; private set; }
        public int SmashedCount { get; private set; }
        public int Combo { get; private set; }
        public float ShockwaveTension { get; private set; }
        public string LastGameOverReason { get; private set; } = "";
        public bool LastRunWasRecord { get; private set; }
        public bool ReviveUsedThisRun { get; private set; }
        public bool DoubleAmberClaimed { get; private set; }

        private float _comboTimer;
        private float _hitstopTimer;
        private float _titleOrbitTime;
        private float _runSeconds;
        private int _maxRunCombo;
        private int _runPowerups;
        private int _runAmberPickups, _runMagnet, _runFrenzy;
        private int _creditedDist, _creditedAmber, _creditedSmashed, _creditedPowerups;
        private int _creditedPickups, _creditedMagnet, _creditedFrenzy;
        private bool _runRecorded;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            DinoSaveSystem.EnsureCollectionProgress();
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

            // Ensure selected dino is an unlocked one when returning to menu
            if (!DinoSaveSystem.IsDinoUnlocked(Player.SelectedDinoIndex))
                Player.SelectDino(DinoSaveSystem.SelectedDino);

            Distance = 0f;
            Score = 0f;
            RunAmber = 0;
            RunAmberBonus = 0;
            RunEggs = 0;
            SmashedCount = 0;
            Combo = 0;
            ShockwaveTension = 0f;

            Player?.ResetForRun(false);
            World?.ResetWorld(false);
            UI?.ShowTitle();
        }

        public void StartRun(bool dailyChallenge = false)
        {
            if (!DinoSaveSystem.IsDinoUnlocked(Player.SelectedDinoIndex))
            {
                if (!DinoSaveSystem.TryUnlockDino(Player.SelectedDinoIndex))
                {
                    UI?.ShowToast("Âmbar ou DNA insuficiente para desbloquear!");
                    return;
                }
            }

            IsDailyChallengeRun = dailyChallenge;
            Time.timeScale = 1f;
            State = GameState.Playing;
            DinoAudioManager.Instance?.PlayUiClick();
            DinoAudioManager.Instance?.SetPausedDuck(false);

            Distance = 0f;
            Score = 0f;
            RunAmber = 0;
            RunAmberBonus = 0;
            RunEggs = 0;
            SmashedCount = 0;
            Combo = 0;
            _comboTimer = 0f;
            _runSeconds = 0f;
            _maxRunCombo = 0;
            _runPowerups = 0;
            _runAmberPickups = _runMagnet = _runFrenzy = 0;
            _creditedDist = _creditedAmber = _creditedSmashed = _creditedPowerups = 0;
            _creditedPickups = _creditedMagnet = _creditedFrenzy = 0;
            _runRecorded = false;
            ShockwaveTension = 0.08f;
            LastRunWasRecord = false;
            ReviveUsedThisRun = false;
            DoubleAmberClaimed = false;
            WorldSpeed = 15.5f * (Player != null ? Player.ActiveSpec.SpeedMult : 1f);

            Player?.ResetForRun(true);
            World?.ResetWorld(dailyChallenge);
            UI?.ShowPlaying();
            if (dailyChallenge)
                SpawnCallout(new Vector3(0f, 2.5f, 4f), $"DESAFIO DIÁRIO #{DinoSaveSystem.TodaySeed}", DinoPalette.AmberGold);
        }

        public void TryRevive()
        {
            if (State != GameState.Ended || ReviveUsedThisRun) return;
            ReviveUsedThisRun = true;
            State = GameState.Playing;
            Time.timeScale = 1f;
            ShockwaveTension = 0.05f;
            Player?.ReviveWithShield();
            DinoAudioManager.Instance?.PlayPowerup();
            UI?.ShowPlaying();
            SpawnCallout(new Vector3(0f, 2.4f, 2f), "RESSURREIÇÃO!", DinoPalette.ShieldCyan);
        }

        public void ClaimDoubleAmber()
        {
            if (State != GameState.Ended || DoubleAmberClaimed || RunAmber <= 0) return;
            DoubleAmberClaimed = true;
            DinoSaveSystem.TotalAmber += RunAmber;
            RunAmberBonus = RunAmber;
            DinoAudioManager.Instance?.PlayEgg();
            UI?.ShowGameOver();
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

        public void TryUnlockSelectedDino()
        {
            int idx = Player.SelectedDinoIndex;
            if (DinoSaveSystem.TryUnlockDino(idx))
            {
                DinoSaveSystem.SelectedDino = idx;
                DinoAudioManager.Instance?.PlayEgg();
                UI?.ShowToast($"{Player.ActiveSpec.Name.ToUpper()} DESBLOQUEADO!");
            }
            else
            {
                UI?.ShowToast("Colete mais Âmbar ou choque Ovos para DNA!");
            }
            UI?.RefreshTitleStats();
        }

        public void TryUpgradeSelectedDino(int statIdx)
        {
            int idx = Player.SelectedDinoIndex;
            if (!DinoSaveSystem.IsDinoUnlocked(idx))
            {
                UI?.ShowToast("Desbloqueie o dinossauro primeiro!");
                return;
            }
            if (DinoSaveSystem.TryUpgradeStat(idx, statIdx))
            {
                DinoAudioManager.Instance?.PlayPowerup();
                UI?.ShowToast("ATRIBUTO EVOLUÍDO!");
            }
            else
            {
                UI?.ShowToast("Âmbar insuficiente ou nível máximo!");
            }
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
            if (_hitstopTimer > 0f)
            {
                _hitstopTimer -= Time.unscaledDeltaTime;
                if (_hitstopTimer <= 0f && State == GameState.Playing)
                    Time.timeScale = 1f;
                return;
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (State == GameState.Title && UI != null && UI.IsHubModalOpen)
                {
                    if (kb.escapeKey.wasPressedThisFrame) UI.CloseHubModal();
                }
                else if ((State == GameState.Title || State == GameState.Ended) && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    StartRun(false);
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
                World?.TickWorld(dt, 0f, false);
                return;
            }

            if (State != GameState.Playing) return;

            var spec = Player.ActiveSpec;
            float baseSpeed = Mathf.Min(30f, (15.5f + Distance * 0.008f) * spec.SpeedMult);
            float boost = Player.FrenzyTimer > 0f ? 1.38f : Player.DashTimer > 0f ? 1.50f : 1.0f;
            WorldSpeed = Mathf.Lerp(WorldSpeed, baseSpeed * boost, dt * 4.5f);

            float deltaMeters = WorldSpeed * dt * 1.15f;
            Distance += deltaMeters;
            _runSeconds += dt;
            if (Combo > _maxRunCombo) _maxRunCombo = Combo;
            float mult = Mathf.Max(1, Mathf.Min(8, 1 + Combo / 3));
            Score += deltaMeters * (Player.FrenzyTimer > 0f ? 4f : 2f) * (1f + (mult - 1) * 0.25f);

            ShockwaveTension = Mathf.Max(0.05f, ShockwaveTension - dt * 0.032f);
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
            if (CameraFollowTarget == null || GameplayCamera == null || CameraFollow == null) return;

            if (State == GameState.Title)
            {
                _titleOrbitTime += dt;
                // Hangar front-3/4 hero framing: shows the selected dinosaur's face & sculpted details!
                CameraFollowTarget.position = Vector3.Lerp(CameraFollowTarget.position, new Vector3(0f, 1.05f, 0.4f), dt * 5f);
                CameraFollow.FollowOffset = Vector3.Lerp(CameraFollow.FollowOffset, new Vector3(1.6f + Mathf.Sin(_titleOrbitTime * 0.5f) * 0.5f, 2.25f, -5.6f), dt * 4f);
                GameplayCamera.Lens.FieldOfView = Mathf.Lerp(GameplayCamera.Lens.FieldOfView, 44f, dt * 4f);
                GameplayCamera.Lens.Dutch = Mathf.Lerp(GameplayCamera.Lens.Dutch, 0f, dt * 6f);
            }
            else if (State == GameState.Playing && Player != null)
            {
                // True Subway Surfers Behind-the-Dino 3-Lane Camera looking forward along +Z!
                float px = Player.transform.position.x;
                float py = Player.transform.position.y;
                CameraFollowTarget.position = Vector3.Lerp(CameraFollowTarget.position, new Vector3(px * 0.52f, 1.55f + py * 0.48f, 10.5f), dt * 8f);
                // Leave space below the feet for the touch controls on short/wide screens.
                float wide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.56f, 1.5f, (float)Screen.width / Mathf.Max(1, Screen.height)));
                var offset = new Vector3(px * 0.25f, 3.65f + py * 0.35f, -19.4f - wide * 2.5f);
                CameraFollow.FollowOffset = Vector3.Lerp(CameraFollow.FollowOffset, offset, dt * 6f);

                float targetFov = 54f + Mathf.Clamp((WorldSpeed - 15.5f) * 0.55f, 0f, 9f) + (Player.IsSmashing ? 5f : 0f);
                GameplayCamera.Lens.FieldOfView = Mathf.Lerp(GameplayCamera.Lens.FieldOfView, targetFov, dt * 4f);
                GameplayCamera.Lens.Dutch = Mathf.Lerp(GameplayCamera.Lens.Dutch, px * -0.55f, dt * 6f);
            }
        }

        public void TriggerShake(float force = 0.28f) => ImpulseSource?.GenerateImpulse(force);

        private void TriggerHitstop(float seconds)
        {
            if (State != GameState.Playing) return;
            _hitstopTimer = seconds;
            Time.timeScale = 0.05f;
        }

        public void SpawnCallout(Vector3 worldPos, string text, Color color) => UI?.SpawnFloatingCallout(worldPos, text, color);

        public void OnDashActivated()
        {
            ShockwaveTension = Mathf.Max(0f, ShockwaveTension - 0.40f);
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
            ShockwaveTension = Mathf.Min(1f, ShockwaveTension + 0.46f);
            WorldSpeed = Mathf.Max(11.5f, WorldSpeed * 0.74f);
            TriggerShake(0.30f);
            SpawnCallout(pos + Vector3.up * 1.5f, "TROPEÇO! APEX ALPHA SE APROXIMA!", DinoPalette.AccentOrange);
        }

        public void OnObstacleSmashed(Vector3 pos, bool fromSlamBounce)
        {
            int bonus = Player.ActiveSpec.SmashBonus + (fromSlamBounce ? 40 : 0);
            Score += bonus;
            SmashedCount++;
            ShockwaveTension = Mathf.Max(0f, ShockwaveTension - 0.14f);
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
                int gain = Mathf.RoundToInt(1f * Player.CollectUpgradeMult);
                RunAmber += gain;
                _runAmberPickups++;
                Score += 20 + Combo * 4;
                Player.AddFury(8f);
                Player.EmitBurst(DinoPalette.AmberGold, 7);
                DinoAudioManager.Instance?.PlayAmber(Combo);
                if (Combo >= 5 && Combo % 5 == 0)
                    SpawnCallout(pos + Vector3.up * 1.0f, $"COMBO x{Combo}!", DinoPalette.AmberGold);
            }
            else if (kind == CollectibleKind.RareEgg)
            {
                Combo = Mathf.Min(24, Combo + 2);
                _comboTimer = 3.0f;
                RunAmber += 5;
                RunEggs += 1;
                DinoSaveSystem.EggsInIncubator++;
                Score += 150;
                Player.AddFury(25f);
                Player.EmitBurst(DinoPalette.AmberBright, 16);
                DinoAudioManager.Instance?.PlayEgg();
                SpawnCallout(pos + Vector3.up * 1.2f, "OVO RARO -> INCUBADORA!", DinoPalette.AmberBright);
            }
            else if (kind == CollectibleKind.PowerMagnet)
            {
                _runPowerups++;
                _runMagnet++;
                DinoAudioManager.Instance?.PlayPowerup();
                Player.GrantMagnet(7.5f);
            }
            else if (kind == CollectibleKind.PowerShield)
            {
                _runPowerups++;
                DinoAudioManager.Instance?.PlayPowerup();
                Player.GrantShield(true);
            }
            else if (kind == CollectibleKind.PowerFrenzy)
            {
                _runPowerups++;
                _runFrenzy++;
                DinoAudioManager.Instance?.PlayPowerup();
                Player.GrantFrenzy(5.0f);
            }
        }

        public void OnBiomeChanged(int newBiomeIdx)
        {
            DinoAudioManager.Instance?.PlayBiome();
            SpawnCallout(new Vector3(0f, 3.0f, 6f), DinoPalette.Biomes[newBiomeIdx].Name, DinoPalette.AmberBright);
            if (Player != null && Player.ActiveSpec.RegenShieldOnBiome && !Player.HasShield)
                Player.GrantShield(true);
        }

        public void OnBossChaseSurvived(BossKind boss)
        {
            int bonus = boss == BossKind.Quetzalcoatlus ? 650 : boss == BossKind.ColossoEruption ? 800 : 500;
            Score += bonus;
            DinoSaveSystem.TotalFossils += 1;
            Player?.AddFury(50f);
            ShockwaveTension = 0.05f;
            DinoAudioManager.Instance?.PlayBiome();
            string msg = boss == BossKind.Quetzalcoatlus ? $"QUETZALCOATLUS DERROTADO! +{bonus}"
                : boss == BossKind.ColossoEruption ? $"ERUPÇÃO SUPERADA! +{bonus}"
                : $"APEX ALPHA DERROTADO! +{bonus}";
            SpawnCallout(new Vector3(0f, 3.0f, 6f), msg, DinoPalette.AmberGold);
        }

        public void TriggerLavaFallGameOver()
        {
            if (State != GameState.Playing) return;
            TriggerGameOver(ObstacleKind.LavaGeyser);
            LastGameOverReason = "Pulou para fora da ponte e caiu na lava incandescente!";
            UI?.ShowGameOver();
        }

        public void TriggerGameOver(ObstacleKind hitKind)
        {
            if (State != GameState.Playing) return;
            State = GameState.Ended;
            Time.timeScale = 1f;
            DinoAudioManager.Instance?.PlayGameOver();
            DinoAudioManager.Instance?.SetTensionPitch(0f);
            TriggerShake(0.55f);
            Player?.EmitBurst(DinoPalette.FrenzyFlame, 26);

            LastGameOverReason = hitKind switch
            {
                ObstacleKind.Log => "Tropeçou no tronquinho e o Apex Alpha alcançou você!",
                ObstacleKind.BoneBarrier => "Bateu nos ossos gigantes sobre a ponte!",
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
            if (IsDailyChallengeRun && finalScore > DinoSaveSystem.DailyBestScore)
                DinoSaveSystem.DailyBestScore = finalScore;

            // Revive keeps cumulative run counters; credit only the new segment.
            int distDelta = Mathf.Max(0, finalDist - _creditedDist);
            int amberDelta = Mathf.Max(0, RunAmber - _creditedAmber);
            int smashDelta = Mathf.Max(0, SmashedCount - _creditedSmashed);
            DinoSaveSystem.TotalAmber += amberDelta;
            DinoSaveSystem.AddMissionProgress(0, distDelta);
            DinoSaveSystem.AddMissionProgress(1, amberDelta);
            DinoSaveSystem.AddMissionProgress(2, smashDelta);
            DinoSaveSystem.AddCollectionProgress(0, _runAmberPickups - _creditedPickups);
            DinoSaveSystem.AddCollectionProgress(1, amberDelta);
            DinoSaveSystem.AddCollectionProgress(3, smashDelta);
            DinoSaveSystem.AddCollectionProgress(4, _runFrenzy - _creditedFrenzy);
            DinoSaveSystem.AddCollectionProgress(5, _runMagnet - _creditedMagnet);
            DinoSaveSystem.RecordRunStats(distDelta, amberDelta, Mathf.Max(_maxRunCombo, Combo),
                Mathf.FloorToInt(_runSeconds), smashDelta, Mathf.Max(0, _runPowerups - _creditedPowerups), !_runRecorded);
            _creditedDist = finalDist;
            _creditedAmber = RunAmber;
            _creditedSmashed = SmashedCount;
            _creditedPowerups = _runPowerups;
            _creditedPickups = _runAmberPickups;
            _creditedMagnet = _runMagnet;
            _creditedFrenzy = _runFrenzy;
            _runRecorded = true;

            UI?.ShowGameOver();
        }
    }
}

