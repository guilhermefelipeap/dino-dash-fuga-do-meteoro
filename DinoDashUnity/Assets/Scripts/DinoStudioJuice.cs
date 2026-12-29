using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DinoDash
{
    /// <summary>
    /// Studio-grade Game Feel & Visual Polish controller (matched to 03-gameplay-conceito-vertical.mp4 & THEME_GUIDE.md):
    /// - Altitude-responsive grounded contact shadow under the dinosaur
    /// - Stride-synced primal footstep dust puffs weighted by dinosaur species
    /// - Fiery glowing dinosaur pawprints stamped on the bridge during Fury Dash / Frenzy
    /// - Radial anime speed-lines overlay around screen edges during Dash / Frenzy / Smash
    /// - Golden 4-point starburst sparkles on Amber collection & Jump takeoff arcs
    /// - Heavy landing 360° dust ring + flying wood planks/bone splinters on Smash & Slam
    /// - Continuous rising magma embers from the lava abyss + diagonal sky meteor streaks
    /// Zero per-frame GC allocations.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class DinoStudioJuice : MonoBehaviour
    {
        public static DinoStudioJuice Instance { get; private set; }

        public DinoGameManager GameManager;
        public DinoPlayerController Player;
        public Volume GlobalVolume;
        public Transform ContactShadow;
        public Renderer ContactShadowRenderer;
        public TrailRenderer SpeedTrail;

        private ChromaticAberration _chromatic;
        private Vignette _vignette;
        private Bloom _bloom;
        private MaterialPropertyBlock _shadowMpb;
        private MaterialPropertyBlock _pawMpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // Procedural zero-GC particle systems built once in Awake
        private ParticleSystem _dustRingPs;
        private ParticleSystem _splinterPs;
        private ParticleSystem _abyssEmberPs;
        private ParticleSystem _amberSparklePs;
        private ParticleSystem _skyMeteorPs;

        // Procedural assets cleaned up in OnDestroy
        private Texture2D _proceduralSoftTex;
        private Texture2D _starSparkleTex;
        private Texture2D _pawprintTex;
        private Texture2D _speedLineTex;
        private Sprite _speedLineSprite;
        private Material _alphaParticleMat;
        private Material _additiveParticleMat;
        private Material _sparkleParticleMat;
        private Material _pawprintMat;

        // Fiery footprint pool (Dash / Frenzy signature VFX from video 00:08.5 - 00:09.5)
        private const int PawPoolSize = 14;
        private Transform[] _pawTransforms;
        private Renderer[] _pawRenderers;
        private float[] _pawAges;
        private float[] _pawLifetimes;
        private int _pawCursor;

        // Radial anime speed lines UI overlay (Dash / Frenzy signature VFX from video 00:08.0 - 00:09.5)
        private CanvasGroup _speedLinesGroup;
        private RectTransform[] _speedLineRects;
        private float[] _speedLinePhases;
        private float _speedLinesAlpha;

        // Pre-allocated emit structs & gradients (zero GC per frame)
        private ParticleSystem.EmitParams _emitParams;
        private Gradient _dashTrailGradient;
        private Gradient _airTrailGradient;
        private bool _trailWasDashMode;
        private bool _trailInitialized;

        // Impact punch & ambient timers
        private float _impactChromaPulse;
        private float _impactBloomPulse;
        private float _emberAccum;
        private float _meteorAccum;
        private float _airSparkleAccum;

        // Palette colors (matched to 03-gameplay-conceito-vertical.mp4 & THEME_GUIDE.md)
        private static readonly Color BoneDustColor = new Color(0.85f, 0.81f, 0.74f, 0.85f);     // #D9CEBC
        private static readonly Color WoodPlankColor = new Color(0.55f, 0.35f, 0.20f, 0.96f);    // #8C5933
        private static readonly Color EmberHotColor = new Color(1.0f, 0.42f, 0.10f, 0.92f);      // #FF6B1A
        private static readonly Color EmberCoreColor = new Color(1.0f, 0.89f, 0.50f, 0.98f);     // #FFE380
        private static readonly Color SparkleWhiteGold = new Color(1.0f, 0.96f, 0.72f, 1.0f);    // #FFF5B8
        private static readonly Color VignetteCalmColor = new Color(0.06f, 0.04f, 0.08f, 1f);
        private static readonly Color VignetteHeatColor = new Color(0.36f, 0.06f, 0.02f, 1f);

        private void Awake()
        {
            Instance = this;
            _shadowMpb = new MaterialPropertyBlock();
            _pawMpb = new MaterialPropertyBlock();

            if (GlobalVolume != null && GlobalVolume.profile != null)
            {
                if (!GlobalVolume.profile.TryGet(out _chromatic))
                    _chromatic = GlobalVolume.profile.Add<ChromaticAberration>(true);
                GlobalVolume.profile.TryGet(out _vignette);
                GlobalVolume.profile.TryGet(out _bloom);
            }

            BuildTrailGradients();
            BuildProceduralVfxSystems();
            BuildFieryPawprintPool();
            BuildSpeedLinesOverlay();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_alphaParticleMat != null) Destroy(_alphaParticleMat);
            if (_additiveParticleMat != null) Destroy(_additiveParticleMat);
            if (_sparkleParticleMat != null) Destroy(_sparkleParticleMat);
            if (_pawprintMat != null) Destroy(_pawprintMat);
            if (_proceduralSoftTex != null) Destroy(_proceduralSoftTex);
            if (_starSparkleTex != null) Destroy(_starSparkleTex);
            if (_pawprintTex != null) Destroy(_pawprintTex);
            if (_speedLineSprite != null) Destroy(_speedLineSprite);
            if (_speedLineTex != null) Destroy(_speedLineTex);
        }

        private void LateUpdate()
        {
            if (GameManager == null || Player == null) return;
            float dt = Time.deltaTime;
            float unscaledDt = Time.unscaledDeltaTime;

            UpdateContactShadow();
            UpdateSpeedTrail();
            UpdateFieryPawprints(dt);
            UpdateSpeedLines(dt, unscaledDt);
            UpdateAirJumpSparkles(dt);
            UpdateAbyssEmbers(dt);
            UpdateSkyMeteorStreaks(dt);
            UpdatePostProcessJuice(dt, unscaledDt);
        }

        // ------------------------------------------------------------------
        // Public Zero-GC Motion & VFX Hooks (called by DinoPlayerController)
        // ------------------------------------------------------------------

        public void OnFootstep(Vector3 footWorldPos, float sideSign, DinoId species, bool isSmashing)
        {
            if (_dustRingPs != null)
            {
                float weight = GetSpeciesWeight(species);
                int count = isSmashing ? 5 : (weight >= 1.15f ? 3 : 2);
                float baseSpeed = (GameManager != null ? GameManager.WorldSpeed : 16f) * 0.24f;

                for (int i = 0; i < count; i++)
                {
                    float spreadX = sideSign * Random.Range(0.45f, 1.35f) + Random.Range(-0.35f, 0.35f);
                    float liftY = Random.Range(0.55f, 1.45f) * weight;
                    float kickZ = -baseSpeed - Random.Range(0.6f, 2.2f);

                    _emitParams.position = new Vector3(
                        footWorldPos.x + Random.Range(-0.10f, 0.10f),
                        footWorldPos.y + 0.08f,
                        footWorldPos.z + Random.Range(-0.14f, 0.08f));
                    _emitParams.velocity = new Vector3(spreadX, liftY, kickZ);
                    _emitParams.startSize = Random.Range(0.26f, 0.46f) * weight;
                    _emitParams.startLifetime = Random.Range(0.24f, 0.44f);
                    _emitParams.startColor = isSmashing ? EmberHotColor : DinoPalette.DustWarm;
                    _dustRingPs.Emit(_emitParams, 1);
                }
            }

            // Stamp glowing fiery pawprint on the wooden bridge during Fury Dash / Frenzy!
            if (isSmashing)
                StampFieryPawprint(footWorldPos, sideSign);
        }

        public void OnAmberCollectSparkle(Vector3 worldPos, bool isRareEgg = false)
        {
            if (_amberSparklePs == null) return;

            int count = isRareEgg ? 16 : 9;
            float spread = isRareEgg ? 4.8f : 3.2f;
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                float speed = Random.Range(1.4f, spread);
                _emitParams.position = worldPos + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.2f, 1.1f), Random.Range(-0.25f, 0.25f));
                _emitParams.velocity = new Vector3(Mathf.Cos(angle) * speed, Random.Range(0.8f, 3.2f), Mathf.Sin(angle) * speed * 0.5f - 1.5f);
                _emitParams.startSize = isRareEgg ? Random.Range(0.32f, 0.62f) : Random.Range(0.22f, 0.46f);
                _emitParams.startLifetime = Random.Range(0.28f, 0.48f);
                _emitParams.startColor = (i & 1) == 0 ? SparkleWhiteGold : DinoPalette.AmberGold;
                _amberSparklePs.Emit(_emitParams, 1);
            }

            if (isRareEgg)
                _impactBloomPulse = Mathf.Max(_impactBloomPulse, 0.26f);
        }

        public void OnJumpTakeoff(Vector3 worldPos, bool isDoubleJump)
        {
            if (_dustRingPs != null)
            {
                int ringCount = isDoubleJump ? 10 : 8;
                float radius = isDoubleJump ? 0.35f : 0.28f;
                float radialSpeed = isDoubleJump ? 3.2f : 2.4f;
                Color tint = isDoubleJump ? EmberCoreColor : DinoPalette.DustWarm;

                for (int i = 0; i < ringCount; i++)
                {
                    float angle = (i / (float)ringCount) * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);

                    _emitParams.position = new Vector3(worldPos.x + cos * radius, worldPos.y + 0.10f, worldPos.z + sin * radius);
                    _emitParams.velocity = new Vector3(cos * radialSpeed, Random.Range(0.3f, 1.1f), sin * radialSpeed - 1.5f);
                    _emitParams.startSize = isDoubleJump ? Random.Range(0.28f, 0.44f) : Random.Range(0.30f, 0.48f);
                    _emitParams.startLifetime = isDoubleJump ? 0.30f : 0.38f;
                    _emitParams.startColor = tint;
                    _dustRingPs.Emit(_emitParams, 1);
                }
            }

            // Golden ascending sparkles on jump takeoff (matched to video 00:05.0 - 00:05.5)
            if (_amberSparklePs != null)
            {
                int sparkCount = isDoubleJump ? 12 : 7;
                for (int i = 0; i < sparkCount; i++)
                {
                    _emitParams.position = worldPos + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.1f, 0.8f), Random.Range(-0.35f, 0.25f));
                    _emitParams.velocity = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(1.5f, 4.2f), Random.Range(-2.5f, -0.5f));
                    _emitParams.startSize = Random.Range(0.18f, 0.36f);
                    _emitParams.startLifetime = Random.Range(0.28f, 0.46f);
                    _emitParams.startColor = (i & 1) == 0 ? SparkleWhiteGold : EmberCoreColor;
                    _amberSparklePs.Emit(_emitParams, 1);
                }
            }

            if (isDoubleJump)
                _impactBloomPulse = Mathf.Max(_impactBloomPulse, 0.22f);
        }

        public void OnLandingImpact(Vector3 worldPos, float impactStrength, bool isFastFallSlam, bool isSeismic)
        {
            float clamped = Mathf.Clamp01(impactStrength);
            if (_dustRingPs != null)
            {
                // Generous warm dust billow matching video 00:06.0 - 00:06.5
                int ringCount = isFastFallSlam ? (isSeismic ? 28 : 22) : Mathf.RoundToInt(Mathf.Lerp(10f, 16f, clamped));
                float ringSpeed = isFastFallSlam ? (isSeismic ? 6.8f : 5.4f) : Mathf.Lerp(2.6f, 4.4f, clamped);

                for (int i = 0; i < ringCount; i++)
                {
                    float angle = (i / (float)ringCount) * Mathf.PI * 2f + Random.Range(-0.08f, 0.08f);
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);

                    _emitParams.position = new Vector3(worldPos.x + cos * 0.34f, worldPos.y + 0.09f, worldPos.z + sin * 0.34f);
                    _emitParams.velocity = new Vector3(cos * ringSpeed, Random.Range(0.35f, 1.15f), sin * ringSpeed - 1.4f);
                    _emitParams.startSize = isFastFallSlam ? Random.Range(0.46f, 0.78f) : Random.Range(0.34f, 0.56f);
                    _emitParams.startLifetime = isFastFallSlam ? Random.Range(0.40f, 0.60f) : Random.Range(0.32f, 0.50f);
                    _emitParams.startColor = (isSeismic && (i & 1) == 0) ? EmberCoreColor : DinoPalette.DustWarm;
                    _dustRingPs.Emit(_emitParams, 1);
                }
            }

            // Wood & bone splinters kicking upward on heavy landings
            if (_splinterPs != null && (isFastFallSlam || clamped > 0.55f))
            {
                int splinterCount = isFastFallSlam ? 14 : 6;
                EmitSplinters(worldPos + Vector3.up * 0.12f, splinterCount, isFastFallSlam ? 1.25f : 0.8f);
            }

            if (isFastFallSlam)
            {
                _impactChromaPulse = Mathf.Max(_impactChromaPulse, isSeismic ? 0.34f : 0.22f);
                _impactBloomPulse = Mathf.Max(_impactBloomPulse, isSeismic ? 0.48f : 0.30f);
            }
            else if (clamped > 0.65f && GameManager != null)
            {
                GameManager.TriggerShake(0.08f * clamped);
            }
        }

        public void TriggerImpactPunch(Vector3 worldPos, float intensity = 1f, bool emitBoneSplinters = true)
        {
            float clamped = Mathf.Clamp(intensity, 0.3f, 1.6f);
            _impactChromaPulse = Mathf.Max(_impactChromaPulse, 0.34f * clamped);
            _impactBloomPulse = Mathf.Max(_impactBloomPulse, 0.54f * clamped);

            if (emitBoneSplinters && _splinterPs != null)
                EmitSplinters(worldPos, Mathf.RoundToInt(14f * clamped), clamped * 1.15f);

            // Heavy smash dust billow (matched to video 00:08.5 barrier shatter)
            if (emitBoneSplinters && _dustRingPs != null)
            {
                for (int i = 0; i < 12; i++)
                {
                    float angle = (i / 12f) * Mathf.PI * 2f;
                    _emitParams.position = worldPos + new Vector3(Mathf.Cos(angle) * 0.4f, Random.Range(-0.2f, 0.4f), Random.Range(-0.2f, 0.3f));
                    _emitParams.velocity = new Vector3(Mathf.Cos(angle) * Random.Range(2.5f, 5.5f), Random.Range(0.8f, 2.8f), Random.Range(-4.5f, -1.5f));
                    _emitParams.startSize = Random.Range(0.45f, 0.82f);
                    _emitParams.startLifetime = Random.Range(0.36f, 0.58f);
                    _emitParams.startColor = (i % 3 == 0) ? EmberHotColor : DinoPalette.DustWarm;
                    _dustRingPs.Emit(_emitParams, 1);
                }
            }
        }

        // ------------------------------------------------------------------
        // Core Per-Frame Updates (Zero GC)
        // ------------------------------------------------------------------

        private void UpdateContactShadow()
        {
            if (ContactShadow == null) return;
            Vector3 p = Player.transform.position;
            float height = Mathf.Max(0f, p.y);
            float floorY = (GameManager.World != null && GameManager.State == GameState.Playing)
                ? Mathf.Max(0f, GameManager.World.GetSupportSurfaceHeight(p.x, p.z, height))
                : 0f;
            float altitude = Mathf.Max(0f, height - floorY);

            ContactShadow.position = new Vector3(p.x, floorY + 0.03f, p.z);
            float scale = Mathf.Lerp(1.65f, 0.72f, Mathf.Clamp01(altitude / 5.5f));
            ContactShadow.localScale = new Vector3(scale, 0.01f, scale * 1.35f);

            if (ContactShadowRenderer != null)
            {
                float alpha = Mathf.Lerp(0.58f, 0.16f, Mathf.Clamp01(altitude / 5.5f));
                _shadowMpb.SetColor(BaseColorId, new Color(0.04f, 0.05f, 0.07f, alpha));
                ContactShadowRenderer.SetPropertyBlock(_shadowMpb);
            }
        }

        private void UpdateSpeedTrail()
        {
            if (SpeedTrail == null) return;
            bool playing = GameManager.State == GameState.Playing;
            bool highEnergy = playing && (Player.IsSmashing || Player.FrenzyTimer > 0f);
            bool active = playing && (highEnergy || !Player.IsGrounded);

            SpeedTrail.emitting = active;

            if (!_trailInitialized || _trailWasDashMode != highEnergy)
            {
                _trailInitialized = true;
                _trailWasDashMode = highEnergy;
                SpeedTrail.colorGradient = highEnergy ? _dashTrailGradient : _airTrailGradient;
                SpeedTrail.time = highEnergy ? 0.38f : 0.22f;
                SpeedTrail.widthMultiplier = highEnergy ? 0.88f : 0.36f;
            }
        }

        private void StampFieryPawprint(Vector3 footPos, float sideSign)
        {
            if (_pawTransforms == null) return;
            int idx = _pawCursor;
            _pawCursor = (_pawCursor + 1) % PawPoolSize;

            var t = _pawTransforms[idx];
            t.gameObject.SetActive(true);
            t.position = new Vector3(footPos.x, footPos.y + 0.045f, footPos.z - 0.1f);
            t.rotation = Quaternion.Euler(90f, sideSign * 8f, 0f);
            t.localScale = new Vector3(0.68f, 0.82f, 1f);

            _pawAges[idx] = 0f;
            _pawLifetimes[idx] = 0.58f;

            _pawMpb.SetColor(BaseColorId, new Color(1f, 0.72f, 0.22f, 0.95f));
            _pawRenderers[idx].SetPropertyBlock(_pawMpb);
        }

        private void UpdateFieryPawprints(float dt)
        {
            if (_pawTransforms == null || dt <= 0f) return;
            float scrollZ = (GameManager.State == GameState.Playing) ? GameManager.WorldSpeed * dt : 0f;

            for (int i = 0; i < PawPoolSize; i++)
            {
                if (_pawLifetimes[i] <= 0f) continue;

                _pawAges[i] += dt;
                float norm = _pawAges[i] / _pawLifetimes[i];
                if (norm >= 1f)
                {
                    _pawLifetimes[i] = 0f;
                    _pawTransforms[i].gameObject.SetActive(false);
                    continue;
                }

                Vector3 pos = _pawTransforms[i].position;
                pos.z -= scrollZ;
                _pawTransforms[i].position = pos;

                float alpha = (1f - norm) * (1f - norm);
                Color c = Color.Lerp(EmberCoreColor, DinoPalette.FrenzyFlame, norm);
                c.a = alpha * 0.95f;
                _pawMpb.SetColor(BaseColorId, c);
                _pawRenderers[i].SetPropertyBlock(_pawMpb);
            }
        }

        private void UpdateSpeedLines(float dt, float unscaledDt)
        {
            if (_speedLinesGroup == null) return;
            bool playing = GameManager.State == GameState.Playing;
            bool highEnergy = playing && (Player.IsSmashing || Player.FrenzyTimer > 0f);
            float targetAlpha = highEnergy ? 0.85f : Mathf.Clamp01(_impactChromaPulse * 1.4f);

            float blend = targetAlpha > _speedLinesAlpha ? unscaledDt * 18f : dt * 8f;
            _speedLinesAlpha = Mathf.Lerp(_speedLinesAlpha, targetAlpha, blend);
            _speedLinesGroup.alpha = _speedLinesAlpha;

            if (_speedLinesAlpha > 0.02f && _speedLineRects != null)
            {
                float t = Time.unscaledTime * 22f;
                for (int i = 0; i < _speedLineRects.Length; i++)
                {
                    float pulse = 0.75f + 0.35f * Mathf.Sin(t + _speedLinePhases[i]);
                    _speedLineRects[i].localScale = new Vector3(1f, pulse, 1f);
                }
            }
        }

        private void UpdateAirJumpSparkles(float dt)
        {
            if (_amberSparklePs == null || dt <= 0f) return;
            if (GameManager.State != GameState.Playing || Player.IsGrounded || Player.IsFallingInLava) return;

            _airSparkleAccum += dt * 16f;
            int toEmit = Mathf.Min(3, Mathf.FloorToInt(_airSparkleAccum));
            if (toEmit <= 0) return;
            _airSparkleAccum -= toEmit;

            Vector3 p = Player.transform.position;
            for (int i = 0; i < toEmit; i++)
            {
                _emitParams.position = new Vector3(p.x + Random.Range(-0.45f, 0.45f), p.y + Random.Range(0.2f, 1.0f), p.z - 0.35f);
                _emitParams.velocity = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-1.2f, 0.4f), -GameManager.WorldSpeed * 0.35f);
                _emitParams.startSize = Random.Range(0.16f, 0.32f);
                _emitParams.startLifetime = Random.Range(0.22f, 0.38f);
                _emitParams.startColor = (i & 1) == 0 ? SparkleWhiteGold : EmberCoreColor;
                _amberSparklePs.Emit(_emitParams, 1);
            }
        }

        private void UpdateAbyssEmbers(float dt)
        {
            if (_abyssEmberPs == null || dt <= 0f) return;
            bool playing = GameManager.State == GameState.Playing;
            if (!playing && GameManager.State != GameState.Title) return;

            float tension = playing ? GameManager.ShockwaveTension : 0.15f;
            float worldSpeed = playing ? GameManager.WorldSpeed : 4f;
            float rate = Mathf.Lerp(14f, 36f, tension);

            _emberAccum += dt * rate;
            int toEmit = Mathf.Min(6, Mathf.FloorToInt(_emberAccum));
            if (toEmit <= 0) return;
            _emberAccum -= toEmit;

            float playerZ = Player.transform.position.z;
            for (int i = 0; i < toEmit; i++)
            {
                float side = (Random.value < 0.5f) ? -1f : 1f;
                float x = side * Random.Range(2.65f, 9.2f);
                float y = Random.Range(-2.5f, -0.6f);
                float z = playerZ + Random.Range(2.0f, 38.0f);

                _emitParams.position = new Vector3(x, y, z);
                _emitParams.velocity = new Vector3(
                    side * Random.Range(-0.45f, 0.75f),
                    Random.Range(2.4f, 5.2f) + tension * 1.6f,
                    -worldSpeed * Random.Range(0.42f, 0.75f));
                _emitParams.startSize = Random.Range(0.11f, 0.26f);
                _emitParams.startLifetime = Random.Range(1.2f, 2.3f);
                _emitParams.startColor = Color.Lerp(EmberHotColor, EmberCoreColor, Random.value);
                _abyssEmberPs.Emit(_emitParams, 1);
            }
        }

        private void UpdateSkyMeteorStreaks(float dt)
        {
            if (_skyMeteorPs == null || dt <= 0f) return;
            if (GameManager.State != GameState.Playing && GameManager.State != GameState.Title) return;

            float tension = GameManager.State == GameState.Playing ? GameManager.ShockwaveTension : 0.2f;
            _meteorAccum += dt * Mathf.Lerp(2.2f, 5.5f, tension);
            int toEmit = Mathf.Min(2, Mathf.FloorToInt(_meteorAccum));
            if (toEmit <= 0) return;
            _meteorAccum -= toEmit;

            float baseZ = Player.transform.position.z + Random.Range(52f, 78f);
            for (int i = 0; i < toEmit; i++)
            {
                _emitParams.position = new Vector3(Random.Range(-24f, 34f), Random.Range(22f, 36f), baseZ);
                _emitParams.velocity = new Vector3(Random.Range(-18f, -11f), Random.Range(-14f, -9f), -4f);
                _emitParams.startSize = Random.Range(0.28f, 0.52f);
                _emitParams.startLifetime = Random.Range(0.65f, 1.15f);
                _emitParams.startColor = Color.Lerp(EmberHotColor, SparkleWhiteGold, Random.value);
                _skyMeteorPs.Emit(_emitParams, 1);
            }
        }

        private void UpdatePostProcessJuice(float dt, float unscaledDt)
        {
            bool playing = GameManager.State == GameState.Playing;
            bool highEnergy = playing && (Player.IsSmashing || Player.FrenzyTimer > 0f);
            float tension = playing ? GameManager.ShockwaveTension : 0f;

            _impactChromaPulse = Mathf.MoveTowards(_impactChromaPulse, 0f, unscaledDt * 2.2f);
            _impactBloomPulse = Mathf.MoveTowards(_impactBloomPulse, 0f, unscaledDt * 2.6f);

            if (_chromatic != null)
            {
                _chromatic.active = true;
                float baseChroma = highEnergy ? 0.36f : Mathf.Lerp(0f, 0.14f, tension);
                float targetChroma = Mathf.Clamp01(baseChroma + _impactChromaPulse);
                float blendRate = _impactChromaPulse > 0.01f ? unscaledDt * 24f : dt * 8f;
                _chromatic.intensity.Override(Mathf.Lerp(_chromatic.intensity.value, targetChroma, blendRate));
            }

            if (_bloom != null)
            {
                float baseBloom = highEnergy ? 0.78f : 0.38f;
                float targetBloom = baseBloom + _impactBloomPulse;
                float blendRate = _impactBloomPulse > 0.01f ? unscaledDt * 22f : dt * 6f;
                _bloom.intensity.Override(Mathf.Lerp(_bloom.intensity.value, targetBloom, blendRate));
            }

            if (_vignette != null)
            {
                float pulse = (tension > 0.35f) ? Mathf.Sin(Time.time * 7.5f) * 0.045f : 0f;
                float targetVig = playing ? Mathf.Clamp(0.24f + tension * 0.24f + pulse, 0.22f, 0.52f) : 0.22f;
                _vignette.intensity.Override(Mathf.Lerp(_vignette.intensity.value, targetVig, dt * 6f));
                _vignette.color.Override(Color.Lerp(VignetteCalmColor, VignetteHeatColor, tension));
            }
        }

        // ------------------------------------------------------------------
        // One-time Procedural Setup (Awake only)
        // ------------------------------------------------------------------

        private void EmitSplinters(Vector3 origin, int count, float forceScale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float horiz = Random.Range(2.2f, 6.2f) * forceScale;
                _emitParams.position = origin + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0f, 0.45f), Random.Range(-0.25f, 0.25f));
                _emitParams.velocity = new Vector3(Mathf.Cos(angle) * horiz, Random.Range(3.8f, 8.5f) * forceScale, Mathf.Sin(angle) * horiz - 3.5f);
                _emitParams.startSize = Random.Range(0.22f, 0.48f);
                _emitParams.startLifetime = Random.Range(0.42f, 0.74f);
                _emitParams.startColor = (i % 4 == 0) ? EmberCoreColor : ((i & 1) == 0 ? WoodPlankColor : BoneDustColor);
                _splinterPs.Emit(_emitParams, 1);
            }
        }

        private static float GetSpeciesWeight(DinoId species)
        {
            return species switch
            {
                DinoId.Ankylo => 1.30f,
                DinoId.Trike => 1.22f,
                DinoId.Rexy => 1.10f,
                DinoId.Velo => 0.85f,
                DinoId.Ptera => 0.78f,
                _ => 1.0f
            };
        }

        private void BuildTrailGradients()
        {
            _dashTrailGradient = new Gradient();
            _dashTrailGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(EmberCoreColor, 0f),
                    new GradientColorKey(DinoPalette.AccentOrange, 0.42f),
                    new GradientColorKey(DinoPalette.FrenzyFlame, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.98f, 0f),
                    new GradientAlphaKey(0.78f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                }
            );

            _airTrailGradient = new Gradient();
            _airTrailGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(EmberCoreColor, 0f),
                    new GradientColorKey(DinoPalette.AmberGold, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.50f, 0f),
                    new GradientAlphaKey(0.18f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
        }

        private void BuildProceduralVfxSystems()
        {
            Texture2D softTex = ExtractExistingSoftTexture();
            if (softTex == null)
            {
                _proceduralSoftTex = CreateRadialSoftTexture(32);
                softTex = _proceduralSoftTex;
            }
            _starSparkleTex = CreateStarSparkleTexture(32);

            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null) particleShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (particleShader == null) return;

            _alphaParticleMat = CreateParticleMaterial(particleShader, softTex, false);
            _additiveParticleMat = CreateParticleMaterial(particleShader, softTex, true);
            _sparkleParticleMat = CreateParticleMaterial(particleShader, _starSparkleTex, true);

            _dustRingPs = CreateWorldParticleSystem("StudioFootDustRing", _alphaParticleMat, 140, 0.15f, 1.8f, false);
            _splinterPs = CreateWorldParticleSystem("StudioImpactSplinters", _alphaParticleMat, 110, 1.75f, 0.5f, false);
            _abyssEmberPs = CreateWorldParticleSystem("StudioAbyssMagmaEmbers", _additiveParticleMat, 180, -0.08f, 0.4f, false);
            _amberSparklePs = CreateWorldParticleSystem("StudioAmberSparkles", _sparkleParticleMat, 128, 0.2f, 1.2f, false);
            _skyMeteorPs = CreateWorldParticleSystem("StudioSkyMeteors", _additiveParticleMat, 48, 0f, 0f, true);
        }

        private void BuildFieryPawprintPool()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (unlitShader == null) return;

            _pawprintTex = CreatePawprintTexture(64);
            _pawprintMat = CreateParticleMaterial(unlitShader, _pawprintTex, true);

            _pawTransforms = new Transform[PawPoolSize];
            _pawRenderers = new Renderer[PawPoolSize];
            _pawAges = new float[PawPoolSize];
            _pawLifetimes = new float[PawPoolSize];

            var root = new GameObject("StudioFieryPawprints").transform;
            root.SetParent(transform, false);

            for (int i = 0; i < PawPoolSize; i++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = $"Paw_{i}";
                var col = quad.GetComponent<Collider>();
                if (col != null) Destroy(col);
                quad.transform.SetParent(root, false);
                quad.SetActive(false);

                var rend = quad.GetComponent<Renderer>();
                rend.sharedMaterial = _pawprintMat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;

                _pawTransforms[i] = quad.transform;
                _pawRenderers[i] = rend;
            }
        }

        private void BuildSpeedLinesOverlay()
        {
            _speedLineTex = CreateSpeedLineTexture(16, 128);
            _speedLineSprite = Sprite.Create(_speedLineTex, new Rect(0, 0, 16, 128), new Vector2(0.5f, 0f));

            var canvasGo = new GameObject("StudioSpeedLinesCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            _speedLinesGroup = canvasGo.AddComponent<CanvasGroup>();
            _speedLinesGroup.alpha = 0f;
            _speedLinesGroup.blocksRaycasts = false;
            _speedLinesGroup.interactable = false;

            const int lineCount = 16;
            _speedLineRects = new RectTransform[lineCount];
            _speedLinePhases = new float[lineCount];

            for (int i = 0; i < lineCount; i++)
            {
                float angleDeg = (i / (float)lineCount) * 360f + Random.Range(-4f, 4f);
                float rad = angleDeg * Mathf.Deg2Rad;

                var lineGo = new GameObject($"SpeedLine_{i}");
                lineGo.transform.SetParent(canvasGo.transform, false);
                var img = lineGo.AddComponent<Image>();
                img.sprite = _speedLineSprite;
                img.raycastTarget = false;
                img.color = (i % 3 == 0) ? new Color(1f, 0.88f, 0.55f, 0.75f) : new Color(1f, 0.98f, 0.92f, 0.65f);

                var rt = img.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(Random.Range(10f, 20f), Random.Range(340f, 520f));
                rt.anchoredPosition = new Vector2(Mathf.Cos(rad) * 440f, Mathf.Sin(rad) * 660f);
                rt.localRotation = Quaternion.Euler(0f, 0f, angleDeg - 90f);

                _speedLineRects[i] = rt;
                _speedLinePhases[i] = i * 0.73f;
            }
        }

        private Texture2D ExtractExistingSoftTexture()
        {
            if (Player != null && Player.DustParticles != null)
            {
                var r = Player.DustParticles.GetComponent<ParticleSystemRenderer>();
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.mainTexture is Texture2D t)
                    return t;
            }
            return null;
        }

        private static Texture2D CreateRadialSoftTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "DinoStudioSoftParticle",
                wrapMode = TextureWrapMode.Clamp
            };
            float half = (size - 1) * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    byte ab = (byte)Mathf.RoundToInt(a * a * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateStarSparkleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "DinoStudioStarSparkle",
                wrapMode = TextureWrapMode.Clamp
            };
            float half = (size - 1) * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x - half) / half);
                    float dy = Mathf.Abs((y - half) / half);
                    float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 1.4f);
                    float crossH = Mathf.Clamp01(1f - dy * 7.5f) * Mathf.Clamp01(1f - dx);
                    float crossV = Mathf.Clamp01(1f - dx * 7.5f) * Mathf.Clamp01(1f - dy);
                    float a = Mathf.Clamp01(Mathf.Max(core * core, Mathf.Max(crossH, crossV)));
                    byte ab = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreatePawprintTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "DinoStudioFieryPaw",
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    // 3-toed dinosaur footprint (heel pad + 3 forward toes)
                    float heel = EllipseMask(nx, ny + 0.34f, 0.36f, 0.30f);
                    float toeMid = EllipseMask(nx, ny - 0.38f, 0.16f, 0.38f);
                    float toeL = EllipseMask(nx + 0.36f, ny - 0.22f, 0.15f, 0.30f);
                    float toeR = EllipseMask(nx - 0.36f, ny - 0.22f, 0.15f, 0.30f);
                    float shape = Mathf.Clamp01(Mathf.Max(Mathf.Max(heel, toeMid), Mathf.Max(toeL, toeR)));
                    // Hollow glowing rim + warm core (just like 00:08.5 - 00:09.5)
                    float rim = Mathf.Clamp01(shape * 2.2f) * (1f - Mathf.Clamp01((shape - 0.42f) * 1.4f));
                    float alpha = Mathf.Clamp01(rim + shape * 0.45f);
                    byte ab = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static float EllipseMask(float x, float y, float rx, float ry)
        {
            float d = (x * x) / (rx * rx) + (y * y) / (ry * ry);
            return Mathf.Clamp01(1f - d);
        }

        private static Texture2D CreateSpeedLineTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "DinoStudioSpeedLine",
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1); // 0 = inner tip, 1 = outer screen edge
                float tipWidth = Mathf.Lerp(0.08f, 1.0f, ny);
                float lenAlpha = Mathf.SmoothStep(0f, 0.35f, ny);
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs((x / (float)(w - 1)) * 2f - 1f);
                    float a = Mathf.Clamp01(1f - nx / Mathf.Max(0.01f, tipWidth)) * lenAlpha;
                    byte ab = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * w + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Material CreateParticleMaterial(Shader shader, Texture2D tex, bool additive)
        {
            var mat = new Material(shader)
            {
                mainTexture = tex
            };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", additive ? (int)BlendMode.One : (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            return mat;
        }

        private ParticleSystem CreateWorldParticleSystem(string goName, Material mat, int maxParticles, float gravityMod, float drag, bool stretched)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravityMod;
            main.startLifetime = 0.5f;
            main.startSpeed = 0f;
            main.startSize = 0.3f;

            var emission = ps.emission;
            emission.enabled = false;

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = drag > 0f;
            limitVel.drag = drag;
            limitVel.multiplyDragByParticleSize = false;
            limitVel.multiplyDragByParticleVelocity = false;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.55f),
                new Keyframe(0.22f, 1.0f),
                new Keyframe(1f, 0.05f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var fadeGrad = new Gradient();
            fadeGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.14f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = new ParticleSystem.MinMaxGradient(fadeGrad);

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            if (stretched)
            {
                rend.renderMode = ParticleSystemRenderMode.Stretch;
                rend.velocityScale = 0.22f;
                rend.lengthScale = 2.5f;
            }

            ps.Play();
            return ps;
        }
    }
}
