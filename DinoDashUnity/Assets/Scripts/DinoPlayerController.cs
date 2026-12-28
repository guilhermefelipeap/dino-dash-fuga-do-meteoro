using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DinoDash
{
    /// <summary>
    /// Responsive 2.5D Dinosaur Runner Controller supporting all 5 playable species:
    /// Rexy (Balanced/2x Smash), Velo (Agile/Fast Fury), Trike (Tank/Regen Shield),
    /// Ankylo (Demolisher/Seismic Slam Shockwave), and Ptera (Aerial/Wing Glide),
    /// plus Classic / Magma / Fossil skins and articulated wing/tail/leg animation!
    /// </summary>
    public class DinoPlayerController : MonoBehaviour
    {
        [Header("Character Visual Roots (0=Rexy, 1=Velo, 2=Trike, 3=Ankylo, 4=Ptera)")]
        public GameObject[] DinoModels;
        public Material SkinMagmaMaterial;
        public Material SkinFossilMaterial;
        public Transform VisualPivot;
        public GameObject ShieldBubble;
        public ParticleSystem DustParticles;
        public ParticleSystem DashFlameParticles;
        public ParticleSystem BurstParticles;

        [Header("Physics & Feel")]
        public float Gravity = -36f;
        public float JumpVelocity = 15.6f;
        public float DoubleJumpVelocity = 13.8f;
        public float GlideMaxFallSpeed = -2.8f;
        public float FastFallVelocity = -28f;
        public float SlamBounceVelocity = 14.8f;
        public float StandHeight = 1.75f;
        public float SlideHeight = 0.92f;
        public float HitboxWidth = 1.05f;

        // Live runtime state
        public DinoSpec ActiveSpec => DinoPalette.Dinos[_selectedDinoIndex];
        public int SelectedDinoIndex => _selectedDinoIndex;
        public SkinId SelectedSkin => (SkinId)_selectedSkinIndex;
        public float VerticalY => transform.position.y;
        public float VerticalVelocity { get; private set; }
        public bool IsGrounded { get; private set; } = true;
        public bool IsSliding { get; private set; }
        public bool IsFastFalling { get; private set; }
        public bool IsGliding { get; private set; }
        public float Fury { get; private set; }
        public float DashTimer { get; private set; }
        public float FrenzyTimer { get; private set; }
        public float MagnetTimer { get; private set; }
        public float InvulnTimer { get; private set; }
        public bool HasShield { get; private set; }
        public bool IsSmashing => DashTimer > 0f || FrenzyTimer > 0f;
        public bool IsDashReady => Fury >= 100f && DashTimer <= 0f;

        private int _selectedDinoIndex;
        private int _selectedSkinIndex;
        private int _jumpsLeft = 2;
        private float _coyoteTimer;
        private float _jumpBuffer;
        private float _slideTimer;
        private bool _slideHeld;
        private bool _jumpHeld;
        private float _runCycle;
        private Vector3 _visualScale = Vector3.one;
        private float _currentXOffset;

        // Cached original materials for Classic skin restoration + articulated transforms
        private readonly Dictionary<Renderer, Material[]> _originalMaterials = new Dictionary<Renderer, Material[]>();
        private Transform _pteraWingL;
        private Transform _pteraWingR;
        private Transform _ankyloTail;
        private readonly List<Transform> _activeLegs = new List<Transform>();

        // Touch gesture tracking
        private bool _touchActive;
        private Vector2 _touchStart;
        private bool _touchGestureConsumed;

        private DinoGameManager _gm;

        public void Initialize(DinoGameManager gm)
        {
            _gm = gm;
            CacheOriginalMaterials();
            SelectDino(DinoSaveSystem.SelectedDino);
            ApplySkin((SkinId)DinoSaveSystem.SelectedSkin);
            ResetForRun(false);
        }

        private void CacheOriginalMaterials()
        {
            _originalMaterials.Clear();
            if (DinoModels == null) return;
            for (int i = 0; i < DinoModels.Length; i++)
            {
                if (DinoModels[i] == null) continue;
                foreach (var r in DinoModels[i].GetComponentsInChildren<Renderer>(true))
                {
                    if (!_originalMaterials.ContainsKey(r))
                        _originalMaterials[r] = r.sharedMaterials;
                }
            }
        }

        public void SelectDino(int index)
        {
            _selectedDinoIndex = Mathf.Clamp(index, 0, DinoPalette.Dinos.Length - 1);
            DinoSaveSystem.SelectedDino = _selectedDinoIndex;

            _pteraWingL = null;
            _pteraWingR = null;
            _ankyloTail = null;
            _activeLegs.Clear();

            if (DinoModels != null)
            {
                for (int i = 0; i < DinoModels.Length; i++)
                {
                    if (DinoModels[i] == null) continue;
                    bool active = (i == _selectedDinoIndex);
                    DinoModels[i].SetActive(active);
                    if (active)
                        CacheArticulatedParts(DinoModels[i].transform);
                }
            }

            ApplySkin((SkinId)_selectedSkinIndex);
        }

        private void CacheArticulatedParts(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Wing_L") _pteraWingL = t;
                else if (t.name == "Wing_R") _pteraWingR = t;
                else if (t.name == "TailPivot") _ankyloTail = t;
                else if (t.name.StartsWith("Leg_") && !t.name.Contains("_Mesh") && !t.name.Contains("_Foot") && !t.name.Contains("_Shin"))
                    _activeLegs.Add(t);
            }
        }

        public void CycleSkin()
        {
            int next = (_selectedSkinIndex + 1) % DinoPalette.SkinNames.Length;
            ApplySkin((SkinId)next);
        }

        public void ApplySkin(SkinId skin)
        {
            _selectedSkinIndex = (int)skin;
            DinoSaveSystem.SelectedSkin = _selectedSkinIndex;

            if (DinoModels == null || _selectedDinoIndex >= DinoModels.Length) return;
            var activeModel = DinoModels[_selectedDinoIndex];
            if (activeModel == null) return;

            Material overrideMat = skin == SkinId.Magma ? SkinMagmaMaterial
                : skin == SkinId.Fossil ? SkinFossilMaterial : null;

            foreach (var r in activeModel.GetComponentsInChildren<Renderer>(true))
            {
                if (overrideMat == null)
                {
                    if (_originalMaterials.TryGetValue(r, out var orig))
                        r.sharedMaterials = orig;
                }
                else
                {
                    // Preserve bright eyes/beaks/horns while applying Magma or Fossil skin to body/shell!
                    string n = r.gameObject.name;
                    if (n.Contains("Eye") || n.Contains("Tooth") || n.Contains("Claw")) continue;
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int k = 0; k < mats.Length; k++) mats[k] = overrideMat;
                    r.sharedMaterials = mats;
                }
            }
        }

        public void ResetForRun(bool playing)
        {
            var spec = ActiveSpec;
            transform.position = Vector3.zero;
            VerticalVelocity = 0f;
            IsGrounded = true;
            IsSliding = false;
            IsFastFalling = false;
            IsGliding = false;
            _jumpsLeft = 2;
            _coyoteTimer = 0f;
            _jumpBuffer = 0f;
            _slideTimer = 0f;
            _slideHeld = false;
            _jumpHeld = false;
            _currentXOffset = 0f;
            _visualScale = Vector3.one;

            Fury = playing ? 30f : 0f;
            DashTimer = 0f;
            FrenzyTimer = 0f;
            MagnetTimer = 0f;
            InvulnTimer = 0f;
            HasShield = playing && spec.StartsWithShield;

            UpdateVisualAccessories();
        }

        public Bounds GetHitbox()
        {
            float h = IsSliding ? SlideHeight : StandHeight;
            Vector3 center = new Vector3(transform.position.x, transform.position.y + h * 0.5f, 0f);
            return new Bounds(center, new Vector3(HitboxWidth, h * 0.86f, 1.2f));
        }

        public void RequestJump(bool hold = false)
        {
            if (_gm == null || _gm.State != GameState.Playing) return;
            if (hold) _jumpHeld = true;
            _jumpBuffer = 0.12f;
            TryConsumeJump();
        }

        public void ReleaseJumpHold()
        {
            _jumpHeld = false;
            IsGliding = false;
        }

        public void RequestSlideOrFastFall(bool hold = false)
        {
            if (_gm == null || _gm.State != GameState.Playing) return;
            if (hold) _slideHeld = true;
            IsGliding = false;

            if (!IsGrounded)
            {
                IsFastFalling = true;
                VerticalVelocity = Mathf.Min(VerticalVelocity, FastFallVelocity);
                IsSliding = true;
                _slideTimer = 0.36f;
                DinoAudioManager.Instance?.PlaySlide();
                return;
            }

            if (!IsSliding)
            {
                IsSliding = true;
                _visualScale = new Vector3(1.22f, 0.65f, 1.12f);
                DinoAudioManager.Instance?.PlaySlide();
                EmitBurst(DinoPalette.DustWarm, 6);
            }
            _slideTimer = Mathf.Max(_slideTimer, 0.55f);
        }

        public void ReleaseSlideHold()
        {
            _slideHeld = false;
        }

        public void RequestDash()
        {
            if (_gm == null || _gm.State != GameState.Playing) return;
            if (!IsDashReady) return;

            var spec = ActiveSpec;
            Fury = 0f;
            DashTimer = spec.DashDuration;
            InvulnTimer = Mathf.Max(InvulnTimer, spec.DashDuration + 0.25f);
            DinoAudioManager.Instance?.PlayDash();
            EmitBurst(DinoPalette.AccentOrange, 22);
            _gm.OnDashActivated();
        }

        public void AddFury(float amount)
        {
            if (DashTimer > 0f) return;
            Fury = Mathf.Clamp(Fury + amount * ActiveSpec.FuryGainMult, 0f, 100f);
        }

        public void TriggerSlamBounce()
        {
            IsFastFalling = false;
            IsSliding = false;
            _slideTimer = 0f;
            VerticalVelocity = SlamBounceVelocity * ActiveSpec.JumpMult;
            IsGrounded = false;
            _jumpsLeft = 1;
            _visualScale = new Vector3(0.78f, 1.28f, 0.85f);
            DinoAudioManager.Instance?.PlaySlam();
            EmitBurst(DinoPalette.AmberBright, 16);
        }

        public void GrantShield(bool showCallout = true)
        {
            HasShield = true;
            UpdateVisualAccessories();
            if (showCallout)
                _gm?.SpawnCallout(transform.position + Vector3.up * 2.1f, "ESCUDO ATIVO!", DinoPalette.ShieldCyan);
        }

        public void GrantMagnet(float seconds)
        {
            MagnetTimer = Mathf.Max(MagnetTimer, seconds);
            _gm?.SpawnCallout(transform.position + Vector3.up * 2.1f, "ÍMÃ DE ÂMBAR!", DinoPalette.MagnetViolet);
        }

        public void GrantFrenzy(float seconds)
        {
            FrenzyTimer = Mathf.Max(FrenzyTimer, seconds);
            InvulnTimer = Mathf.Max(InvulnTimer, seconds + 0.3f);
            _gm?.SpawnCallout(transform.position + Vector3.up * 2.1f, "FRENESI JURÁSSICO!", DinoPalette.FrenzyFlame);
            EmitBurst(DinoPalette.FrenzyFlame, 22);
        }

        public bool TryConsumeShield()
        {
            if (!HasShield) return false;
            HasShield = false;
            InvulnTimer = 1.15f;
            UpdateVisualAccessories();
            DinoAudioManager.Instance?.PlayShieldBreak();
            EmitBurst(DinoPalette.ShieldCyan, 20);
            _gm?.OnShieldSaved();
            return true;
        }

        public void ApplyTripStumble()
        {
            InvulnTimer = 0.65f;
            _visualScale = new Vector3(1.18f, 0.78f, 1.05f);
            DinoAudioManager.Instance?.PlayTrip();
            EmitBurst(DinoPalette.DustWarm, 10);
        }

        private void Update()
        {
            if (_gm == null) return;

            if (_gm.State == GameState.Title)
            {
                AnimateTitleIdle(Time.deltaTime);
                return;
            }

            if (_gm.State != GameState.Playing) return;

            PollInputs();
            TickTimers(Time.deltaTime);
            TickPhysics(Time.deltaTime);
            AnimateRunning(Time.deltaTime);
            UpdateVisualAccessories();
        }

        private void PollInputs()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool jumpKeyPressed = kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                bool jumpKeyHeld = kb.spaceKey.isPressed || kb.upArrowKey.isPressed || kb.wKey.isPressed;
                if (jumpKeyPressed) RequestJump(true);
                else if (!jumpKeyHeld && _jumpHeld && !_touchActive) ReleaseJumpHold();

                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                    RequestSlideOrFastFall(true);
                if (kb.downArrowKey.wasReleasedThisFrame || kb.sKey.wasReleasedThisFrame)
                    ReleaseSlideHold();

                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame)
                    RequestDash();

                if (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                    _gm.TogglePause();
            }

            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                Vector2 pos = touch.primaryTouch.position.ReadValue();
                bool inBottomBar = DinoSaveSystem.ShowTouchButtons && pos.y < Screen.height * 0.16f;
                if (!inBottomBar)
                {
                    if (!_touchActive)
                    {
                        _touchActive = true;
                        _touchStart = pos;
                        _touchGestureConsumed = false;
                        // Holding touch in air enables Ptera glide!
                        if (!IsGrounded && ActiveSpec.CanGlide) _jumpHeld = true;
                    }
                    else if (!_touchGestureConsumed)
                    {
                        Vector2 delta = pos - _touchStart;
                        if (delta.x > 65f && delta.x > Mathf.Abs(delta.y))
                        {
                            RequestDash();
                            _touchGestureConsumed = true;
                        }
                        else if (delta.y < -55f)
                        {
                            RequestSlideOrFastFall(false);
                            _touchGestureConsumed = true;
                        }
                        else if (delta.y > 55f)
                        {
                            RequestJump(true);
                            _touchGestureConsumed = true;
                        }
                    }
                }
            }
            else if (_touchActive)
            {
                if (!_touchGestureConsumed)
                    RequestJump(false);
                _touchActive = false;
                ReleaseJumpHold();
            }
        }

        private void TickTimers(float dt)
        {
            if (DashTimer > 0f) DashTimer = Mathf.Max(0f, DashTimer - dt);
            if (FrenzyTimer > 0f) FrenzyTimer = Mathf.Max(0f, FrenzyTimer - dt);
            if (MagnetTimer > 0f) MagnetTimer = Mathf.Max(0f, MagnetTimer - dt);
            if (InvulnTimer > 0f) InvulnTimer = Mathf.Max(0f, InvulnTimer - dt);

            if (IsGrounded) _coyoteTimer = 0.09f;
            else if (_coyoteTimer > 0f) _coyoteTimer -= dt;

            if (_jumpBuffer > 0f)
            {
                _jumpBuffer -= dt;
                TryConsumeJump();
            }

            if (IsSliding)
            {
                _slideTimer -= dt;
                if (_slideTimer <= 0f && !_slideHeld && IsGrounded)
                    IsSliding = false;
            }

            if (DashTimer <= 0f)
                AddFury(dt * 4.6f);
        }

        private bool TryConsumeJump()
        {
            var spec = ActiveSpec;
            float windBoost = (_gm.World != null && _gm.World.ActiveClimate == ClimateEvent.StormWind) ? 1.10f : 1.0f;

            if (IsGrounded || _coyoteTimer > 0f)
            {
                IsSliding = false;
                IsFastFalling = false;
                IsGliding = false;
                _slideTimer = 0f;
                VerticalVelocity = JumpVelocity * spec.JumpMult * windBoost;
                IsGrounded = false;
                _coyoteTimer = 0f;
                _jumpsLeft = 1;
                _jumpBuffer = 0f;
                _visualScale = new Vector3(0.84f, 1.24f, 0.88f);
                DinoAudioManager.Instance?.PlayJump(false);
                EmitBurst(DinoPalette.DustWarm, 8);
                return true;
            }
            if (_jumpsLeft > 0)
            {
                IsSliding = false;
                IsFastFalling = false;
                _slideTimer = 0f;
                VerticalVelocity = DoubleJumpVelocity * spec.JumpMult * windBoost;
                _jumpsLeft = 0;
                _jumpBuffer = 0f;
                _visualScale = new Vector3(0.82f, 1.26f, 0.86f);
                DinoAudioManager.Instance?.PlayJump(true);
                EmitBurst(DinoPalette.AmberBright, 10);
                return true;
            }
            return false;
        }

        private void TickPhysics(float dt)
        {
            float prevY = transform.position.y;

            // Ptera Passive: Controlled Low-Gravity Wing Glide while holding Jump in air!
            IsGliding = !IsGrounded && ActiveSpec.CanGlide && _jumpHeld && !IsFastFalling && VerticalVelocity < 0.8f;
            if (IsGliding)
            {
                VerticalVelocity = Mathf.Max(GlideMaxFallSpeed, VerticalVelocity + Gravity * 0.25f * dt);
                if (Random.value < dt * 10f)
                    EmitBurst(DinoPalette.AmberBright, 1);
            }
            else
            {
                VerticalVelocity += Gravity * dt;
            }

            float nextY = prevY + VerticalVelocity * dt;

            float floorY = 0f;
            if (!IsFastFalling && VerticalVelocity <= 0f && _gm.World != null)
            {
                float platY = _gm.World.GetSupportPlatformHeight(transform.position.x, prevY);
                if (platY > 0f && prevY >= platY - 0.18f && nextY <= platY)
                    floorY = platY;
            }

            if (nextY <= floorY)
            {
                if (!IsGrounded && VerticalVelocity < -8f)
                {
                    bool wasSlam = IsFastFalling;
                    _visualScale = wasSlam ? new Vector3(1.32f, 0.66f, 1.15f) : new Vector3(1.16f, 0.84f, 1.08f);
                    EmitBurst(DinoPalette.DustWarm, wasSlam ? 16 : 6);
                    if (wasSlam)
                    {
                        DinoAudioManager.Instance?.PlaySlam();
                        _gm.TriggerShake(ActiveSpec.HasSeismicSlam ? 0.42f : 0.22f);

                        // Ankylo Passive: Seismic Tail-Club Shockwave shatters all nearby obstacles!
                        if (ActiveSpec.HasSeismicSlam && _gm.World != null)
                        {
                            int smashed = _gm.World.TriggerSeismicSlamShockwave(transform.position.x, 5.4f);
                            EmitBurst(DinoPalette.AmberGold, 24);
                            _gm.SpawnCallout(transform.position + Vector3.up * 2.1f,
                                smashed > 0 ? $"IMPACTO DE CLAVA! x{smashed}" : "ONDA SÍSMICA!",
                                DinoPalette.BronzeAnkylo);
                        }
                    }
                }
                nextY = floorY;
                VerticalVelocity = 0f;
                IsGrounded = true;
                IsFastFalling = false;
                IsGliding = false;
                _jumpsLeft = 2;
            }
            else
            {
                IsGrounded = false;
            }

            float targetX = IsSmashing ? 1.35f : Mathf.Lerp(0f, -0.75f, _gm.ShockwaveTension);
            _currentXOffset = Mathf.Lerp(_currentXOffset, targetX, dt * 6f);
            transform.position = new Vector3(_currentXOffset, nextY, 0f);
        }

        private void AnimateTitleIdle(float dt)
        {
            if (VisualPivot == null) return;
            _runCycle += dt * 3.2f;
            float breathe = 1f + Mathf.Sin(_runCycle) * 0.025f;
            VisualPivot.localPosition = new Vector3(0f, Mathf.Sin(_runCycle * 0.5f) * 0.03f, 0f);
            VisualPivot.localScale = new Vector3(1f, breathe, 1f);
            VisualPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(_runCycle * 0.4f) * 8f, 0f);
            AnimateArticulatedLimbs(dt, false);
        }

        private void AnimateRunning(float dt)
        {
            if (VisualPivot == null) return;
            float speedFactor = _gm.WorldSpeed / 12f;
            _runCycle += dt * 14f * speedFactor;

            Vector3 targetScale = IsSliding ? new Vector3(1.16f, 0.56f, 1.06f) : Vector3.one;
            _visualScale = Vector3.Lerp(_visualScale, targetScale, dt * 14f);
            VisualPivot.localScale = _visualScale;

            float bobY = IsGrounded ? Mathf.Abs(Mathf.Sin(_runCycle)) * (IsSliding ? 0.04f : 0.16f) : 0f;
            float pitchZ = IsGliding ? 6f
                : IsGrounded ? (IsSliding ? -18f : Mathf.Sin(_runCycle) * 5.5f - (IsSmashing ? 10f : 3f))
                : Mathf.Clamp(VerticalVelocity * 1.4f, -24f, 22f);
            float rollX = IsGrounded ? Mathf.Cos(_runCycle) * 4.5f : 0f;

            VisualPivot.localPosition = new Vector3(0f, bobY, 0f);
            VisualPivot.localRotation = Quaternion.Euler(rollX, 0f, pitchZ);
            AnimateArticulatedLimbs(dt, true);
        }

        private void AnimateArticulatedLimbs(float dt, bool running)
        {
            // Ptera wings: gentle breathe in Title, energetic flap in jump/run, wide soar when Gliding!
            if (_pteraWingL != null && _pteraWingR != null)
            {
                float flap = IsGliding ? 8f + Mathf.Sin(Time.time * 5f) * 4f
                    : running ? Mathf.Sin(_runCycle * 1.15f) * (IsGrounded ? 20f : 38f)
                    : Mathf.Sin(_runCycle * 1.1f) * 10f;
                _pteraWingL.localRotation = Quaternion.Euler(flap, 0f, 0f);
                _pteraWingR.localRotation = Quaternion.Euler(-flap, 0f, 0f);
            }

            // Ankylo tail club sway / slam swing
            if (_ankyloTail != null)
            {
                float yaw = running ? Mathf.Sin(_runCycle * 0.9f) * 22f : Mathf.Sin(_runCycle * 0.8f) * 10f;
                float pitch = IsFastFalling ? -28f : 0f;
                _ankyloTail.localRotation = Quaternion.Euler(0f, yaw, pitch);
            }

            // Articulated legs swing
            for (int i = 0; i < _activeLegs.Count; i++)
            {
                if (_activeLegs[i] == null) continue;
                float phaseOffset = (i % 2 == 0) ? 0f : Mathf.PI;
                float swing = running && IsGrounded ? Mathf.Sin(_runCycle + phaseOffset) * 24f : 0f;
                _activeLegs[i].localRotation = Quaternion.Euler(0f, 0f, swing);
            }
        }

        private void UpdateVisualAccessories()
        {
            if (ShieldBubble != null)
            {
                ShieldBubble.SetActive(HasShield);
                if (HasShield)
                    ShieldBubble.transform.Rotate(0f, 55f * Time.deltaTime, 0f, Space.Self);
            }

            if (DashFlameParticles != null)
            {
                var em = DashFlameParticles.emission;
                em.enabled = IsSmashing;
            }

            if (DustParticles != null)
            {
                var em = DustParticles.emission;
                em.enabled = _gm != null && _gm.State == GameState.Playing && IsGrounded;
            }
        }

        public void EmitBurst(Color color, int count)
        {
            if (BurstParticles == null) return;
            var main = BurstParticles.main;
            main.startColor = color;
            BurstParticles.Emit(count);
        }
    }
}
