using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DinoDash
{
    /// <summary>
    /// Subway Surfers-style 3-Lane 3D Dinosaur Controller (+Z forward, lanes at X = -2.6, 0, +2.6).
    /// Supports Swipe Left/Right lane switching with banking, Swipe Up Jump/Double Jump (variable height),
    /// Swipe Down Roll/Slide/Fast-Fall Slam, Fury Dash, Ptera Glide, Ankylo Seismic Slam, and Upgrades Nv 1-5!
    /// </summary>
    public class DinoPlayerController : MonoBehaviour
    {
        public const float LaneWidth = 1.32f;
        public const float BridgeHalfWidth = 2.12f;
        public const float LavaDeathY = -2.65f;

        [Header("Real 3D Character Models (0=Rexy, 1=Velo, 2=Trike, 3=Ankylo, 4=Ptera)")]
        public GameObject[] DinoModels;
        public Material SkinMagmaMaterial;
        public Material SkinFossilMaterial;
        public Transform VisualPivot;
        public GameObject ShieldBubble;
        public ParticleSystem DustParticles;
        public ParticleSystem DashFlameParticles;
        public ParticleSystem BurstParticles;

        [Header("3-Lane Physics & Feel")]
        public float LaneSwitchSpeed = 14.5f;
        public float Gravity = -38f;
        public float JumpVelocity = 15.2f;
        public float DoubleJumpVelocity = 13.4f;
        public float GlideMaxFallSpeed = -2.6f;
        public float FastFallVelocity = -30f;
        public float SlamBounceVelocity = 14.4f;
        public float StandHeight = 1.65f;
        public float SlideHeight = 0.78f;

        // Live state
        public DinoSpec ActiveSpec => DinoPalette.Dinos[_selectedDinoIndex];
        public int SelectedDinoIndex => _selectedDinoIndex;
        public SkinId SelectedSkin => (SkinId)_selectedSkinIndex;
        public int CurrentLane { get; private set; } // -1 = Left, 0 = Center, +1 = Right
        public float VerticalY => transform.position.y;
        public float VerticalVelocity { get; private set; }
        public bool IsGrounded { get; private set; } = true;
        public bool IsSliding { get; private set; }
        public bool IsFastFalling { get; private set; }
        public bool IsGliding { get; private set; }
        public bool IsFallingInLava { get; private set; }
        public float Fury { get; private set; }
        public float DashTimer { get; private set; }
        public float FrenzyTimer { get; private set; }
        public float MagnetTimer { get; private set; }
        public float InvulnTimer { get; private set; }
        public bool HasShield { get; private set; }
        public bool IsSmashing => DashTimer > 0f || FrenzyTimer > 0f;
        public bool IsDashReady => Fury >= 100f && DashTimer <= 0f;

        // Upgrade multipliers from DinoSaveSystem (Nv 1..5 -> +6% to +8% per level)
        public float FuryUpgradeMult => 1f + (DinoSaveSystem.GetUpgradeLevel(_selectedDinoIndex, 0) - 1) * 0.08f;
        public float AgilityUpgradeMult => 1f + (DinoSaveSystem.GetUpgradeLevel(_selectedDinoIndex, 1) - 1) * 0.05f;
        public float CollectUpgradeMult => 1f + (DinoSaveSystem.GetUpgradeLevel(_selectedDinoIndex, 2) - 1) * 0.10f;

        private int _selectedDinoIndex;
        private int _selectedSkinIndex;
        private float _currentX;
        private float _bankRoll;
        private int _jumpsLeft = 2;
        private float _coyoteTimer;
        private float _jumpBuffer;
        private float _slideTimer;
        private bool _jumpHeld;
        private float _runCycle;
        private int _lastStrideStep = -1;
        private Vector3 _visualScale = Vector3.one;
        private Vector3 _squashHoldScale = Vector3.one;
        private float _squashHoldTimer;

        // Touch gesture tracking
        private bool _touchActive;
        private Vector2 _touchStart;
        private bool _touchGestureConsumed;
        private float _lastTapTime = -10f;

        private readonly Dictionary<Renderer, Material[]> _originalMaterials = new Dictionary<Renderer, Material[]>();
        private Animator _activeAnimator;
        private DinoGameManager _gm;

        public void Initialize(DinoGameManager gm)
        {
            _gm = gm;
            CacheOriginalMaterials();
            _selectedSkinIndex = DinoSaveSystem.SelectedSkin;
            SelectDino(DinoSaveSystem.SelectedDino);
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
                    if (!_originalMaterials.ContainsKey(r))
                        _originalMaterials[r] = r.sharedMaterials;
            }
        }

        public void SelectDino(int index)
        {
            _selectedDinoIndex = Mathf.Clamp(index, 0, DinoPalette.Dinos.Length - 1);
            if (DinoSaveSystem.IsDinoUnlocked(_selectedDinoIndex))
                DinoSaveSystem.SelectedDino = _selectedDinoIndex;

            if (DinoModels != null)
            {
                for (int i = 0; i < DinoModels.Length; i++)
                    if (DinoModels[i] != null)
                        DinoModels[i].SetActive(i == _selectedDinoIndex);
                _activeAnimator = (_selectedDinoIndex < DinoModels.Length && DinoModels[_selectedDinoIndex] != null)
                    ? DinoModels[_selectedDinoIndex].GetComponentInChildren<Animator>(true)
                    : null;
            }
            ApplySkin((SkinId)_selectedSkinIndex);
        }

        public void CycleSkin()
        {
            ApplySkin((SkinId)((_selectedSkinIndex + 1) % DinoPalette.SkinNames.Length));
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
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int k = 0; k < mats.Length; k++) mats[k] = overrideMat;
                    r.sharedMaterials = mats;
                }
            }
        }

        public void ResetForRun(bool playing)
        {
            var spec = ActiveSpec;
            CurrentLane = 0;
            _currentX = 0f;
            _bankRoll = 0f;
            transform.position = Vector3.zero;
            VerticalVelocity = 0f;
            IsGrounded = true;
            IsSliding = false;
            IsFastFalling = false;
            IsGliding = false;
            IsFallingInLava = false;
            _jumpsLeft = 2;
            _coyoteTimer = 0f;
            _jumpBuffer = 0f;
            _slideTimer = 0f;
            _jumpHeld = false;
            _runCycle = 0f;
            _lastStrideStep = -1;
            _visualScale = Vector3.one;
            _squashHoldScale = Vector3.one;
            _squashHoldTimer = 0f;

            Fury = playing ? 30f : 0f;
            DashTimer = 0f;
            FrenzyTimer = 0f;
            MagnetTimer = 0f;
            InvulnTimer = 0f;
            HasShield = playing && spec.StartsWithShield;

            UpdateVisualAccessories();
        }

        public void ReviveWithShield()
        {
            CurrentLane = 0;
            _currentX = 0f;
            IsFallingInLava = false;
            transform.position = new Vector3(0f, 1.5f, 0f);
            InvulnTimer = 2.0f;
            HasShield = true;
            VerticalVelocity = 8f;
            IsSliding = false;
            IsFastFalling = false;
            UpdateVisualAccessories();
            EmitBurst(DinoPalette.ShieldCyan, 24);
        }

        public Bounds GetHitbox()
        {
            float h = IsSliding ? SlideHeight : StandHeight;
            Vector3 center = new Vector3(transform.position.x, transform.position.y + h * 0.5f, transform.position.z);
            return new Bounds(center, new Vector3(1.15f, h * 0.85f, 1.55f));
        }

        public void SwitchLane(int delta)
        {
            if (_gm == null || _gm.State != GameState.Playing || IsFallingInLava) return;
            // On the bridge: stay on lanes -1, 0, +1. While JUMPING (airborne), steering past the outer edge leaps OFF the bridge into the lava!
            int minLane = IsGrounded ? -1 : -2;
            int maxLane = IsGrounded ? 1 : 2;
            int next = Mathf.Clamp(CurrentLane + delta, minLane, maxLane);
            if (next == CurrentLane) return;
            CurrentLane = next;
            _bankRoll = -delta * 20f;
            DinoAudioManager.Instance?.PlaySlide();
            EmitBurst(DinoPalette.DustWarm, 5);
        }

        public void RequestJump(bool hold = false)
        {
            if (_gm == null || _gm.State != GameState.Playing) return;
            if (hold) _jumpHeld = true;
            _jumpBuffer = 0.11f;
            TryConsumeJump();
        }

        public void ReleaseJumpHold()
        {
            _jumpHeld = false;
            IsGliding = false;
            // Variable jump height (CONCEPT.md Section 5): releasing early cuts upward momentum cleanly
            if (VerticalVelocity > 7.5f)
                VerticalVelocity *= 0.68f;
        }

        public void RequestRollOrFastFall()
        {
            if (_gm == null || _gm.State != GameState.Playing) return;
            IsGliding = false;

            if (!IsGrounded)
            {
                IsFastFalling = true;
                VerticalVelocity = Mathf.Min(VerticalVelocity, FastFallVelocity);
                IsSliding = true;
                _slideTimer = 0.42f;
                DinoAudioManager.Instance?.PlaySlide();
                return;
            }

            IsSliding = true;
            _slideTimer = 0.62f;
            _visualScale = new Vector3(1.15f, 0.55f, 1.15f);
            DinoAudioManager.Instance?.PlaySlide();
            EmitBurst(DinoPalette.DustWarm, 7);
        }

        public void RequestDash()
        {
            if (_gm == null || _gm.State != GameState.Playing) return;
            if (!IsDashReady) return;

            Fury = 0f;
            DashTimer = ActiveSpec.DashDuration * FuryUpgradeMult;
            InvulnTimer = Mathf.Max(InvulnTimer, DashTimer + 0.3f);
            ApplySquashStretch(new Vector3(0.86f, 0.92f, 1.24f), 0.10f);
            DinoAudioManager.Instance?.PlayDash();
            EmitBurst(DinoPalette.AccentOrange, 24, false);
            DinoStudioJuice.Instance?.TriggerImpactPunch(transform.position + Vector3.up * 0.9f, 0.95f, false);
            _gm.OnDashActivated();
        }

        public void AddFury(float amount)
        {
            if (DashTimer > 0f) return;
            Fury = Mathf.Clamp(Fury + amount * ActiveSpec.FuryGainMult * FuryUpgradeMult, 0f, 100f);
        }

        public void TriggerSlamBounce()
        {
            IsFastFalling = false;
            IsSliding = false;
            _slideTimer = 0f;
            VerticalVelocity = SlamBounceVelocity * ActiveSpec.JumpMult * AgilityUpgradeMult;
            IsGrounded = false;
            _jumpsLeft = 1;
            ApplySquashStretch(new Vector3(0.76f, 1.34f, 0.82f), 0.095f);
            DinoAudioManager.Instance?.PlaySlam();
            EmitBurst(DinoPalette.AmberBright, 18, false);
            DinoStudioJuice.Instance?.TriggerImpactPunch(transform.position + Vector3.up * 0.6f, 1.25f, true);
        }

        public void GrantShield(bool showCallout = true)
        {
            HasShield = true;
            UpdateVisualAccessories();
            if (showCallout)
                _gm?.SpawnCallout(transform.position + Vector3.up * 2.2f, "ESCUDO ATIVO!", DinoPalette.ShieldCyan);
        }

        public void GrantMagnet(float seconds)
        {
            MagnetTimer = Mathf.Max(MagnetTimer, seconds * CollectUpgradeMult);
            _gm?.SpawnCallout(transform.position + Vector3.up * 2.2f, "ÍMÃ DE ÂMBAR!", DinoPalette.MagnetViolet);
        }

        public void GrantFrenzy(float seconds)
        {
            FrenzyTimer = Mathf.Max(FrenzyTimer, seconds * CollectUpgradeMult);
            InvulnTimer = Mathf.Max(InvulnTimer, FrenzyTimer + 0.35f);
            _gm?.SpawnCallout(transform.position + Vector3.up * 2.2f, "FRENESI JURÁSSICO!", DinoPalette.FrenzyFlame);
            EmitBurst(DinoPalette.FrenzyFlame, 22);
        }

        public bool TryConsumeShield()
        {
            if (!HasShield) return false;
            HasShield = false;
            InvulnTimer = 1.25f;
            UpdateVisualAccessories();
            DinoAudioManager.Instance?.PlayShieldBreak();
            EmitBurst(DinoPalette.ShieldCyan, 20, false);
            DinoStudioJuice.Instance?.TriggerImpactPunch(transform.position + Vector3.up * 1.0f, 1.05f, false);
            _gm?.OnShieldSaved();
            return true;
        }

        public void ApplyTripStumble()
        {
            InvulnTimer = 0.75f;
            _visualScale = new Vector3(1.18f, 0.78f, 1.1f);
            DinoAudioManager.Instance?.PlayTrip();
            EmitBurst(DinoPalette.DustWarm, 10);
        }

        private void Update()
        {
            if (_gm == null) return;

            if (_gm.State == GameState.Title)
            {
                AnimateTitleShowcase(Time.deltaTime);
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
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                    SwitchLane(-1);
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                    SwitchLane(1);

                bool jumpPressed = kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                bool jumpHeld = kb.spaceKey.isPressed || kb.upArrowKey.isPressed || kb.wKey.isPressed;
                if (jumpPressed) RequestJump(true);
                else if (!jumpHeld && _jumpHeld && !_touchActive) ReleaseJumpHold();

                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                    RequestRollOrFastFall();

                if (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
                    RequestDash();

                if (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                    _gm.TogglePause();
            }

            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                Vector2 pos = touch.primaryTouch.position.ReadValue();
                bool inBottomBar = DinoSaveSystem.ShowTouchButtons && pos.y < Screen.height * 0.14f;
                if (!inBottomBar)
                {
                    if (!_touchActive)
                    {
                        _touchActive = true;
                        _touchStart = pos;
                        _touchGestureConsumed = false;
                        if (!IsGrounded && ActiveSpec.CanGlide) _jumpHeld = true;
                    }
                    else if (!_touchGestureConsumed)
                    {
                        Vector2 delta = pos - _touchStart;
                        if (Mathf.Abs(delta.x) > 48f && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        {
                            SwitchLane(delta.x > 0 ? 1 : -1);
                            _touchGestureConsumed = true;
                        }
                        else if (delta.y > 48f)
                        {
                            RequestJump(true);
                            _touchGestureConsumed = true;
                        }
                        else if (delta.y < -48f)
                        {
                            RequestRollOrFastFall();
                            _touchGestureConsumed = true;
                        }
                    }
                }
            }
            else if (_touchActive)
            {
                if (!_touchGestureConsumed)
                {
                    // Double-tap triggers Dash!
                    if (Time.unscaledTime - _lastTapTime < 0.30f)
                        RequestDash();
                    _lastTapTime = Time.unscaledTime;
                }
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
                if (_slideTimer <= 0f && IsGrounded)
                    IsSliding = false;
            }

            if (DashTimer <= 0f)
                AddFury(dt * 4.5f);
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
                VerticalVelocity = JumpVelocity * spec.JumpMult * AgilityUpgradeMult * windBoost;
                IsGrounded = false;
                _coyoteTimer = 0f;
                _jumpsLeft = 1;
                _jumpBuffer = 0f;
                ApplySquashStretch(new Vector3(0.78f, 1.30f, 0.84f), 0.085f);
                DinoAudioManager.Instance?.PlayJump(false);
                DinoStudioJuice.Instance?.OnJumpTakeoff(transform.position, false);
                EmitBurst(DinoPalette.DustWarm, 6);
                return true;
            }
            if (_jumpsLeft > 0)
            {
                IsSliding = false;
                IsFastFalling = false;
                _slideTimer = 0f;
                VerticalVelocity = DoubleJumpVelocity * spec.JumpMult * AgilityUpgradeMult * windBoost;
                _jumpsLeft = 0;
                _jumpBuffer = 0f;
                ApplySquashStretch(new Vector3(0.76f, 1.32f, 0.82f), 0.09f);
                DinoAudioManager.Instance?.PlayJump(true);
                DinoStudioJuice.Instance?.OnJumpTakeoff(transform.position, true);
                EmitBurst(DinoPalette.AmberBright, 8);
                return true;
            }
            return false;
        }

        private void TickPhysics(float dt)
        {
            // Smooth 3-lane horizontal X movement
            float targetX = CurrentLane * LaneWidth;
            _currentX = Mathf.Lerp(_currentX, targetX, dt * LaneSwitchSpeed * AgilityUpgradeMult);
            _bankRoll = Mathf.Lerp(_bankRoll, (targetX - _currentX) * -7.5f, dt * 12f);

            float prevY = transform.position.y;

            IsGliding = !IsGrounded && ActiveSpec.CanGlide && _jumpHeld && !IsFastFalling && VerticalVelocity < 0.8f;
            if (IsGliding)
                VerticalVelocity = Mathf.Max(GlideMaxFallSpeed, VerticalVelocity + Gravity * 0.25f * dt);
            else
                VerticalVelocity += Gravity * dt;

            float nextY = prevY + VerticalVelocity * dt;

            // Check if the dinosaur jumped OUTSIDE the wide Jurassic Bridge into the molten lava sea below!
            bool outsideBridge = Mathf.Abs(_currentX) > BridgeHalfWidth;
            if (outsideBridge)
            {
                IsGrounded = false;
                if (nextY < -0.25f) IsFallingInLava = true;
                if (nextY <= LavaDeathY)
                {
                    transform.position = new Vector3(_currentX, LavaDeathY, 0f);
                    EmitBurst(DinoPalette.FrenzyFlame, 34);
                    _gm.TriggerLavaFallGameOver();
                    return;
                }
                transform.position = new Vector3(_currentX, nextY, 0f);
                return;
            }

            // Check grounded elevated Mini-Bridge deck / ramp in current lane!
            float floorY = 0f;
            if (_gm.World != null)
            {
                float bridgeY = _gm.World.GetSupportSurfaceHeight(_currentX, 0f, prevY);
                if (bridgeY > 0f && (!IsFastFalling || prevY < bridgeY + 0.15f))
                {
                    if (prevY >= bridgeY - 0.55f && nextY <= bridgeY)
                        floorY = bridgeY;
                }
            }

            if (nextY <= floorY)
            {
                if (!IsGrounded && VerticalVelocity < -6.5f)
                {
                    bool wasSlam = IsFastFalling;
                    float impactStrength = Mathf.InverseLerp(-6.5f, -30f, VerticalVelocity);
                    ApplySquashStretch(
                        wasSlam ? new Vector3(1.34f, 0.62f, 1.24f) : new Vector3(1.18f, 0.80f, 1.14f),
                        wasSlam ? 0.11f : 0.085f);
                    DinoStudioJuice.Instance?.OnLandingImpact(
                        new Vector3(_currentX, floorY, transform.position.z),
                        impactStrength,
                        wasSlam,
                        ActiveSpec.HasSeismicSlam);
                    EmitBurst(DinoPalette.DustWarm, wasSlam ? 14 : 5);
                    if (wasSlam)
                    {
                        DinoAudioManager.Instance?.PlaySlam();
                        _gm.TriggerShake(ActiveSpec.HasSeismicSlam ? 0.42f : 0.24f);
                        if (ActiveSpec.HasSeismicSlam && _gm.World != null)
                        {
                            int smashed = _gm.World.TriggerSeismicSlamShockwave(0f, 8.5f);
                            EmitBurst(DinoPalette.AmberGold, 24);
                            _gm.SpawnCallout(transform.position + Vector3.up * 2.2f,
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

            transform.position = new Vector3(_currentX, nextY, 0f);
        }

        private void AnimateTitleShowcase(float dt)
        {
            if (VisualPivot == null) return;
            if (_activeAnimator != null && _activeAnimator.runtimeAnimatorController != null)
            {
                _activeAnimator.SetBool("IsRunning", false);
                _activeAnimator.SetBool("IsGrounded", true);
                _activeAnimator.SetFloat("RunSpeed", 1f);
            }
            _runCycle += dt * 2.6f;
            float breathe = 1f + Mathf.Sin(_runCycle) * 0.025f;
            VisualPivot.localPosition = new Vector3(0f, Mathf.Sin(_runCycle * 0.5f) * 0.03f, 0f);
            VisualPivot.localScale = new Vector3(1f, breathe, 1f);
            // Gently turn slightly toward the Hangar showcase camera so the player sees the dino's hero 3/4 face!
            VisualPivot.localRotation = Quaternion.Euler(0f, 152f + Mathf.Sin(_runCycle * 0.45f) * 14f, 0f);
        }

        private void AnimateRunning(float dt)
        {
            if (VisualPivot == null) return;
            float speedFactor = _gm.WorldSpeed / 16f;
            // Model order follows DinoPalette. Heavy quadrupeds take longer strides.
            float cadence = _selectedDinoIndex switch
            {
                1 => 18f, 2 => 12f, 3 => 10.5f, 4 => 8f, _ => 15f
            };
            _runCycle += dt * cadence * speedFactor;

            bool hasRig = _activeAnimator != null && _activeAnimator.runtimeAnimatorController != null;
            if (hasRig)
            {
                _activeAnimator.SetBool("IsRunning", !IsSliding);
                _activeAnimator.SetBool("IsGrounded", IsGrounded);
                _activeAnimator.SetFloat("RunSpeed", Mathf.Clamp(speedFactor * (IsSmashing ? 1.45f : 1.15f), 0.9f, 2.3f));
            }

            Vector3 targetScale = IsSliding ? new Vector3(1.12f, 0.52f, 1.16f) : Vector3.one;
            if (_squashHoldTimer > 0f)
            {
                _squashHoldTimer -= dt;
                _visualScale = Vector3.Lerp(_visualScale, _squashHoldScale, dt * 26f);
            }
            else
            {
                _visualScale = Vector3.Lerp(_visualScale, targetScale, dt * 13f);
            }
            VisualPivot.localScale = _visualScale;

            // Stride-synced crisp footstep dust puffs (alternate left/right foot on each PI crossing)
            if (IsGrounded && !IsSliding && !IsFallingInLava)
            {
                int strideStep = Mathf.FloorToInt(_runCycle / Mathf.PI);
                if (strideStep != _lastStrideStep)
                {
                    _lastStrideStep = strideStep;
                    float sideSign = (strideStep & 1) == 0 ? -1f : 1f;
                    Vector3 footPos = new Vector3(
                        transform.position.x + sideSign * 0.34f,
                        transform.position.y,
                        transform.position.z - 0.15f);
                    DinoStudioJuice.Instance?.OnFootstep(footPos, sideSign, ActiveSpec.Id, IsSmashing);
                }
            }

            // Keep subtle stride polish alongside real skeletal Run/Jump animation on rigged models
            float bobAmp = hasRig ? 0.05f : 0.16f;
            float bobY = IsGrounded ? Mathf.Abs(Mathf.Sin(_runCycle)) * (IsSliding ? 0.03f : bobAmp) : 0f;
            float pitchX = IsFallingInLava ? 42f
                : IsGliding ? -6f
                : IsGrounded ? (IsSliding ? 18f : (hasRig ? 0f : Mathf.Sin(_runCycle) * 4.5f) + (IsSmashing ? 6f : 0f))
                : Mathf.Clamp(-VerticalVelocity * (hasRig ? 0.65f : 1.3f), -16f, 18f);
            float strideRoll = 0f;
            float yaw = 0f;
            if (!hasRig && IsGrounded && !IsSliding && !IsFallingInLava)
            {
                float step = Mathf.Sin(_runCycle);
                float sway = Mathf.Cos(_runCycle);
                switch (_selectedDinoIndex)
                {
                    case 1: // Veloci leans into a short, quick stride.
                        pitchX = 5f + step * 2f;
                        strideRoll = sway * 3f;
                        yaw = step * 2f;
                        break;
                    case 2: // Trike carries its horns low.
                        bobY *= 0.45f;
                        pitchX = 2f + step * 1.8f;
                        strideRoll = sway * 2f;
                        break;
                    case 3: // Ankylo swings its heavy tail opposite the body roll.
                        bobY *= 0.32f;
                        pitchX = step * 1.2f;
                        strideRoll = sway * 2.5f;
                        yaw = -sway * 4f;
                        break;
                    case 4: // Ptero skims the ground between glides.
                        bobY = 0.14f + 0.09f * step;
                        pitchX = sway * 3f;
                        strideRoll = step * 4f;
                        break;
                }
                if (IsSmashing) pitchX += 6f;
            }
            if (IsGliding) strideRoll = Mathf.Sin(_runCycle * 0.5f) * 3f;
            VisualPivot.localPosition = new Vector3(0f, bobY, 0f);
            VisualPivot.localRotation = Quaternion.Euler(pitchX, yaw, _bankRoll + strideRoll);
        }

        private void UpdateVisualAccessories()
        {
            if (ShieldBubble != null)
            {
                ShieldBubble.SetActive(HasShield);
                if (HasShield) ShieldBubble.transform.Rotate(0f, 55f * Time.deltaTime, 0f, Space.Self);
            }
            if (DashFlameParticles != null)
            {
                var em = DashFlameParticles.emission;
                em.enabled = IsSmashing;
            }
            if (DustParticles != null)
            {
                var em = DustParticles.emission;
                // Continuous slide dust trail; running footfalls use stride-synced puffs via DinoStudioJuice
                em.enabled = _gm != null && _gm.State == GameState.Playing && IsGrounded && IsSliding;
            }
        }

        private void ApplySquashStretch(Vector3 scale, float holdDuration)
        {
            _visualScale = scale;
            _squashHoldScale = scale;
            _squashHoldTimer = holdDuration;
        }

        public void EmitBurst(Color color, int count, bool triggerImpactPunch = true)
        {
            if (BurstParticles == null) return;
            var main = BurstParticles.main;
            main.startColor = color;
            BurstParticles.Emit(count);

            if (color == DinoPalette.AmberGold && count <= 10)
            {
                DinoStudioJuice.Instance?.OnAmberCollectSparkle(transform.position + Vector3.up * 0.75f, false);
            }
            else if (color == DinoPalette.AmberBright && count >= 14 && count <= 17)
            {
                DinoStudioJuice.Instance?.OnAmberCollectSparkle(transform.position + Vector3.up * 0.85f, true);
            }

            if (triggerImpactPunch && count >= 16)
                DinoStudioJuice.Instance?.TriggerImpactPunch(transform.position + Vector3.up * 0.9f, 0.9f, true);
        }
    }
}

