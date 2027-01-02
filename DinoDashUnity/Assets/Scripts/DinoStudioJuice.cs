using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DinoDash
{
    /// <summary>
    /// Studio-grade Game Feel & Visual Polish controller matched to BOTH reference videos
    /// (03-gameplay-conceito-vertical.mp4 & 04-gameplay-todos-os-dinos-vertical.mp4):
    /// - REXY: Fiery glowing 3-toed pawprints, flame speed trail, wood plank shatter & radial anime speed lines
    /// - TRIKE: Concentric golden sonic shockwave rings, heavy boulder/dust explosions & massive footfalls
    /// - VELO: Electric cyan + neon magenta supersonic slash rings, speed trail & star-sparkle wake
    /// - ANKYLO: Violet electric energy shockwaves, crackling tail sparks & energized pawprints
    /// - PTERA: Wingtip wind/gold slipstream sparkles, golden solar vortex ring & drifting gold feathers
    /// - GLOBAL: Golden 4-point starbursts on Amber, jump arcs, abyss magma embers & diagonal sky meteor streaks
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
        private MaterialPropertyBlock _ringMpb;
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
        private Texture2D _shockRingTex;
        private Texture2D _speedLineTex;
        private Sprite _speedLineSprite;
        private Material _alphaParticleMat;
        private Material _additiveParticleMat;
        private Material _sparkleParticleMat;
        private Material _pawprintMat;
        private Material _shockRingMat;

        // Fiery / Energized footprint pool (Rexy fire, Ankylo violet energy)
        private const int PawPoolSize = 14;
        private Transform[] _pawTransforms;
        private Renderer[] _pawRenderers;
        private float[] _pawAges;
        private float[] _pawLifetimes;
        private Color[] _pawStartColors;
        private Color[] _pawEndColors;
        private int _pawCursor;

        // Expanding Shockwave / Vortex Ring pool (Trike gold, Velo cyan/magenta, Ankylo violet, Ptera solar)
        private const int RingPoolSize = 8;
        private Transform[] _ringTransforms;
        private Renderer[] _ringRenderers;
        private float[] _ringAges;
        private float[] _ringLifetimes;
        private float[] _ringStartScales;
        private float[] _ringEndScales;
        private float[] _ringSpinSpeeds;
        private bool[] _ringFollowPlayer;
        private Color[] _ringColors;
        private int _ringCursor;

        // Radial anime speed lines UI overlay
        private CanvasGroup _speedLinesGroup;
        private RectTransform[] _speedLineRects;
        private Image[] _speedLineImages;
        private float[] _speedLinePhases;
        private float _speedLinesAlpha;
        private int _lastSpeedLineSpecies = -1;

        // Pre-allocated emit structs & species trail gradients (zero GC per frame)
        private ParticleSystem.EmitParams _emitParams;
        private Gradient[] _speciesDashGradients;
        private Gradient _airTrailGradient;
        private bool _trailWasDashMode;
        private int _trailSpeciesIdx = -1;

        // Impact punch & ambient timers
        private float _impactChromaPulse;
        private float _impactBloomPulse;
        private float _emberAccum;
        private float _meteorAccum;
        private float _airSparkleAccum;
        private float _speciesFxAccum;
        private float _speciesRingCooldown;

        // Palette colors matched to reference videos
        private static readonly Color BoneDustColor = new Color(0.85f, 0.81f, 0.74f, 0.85f);       // #D9CEBC
        private static readonly Color WoodPlankColor = new Color(0.55f, 0.35f, 0.20f, 0.96f);      // #8C5933
        private static readonly Color RockChunkColor = new Color(0.32f, 0.24f, 0.20f, 0.96f);      // #523D33
        private static readonly Color EmberHotColor = new Color(1.0f, 0.42f, 0.10f, 0.92f);        // #FF6B1A
        private static readonly Color EmberCoreColor = new Color(1.0f, 0.89f, 0.50f, 0.98f);       // #FFE380
        private static readonly Color SparkleWhiteGold = new Color(1.0f, 0.96f, 0.72f, 1.0f);      // #FFF5B8
        private static readonly Color VeloCyanNeon = new Color(0.22f, 0.92f, 1.0f, 0.98f);         // #38EBFF
        private static readonly Color VeloMagentaNeon = new Color(0.95f, 0.42f, 1.0f, 0.98f);      // #F26BFF
        private static readonly Color AnkyloVioletNeon = new Color(0.72f, 0.36f, 1.0f, 0.98f);     // #B85CFF
        private static readonly Color AnkyloVioletCore = new Color(0.92f, 0.82f, 1.0f, 0.98f);     // #EBD1FF
        private static readonly Color VignetteCalmColor = new Color(0.06f, 0.04f, 0.08f, 1f);
        private static readonly Color VignetteHeatColor = new Color(0.36f, 0.06f, 0.02f, 1f);

        // Unity recreates managed state during a script reload without calling Awake again.
        private void OnEnable()
        {
            _shadowMpb ??= new MaterialPropertyBlock();
            _pawMpb ??= new MaterialPropertyBlock();
            _ringMpb ??= new MaterialPropertyBlock();
        }

        private void Awake()
        {
            Instance = this;
            _shadowMpb = new MaterialPropertyBlock();
            _pawMpb = new MaterialPropertyBlock();
            _ringMpb = new MaterialPropertyBlock();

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
            BuildShockwaveRingPool();
            BuildSpeedLinesOverlay();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_alphaParticleMat != null) Destroy(_alphaParticleMat);
            if (_additiveParticleMat != null) Destroy(_additiveParticleMat);
            if (_sparkleParticleMat != null) Destroy(_sparkleParticleMat);
            if (_pawprintMat != null) Destroy(_pawprintMat);
            if (_shockRingMat != null) Destroy(_shockRingMat);
            if (_proceduralSoftTex != null) Destroy(_proceduralSoftTex);
            if (_starSparkleTex != null) Destroy(_starSparkleTex);
            if (_pawprintTex != null) Destroy(_pawprintTex);
            if (_shockRingTex != null) Destroy(_shockRingTex);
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
            UpdateShockwaveRings(dt);
            UpdateSpeedLines(dt, unscaledDt);
            UpdateSpeciesSignatureVfx(dt);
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
                int count = isSmashing ? 5 : (weight >= 1.15f ? 4 : 2);
                float baseSpeed = (GameManager != null ? GameManager.WorldSpeed : 16f) * 0.24f;

                Color footTint = DinoPalette.DustWarm;
                if (isSmashing)
                {
                    footTint = species switch
                    {
                        DinoId.Velo => VeloCyanNeon,
                        DinoId.Ankylo => AnkyloVioletNeon,
                        DinoId.Trike => EmberCoreColor,
                        _ => EmberHotColor
                    };
                }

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
                    _emitParams.startSize = Random.Range(0.28f, 0.50f) * weight;
                    _emitParams.startLifetime = Random.Range(0.26f, 0.46f);
                    _emitParams.startColor = footTint;
                    _dustRingPs.Emit(_emitParams, 1);
                }
            }

            // Stamp glowing pawprints on the bridge during Fury Dash / Frenzy (Rexy fire, Ankylo violet, Trike gold)
            if (isSmashing && species != DinoId.Ptera)
            {
                Color startCol = species == DinoId.Ankylo ? AnkyloVioletCore
                    : species == DinoId.Velo ? VeloCyanNeon
                    : EmberCoreColor;
                Color endCol = species == DinoId.Ankylo ? AnkyloVioletNeon
                    : species == DinoId.Velo ? VeloMagentaNeon
                    : DinoPalette.FrenzyFlame;
                StampFieryPawprint(footWorldPos, sideSign, startCol, endCol);
            }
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
            DinoId species = Player != null ? Player.ActiveSpec.Id : DinoId.Rexy;
            if (_dustRingPs != null)
            {
                int ringCount = isDoubleJump ? 10 : 8;
                float radius = isDoubleJump ? 0.35f : 0.28f;
                float radialSpeed = isDoubleJump ? 3.2f : 2.4f;
                Color tint = isDoubleJump
                    ? (species == DinoId.Velo ? VeloCyanNeon : EmberCoreColor)
                    : DinoPalette.DustWarm;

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

            if (_amberSparklePs != null)
            {
                int sparkCount = isDoubleJump ? 12 : 7;
                Color sparkAlt = species == DinoId.Velo ? VeloCyanNeon : EmberCoreColor;
                for (int i = 0; i < sparkCount; i++)
                {
                    _emitParams.position = worldPos + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.1f, 0.8f), Random.Range(-0.35f, 0.25f));
                    _emitParams.velocity = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(1.5f, 4.2f), Random.Range(-2.5f, -0.5f));
                    _emitParams.startSize = Random.Range(0.18f, 0.36f);
                    _emitParams.startLifetime = Random.Range(0.28f, 0.46f);
                    _emitParams.startColor = (i & 1) == 0 ? SparkleWhiteGold : sparkAlt;
                    _amberSparklePs.Emit(_emitParams, 1);
                }
            }

            if (isDoubleJump)
                _impactBloomPulse = Mathf.Max(_impactBloomPulse, 0.22f);
        }

        public void OnLandingImpact(Vector3 worldPos, float impactStrength, bool isFastFallSlam, bool isSeismic)
        {
            float clamped = Mathf.Clamp01(impactStrength);
            DinoId species = Player != null ? Player.ActiveSpec.Id : DinoId.Rexy;

            if (_dustRingPs != null)
            {
                int ringCount = isFastFallSlam ? (isSeismic ? 28 : 22) : Mathf.RoundToInt(Mathf.Lerp(10f, 16f, clamped));
                float ringSpeed = isFastFallSlam ? (isSeismic ? 6.8f : 5.4f) : Mathf.Lerp(2.6f, 4.4f, clamped);
                Color seismicAccent = species == DinoId.Ankylo ? AnkyloVioletNeon : EmberCoreColor;

                for (int i = 0; i < ringCount; i++)
                {
                    float angle = (i / (float)ringCount) * Mathf.PI * 2f + Random.Range(-0.08f, 0.08f);
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);

                    _emitParams.position = new Vector3(worldPos.x + cos * 0.34f, worldPos.y + 0.09f, worldPos.z + sin * 0.34f);
                    _emitParams.velocity = new Vector3(cos * ringSpeed, Random.Range(0.35f, 1.15f), sin * ringSpeed - 1.4f);
                    _emitParams.startSize = isFastFallSlam ? Random.Range(0.46f, 0.78f) : Random.Range(0.34f, 0.56f);
                    _emitParams.startLifetime = isFastFallSlam ? Random.Range(0.40f, 0.60f) : Random.Range(0.32f, 0.50f);
                    _emitParams.startColor = (isSeismic && (i & 1) == 0) ? seismicAccent : DinoPalette.DustWarm;
                    _dustRingPs.Emit(_emitParams, 1);
                }
            }

            // Ankylo violet electric ground shockwave ring on Fast-Fall Seismic Slam (video 00:35 - 00:38)
            if (isFastFallSlam && (isSeismic || species == DinoId.Ankylo))
            {
                SpawnShockwaveRing(
                    worldPos + Vector3.up * 0.16f,
                    Quaternion.Euler(90f, 0f, 0f),
                    1.0f, 7.2f, 0.42f, 180f, false, AnkyloVioletNeon);
                SpawnShockwaveRing(
                    worldPos + Vector3.up * 0.22f,
                    Quaternion.Euler(90f, 0f, 0f),
                    0.6f, 5.4f, 0.32f, -220f, false, AnkyloVioletCore);
            }

            if (_splinterPs != null && (isFastFallSlam || clamped > 0.55f))
            {
                int splinterCount = isFastFallSlam ? 14 : 6;
                EmitSplinters(worldPos + Vector3.up * 0.12f, splinterCount, isFastFallSlam ? 1.25f : 0.8f, species == DinoId.Trike);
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
            DinoId species = Player != null ? Player.ActiveSpec.Id : DinoId.Rexy;

            _impactChromaPulse = Mathf.Max(_impactChromaPulse, 0.34f * clamped);
            _impactBloomPulse = Mathf.Max(_impactBloomPulse, 0.54f * clamped);

            // Species-specific signature shockwave rings (matched to 04-gameplay-todos-os-dinos-vertical.mp4!)
            SpawnSpeciesSignatureBurst(worldPos, species, clamped);

            if (emitBoneSplinters && _splinterPs != null)
                EmitSplinters(worldPos, Mathf.RoundToInt(14f * clamped), clamped * 1.15f, species == DinoId.Trike);

            if (emitBoneSplinters && _dustRingPs != null)
            {
                Color accent = species switch
                {
                    DinoId.Velo => VeloCyanNeon,
                    DinoId.Ankylo => AnkyloVioletNeon,
                    DinoId.Trike => EmberCoreColor,
                    _ => EmberHotColor
                };
                for (int i = 0; i < 12; i++)
                {
                    float angle = (i / 12f) * Mathf.PI * 2f;
                    _emitParams.position = worldPos + new Vector3(Mathf.Cos(angle) * 0.4f, Random.Range(-0.2f, 0.4f), Random.Range(-0.2f, 0.3f));
                    _emitParams.velocity = new Vector3(Mathf.Cos(angle) * Random.Range(2.5f, 5.5f), Random.Range(0.8f, 2.8f), Random.Range(-4.5f, -1.5f));
                    _emitParams.startSize = Random.Range(0.45f, 0.82f);
                    _emitParams.startLifetime = Random.Range(0.36f, 0.58f);
                    _emitParams.startColor = (i % 3 == 0) ? accent : DinoPalette.DustWarm;
                    _dustRingPs.Emit(_emitParams, 1);
                }
            }
        }

        private void SpawnSpeciesSignatureBurst(Vector3 pos, DinoId species, float scale)
        {
            switch (species)
            {
                case DinoId.Trike:
                    // Concentric golden sonic shockwave rings (video 00:17)
                    SpawnShockwaveRing(pos + Vector3.forward * 0.5f, Quaternion.identity, 0.8f, 5.8f * scale, 0.38f, 90f, true, SparkleWhiteGold);
                    SpawnShockwaveRing(pos + Vector3.forward * 0.9f, Quaternion.identity, 0.5f, 4.2f * scale, 0.30f, -120f, true, DinoPalette.AmberGold);
                    break;

                case DinoId.Velo:
                    // Diagonal cyan + neon magenta supersonic slash rings (video 00:28 - 00:29)
                    SpawnShockwaveRing(pos, Quaternion.Euler(15f, 0f, 38f), 0.9f, 5.4f * scale, 0.28f, 280f, true, VeloMagentaNeon);
                    SpawnShockwaveRing(pos, Quaternion.Euler(-15f, 0f, -38f), 0.7f, 4.6f * scale, 0.24f, -320f, true, VeloCyanNeon);
                    break;

                case DinoId.Ankylo:
                    // Violet electric hexagonal shield pulse + ground shockwave (video 00:35 - 00:38)
                    SpawnShockwaveRing(pos, Quaternion.Euler(90f, 0f, 0f), 1.0f, 6.4f * scale, 0.38f, 160f, false, AnkyloVioletNeon);
                    SpawnShockwaveRing(pos, Quaternion.identity, 0.9f, 4.2f * scale, 0.32f, -180f, true, AnkyloVioletCore);
                    break;

                case DinoId.Ptera:
                    // Golden solar vortex ring around wings (video 00:47 - 00:49)
                    SpawnShockwaveRing(pos, Quaternion.identity, 1.1f, 5.6f * scale, 0.42f, 200f, true, SparkleWhiteGold);
                    SpawnShockwaveRing(pos, Quaternion.Euler(0f, 0f, 45f), 0.8f, 4.4f * scale, 0.34f, -160f, true, EmberHotColor);
                    break;

                default: // Rexy
                    SpawnShockwaveRing(pos, Quaternion.identity, 0.8f, 4.4f * scale, 0.26f, 140f, true, EmberHotColor);
                    break;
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
            int speciesIdx = Mathf.Clamp(Player.SelectedDinoIndex, 0, _speciesDashGradients.Length - 1);

            SpeedTrail.emitting = active;

            if (_trailSpeciesIdx != speciesIdx || _trailWasDashMode != highEnergy)
            {
                _trailSpeciesIdx = speciesIdx;
                _trailWasDashMode = highEnergy;
                SpeedTrail.colorGradient = highEnergy ? _speciesDashGradients[speciesIdx] : _airTrailGradient;
                SpeedTrail.time = highEnergy ? 0.38f : 0.22f;
                SpeedTrail.widthMultiplier = highEnergy ? 0.90f : 0.36f;
            }
        }

        private void UpdateSpeciesSignatureVfx(float dt)
        {
            if (GameManager.State != GameState.Playing || dt <= 0f) return;

            DinoId species = Player.ActiveSpec.Id;
            bool smashing = Player.IsSmashing;
            Vector3 p = Player.transform.position;

            if (_speciesRingCooldown > 0f) _speciesRingCooldown -= dt;

            // Continuous species aura / wingtip / tail sparkles during Dash, Frenzy, Shield or Glide
            bool emitSpeciesParticles = smashing || (species == DinoId.Ptera && !Player.IsGrounded) || (species == DinoId.Ankylo && Player.HasShield);
            if (!emitSpeciesParticles || _amberSparklePs == null) return;

            float rate = smashing ? 28f : 14f;
            _speciesFxAccum += dt * rate;
            int toEmit = Mathf.Min(4, Mathf.FloorToInt(_speciesFxAccum));
            if (toEmit > 0)
            {
                _speciesFxAccum -= toEmit;
                float dragZ = -GameManager.WorldSpeed * 0.45f;

                for (int i = 0; i < toEmit; i++)
                {
                    if (species == DinoId.Ptera)
                    {
                        // Wingtip slipstream & golden feathers (video 00:42 - 00:49)
                        float wingSide = (i & 1) == 0 ? -1.35f : 1.35f;
                        _emitParams.position = new Vector3(p.x + wingSide, p.y + 0.85f + Random.Range(-0.15f, 0.25f), p.z - 0.25f);
                        _emitParams.velocity = new Vector3(wingSide * Random.Range(0.2f, 1.1f), Random.Range(-0.4f, 0.9f), dragZ);
                        _emitParams.startSize = smashing ? Random.Range(0.26f, 0.52f) : Random.Range(0.16f, 0.32f);
                        _emitParams.startLifetime = Random.Range(0.32f, 0.56f);
                        _emitParams.startColor = (i & 1) == 0 ? SparkleWhiteGold : DinoPalette.AmberGold;
                        _amberSparklePs.Emit(_emitParams, 1);
                    }
                    else if (species == DinoId.Velo)
                    {
                        // Cyan + Magenta electric star wake (video 00:27 - 00:29)
                        _emitParams.position = new Vector3(p.x + Random.Range(-0.65f, 0.65f), p.y + Random.Range(0.35f, 1.25f), p.z - 0.3f);
                        _emitParams.velocity = new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.3f, 2.0f), dragZ * 1.15f);
                        _emitParams.startSize = Random.Range(0.22f, 0.46f);
                        _emitParams.startLifetime = Random.Range(0.22f, 0.40f);
                        _emitParams.startColor = (i & 1) == 0 ? VeloCyanNeon : VeloMagentaNeon;
                        _amberSparklePs.Emit(_emitParams, 1);
                    }
                    else if (species == DinoId.Ankylo)
                    {
                        // Crackling violet tail electricity (video 00:36 - 00:39)
                        _emitParams.position = new Vector3(p.x + Random.Range(-0.55f, 0.55f), p.y + Random.Range(0.35f, 1.05f), p.z - 0.85f);
                        _emitParams.velocity = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.6f, 2.2f), dragZ * 0.7f);
                        _emitParams.startSize = Random.Range(0.20f, 0.42f);
                        _emitParams.startLifetime = Random.Range(0.20f, 0.38f);
                        _emitParams.startColor = (i & 1) == 0 ? AnkyloVioletCore : AnkyloVioletNeon;
                        _amberSparklePs.Emit(_emitParams, 1);
                    }
                    else if (species == DinoId.Trike)
                    {
                        // Golden horn sparks during charge (video 00:15 - 00:17)
                        _emitParams.position = new Vector3(p.x + Random.Range(-0.7f, 0.7f), p.y + Random.Range(0.5f, 1.4f), p.z + 0.5f);
                        _emitParams.velocity = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.4f, 1.8f), dragZ);
                        _emitParams.startSize = Random.Range(0.22f, 0.44f);
                        _emitParams.startLifetime = Random.Range(0.24f, 0.42f);
                        _emitParams.startColor = (i & 1) == 0 ? SparkleWhiteGold : DinoPalette.AmberGold;
                        _amberSparklePs.Emit(_emitParams, 1);
                    }
                }
            }

            // Periodic pulsing vortex/shockwave ring while dashing!
            if (smashing && _speciesRingCooldown <= 0f)
            {
                if (species == DinoId.Trike)
                {
                    _speciesRingCooldown = 0.24f;
                    SpawnShockwaveRing(p + new Vector3(0f, 0.9f, 0.8f), Quaternion.identity, 0.6f, 4.6f, 0.30f, 95f, true, SparkleWhiteGold);
                }
                else if (species == DinoId.Velo)
                {
                    _speciesRingCooldown = 0.20f;
                    SpawnShockwaveRing(p + Vector3.up * 0.9f, Quaternion.Euler(0f, 0f, Random.Range(-45f, 45f)), 0.7f, 4.4f, 0.22f, 300f, true, VeloMagentaNeon);
                }
                else if (species == DinoId.Ptera)
                {
                    _speciesRingCooldown = 0.28f;
                    SpawnShockwaveRing(p + Vector3.up * 0.9f, Quaternion.identity, 1.0f, 5.2f, 0.36f, 180f, true, SparkleWhiteGold);
                }
            }
        }

        private void StampFieryPawprint(Vector3 footPos, float sideSign, Color startCol, Color endCol)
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
            _pawStartColors[idx] = startCol;
            _pawEndColors[idx] = endCol;

            _pawMpb.SetColor(BaseColorId, startCol);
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
                Color c = Color.Lerp(_pawStartColors[i], _pawEndColors[i], norm);
                c.a = alpha * 0.95f;
                _pawMpb.SetColor(BaseColorId, c);
                _pawRenderers[i].SetPropertyBlock(_pawMpb);
            }
        }

        private void SpawnShockwaveRing(Vector3 worldPos, Quaternion rot, float startScale, float endScale, float lifetime, float spinDegPerSec, bool followPlayer, Color color)
        {
            if (_ringTransforms == null) return;
            int idx = _ringCursor;
            _ringCursor = (_ringCursor + 1) % RingPoolSize;

            var t = _ringTransforms[idx];
            t.gameObject.SetActive(true);
            t.position = worldPos;
            t.rotation = rot;
            t.localScale = new Vector3(startScale, startScale, 1f);

            _ringAges[idx] = 0f;
            _ringLifetimes[idx] = lifetime;
            _ringStartScales[idx] = startScale;
            _ringEndScales[idx] = endScale;
            _ringSpinSpeeds[idx] = spinDegPerSec;
            _ringFollowPlayer[idx] = followPlayer;
            _ringColors[idx] = color;

            _ringMpb.SetColor(BaseColorId, color);
            _ringRenderers[idx].SetPropertyBlock(_ringMpb);
        }

        private void UpdateShockwaveRings(float dt)
        {
            if (_ringTransforms == null || dt <= 0f) return;
            float scrollZ = (GameManager.State == GameState.Playing) ? GameManager.WorldSpeed * dt : 0f;
            Vector3 playerPos = Player.transform.position;

            for (int i = 0; i < RingPoolSize; i++)
            {
                if (_ringLifetimes[i] <= 0f) continue;

                _ringAges[i] += dt;
                float norm = _ringAges[i] / _ringLifetimes[i];
                if (norm >= 1f)
                {
                    _ringLifetimes[i] = 0f;
                    _ringTransforms[i].gameObject.SetActive(false);
                    continue;
                }

                var t = _ringTransforms[i];
                if (_ringFollowPlayer[i])
                {
                    t.position = new Vector3(playerPos.x, playerPos.y + 0.95f, playerPos.z + 0.35f);
                }
                else
                {
                    Vector3 pos = t.position;
                    pos.z -= scrollZ;
                    t.position = pos;
                }

                float eased = 1f - (1f - norm) * (1f - norm);
                float s = Mathf.Lerp(_ringStartScales[i], _ringEndScales[i], eased);
                t.localScale = new Vector3(s, s, 1f);
                t.Rotate(0f, 0f, _ringSpinSpeeds[i] * dt, Space.Self);

                Color c = _ringColors[i];
                c.a = (1f - norm) * (1f - norm * 0.5f);
                _ringMpb.SetColor(BaseColorId, c);
                _ringRenderers[i].SetPropertyBlock(_ringMpb);
            }
        }

        private void UpdateSpeedLines(float dt, float unscaledDt)
        {
            if (_speedLinesGroup == null) return;
            bool playing = GameManager.State == GameState.Playing;
            bool highEnergy = playing && (Player.IsSmashing || Player.FrenzyTimer > 0f);
            float targetAlpha = highEnergy ? 0.85f : Mathf.Clamp01(_impactChromaPulse * 1.4f);

            int speciesIdx = Player.SelectedDinoIndex;
            if (_lastSpeedLineSpecies != speciesIdx && _speedLineImages != null)
            {
                _lastSpeedLineSpecies = speciesIdx;
                DinoId sp = Player.ActiveSpec.Id;
                Color primary = sp == DinoId.Velo ? new Color(0.25f, 0.92f, 1f, 0.78f)
                    : sp == DinoId.Ankylo ? new Color(0.76f, 0.45f, 1f, 0.78f)
                    : new Color(1f, 0.98f, 0.92f, 0.68f);
                Color accent = sp == DinoId.Velo ? new Color(0.95f, 0.42f, 1f, 0.82f)
                    : sp == DinoId.Ankylo ? new Color(0.95f, 0.86f, 1f, 0.80f)
                    : new Color(1f, 0.88f, 0.55f, 0.78f);

                for (int i = 0; i < _speedLineImages.Length; i++)
                    _speedLineImages[i].color = (i % 3 == 0) ? accent : primary;
            }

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
            DinoId sp = Player.ActiveSpec.Id;
            Color alt = sp == DinoId.Velo ? VeloCyanNeon : EmberCoreColor;

            for (int i = 0; i < toEmit; i++)
            {
                _emitParams.position = new Vector3(p.x + Random.Range(-0.45f, 0.45f), p.y + Random.Range(0.2f, 1.0f), p.z - 0.35f);
                _emitParams.velocity = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-1.2f, 0.4f), -GameManager.WorldSpeed * 0.35f);
                _emitParams.startSize = Random.Range(0.16f, 0.32f);
                _emitParams.startLifetime = Random.Range(0.22f, 0.38f);
                _emitParams.startColor = (i & 1) == 0 ? SparkleWhiteGold : alt;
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
                float baseChroma = highEnergy ? 0.14f : Mathf.Lerp(0f, 0.06f, tension);
                float targetChroma = Mathf.Clamp(baseChroma + _impactChromaPulse * 0.35f, 0f, 0.24f);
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

        private void EmitSplinters(Vector3 origin, int count, float forceScale, bool rockChunks)
        {
            Color primaryDebris = rockChunks ? RockChunkColor : WoodPlankColor;
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float horiz = Random.Range(2.2f, 6.2f) * forceScale;
                _emitParams.position = origin + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0f, 0.45f), Random.Range(-0.25f, 0.25f));
                _emitParams.velocity = new Vector3(Mathf.Cos(angle) * horiz, Random.Range(3.8f, 8.5f) * forceScale, Mathf.Sin(angle) * horiz - 3.5f);
                _emitParams.startSize = Random.Range(0.22f, 0.48f);
                _emitParams.startLifetime = Random.Range(0.42f, 0.74f);
                _emitParams.startColor = (i % 4 == 0) ? EmberCoreColor : ((i & 1) == 0 ? primaryDebris : BoneDustColor);
                _splinterPs.Emit(_emitParams, 1);
            }
        }

        private static float GetSpeciesWeight(DinoId species)
        {
            return species switch
            {
                DinoId.Ankylo => 1.32f,
                DinoId.Trike => 1.28f,
                DinoId.Rexy => 1.12f,
                DinoId.Velo => 0.85f,
                DinoId.Ptera => 0.78f,
                _ => 1.0f
            };
        }

        private void BuildTrailGradients()
        {
            _speciesDashGradients = new Gradient[5];

            // 0 = Rexy (Fiery Flame)
            _speciesDashGradients[0] = MakeTrailGradient(EmberCoreColor, DinoPalette.AccentOrange, DinoPalette.FrenzyFlame);
            // 1 = Velo (Electric Cyan + Neon Magenta)
            _speciesDashGradients[1] = MakeTrailGradient(Color.white, VeloCyanNeon, VeloMagentaNeon);
            // 2 = Trike (Seismic Gold)
            _speciesDashGradients[2] = MakeTrailGradient(SparkleWhiteGold, DinoPalette.AmberGold, DinoPalette.AccentOrange);
            // 3 = Ankylo (Violet Electric Energy)
            _speciesDashGradients[3] = MakeTrailGradient(AnkyloVioletCore, AnkyloVioletNeon, new Color(0.42f, 0.12f, 0.78f, 1f));
            // 4 = Ptera (Solar Gold)
            _speciesDashGradients[4] = MakeTrailGradient(Color.white, SparkleWhiteGold, DinoPalette.AmberGold);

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

        private static Gradient MakeTrailGradient(Color c0, Color c1, Color c2)
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(c0, 0f),
                    new GradientColorKey(c1, 0.42f),
                    new GradientColorKey(c2, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.98f, 0f),
                    new GradientAlphaKey(0.78f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            return g;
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
            _amberSparklePs = CreateWorldParticleSystem("StudioAmberSparkles", _sparkleParticleMat, 160, 0.2f, 1.2f, false);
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
            _pawStartColors = new Color[PawPoolSize];
            _pawEndColors = new Color[PawPoolSize];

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

        private void BuildShockwaveRingPool()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (unlitShader == null) return;

            _shockRingTex = CreateShockwaveRingTexture(64);
            _shockRingMat = CreateParticleMaterial(unlitShader, _shockRingTex, true);

            _ringTransforms = new Transform[RingPoolSize];
            _ringRenderers = new Renderer[RingPoolSize];
            _ringAges = new float[RingPoolSize];
            _ringLifetimes = new float[RingPoolSize];
            _ringStartScales = new float[RingPoolSize];
            _ringEndScales = new float[RingPoolSize];
            _ringSpinSpeeds = new float[RingPoolSize];
            _ringFollowPlayer = new bool[RingPoolSize];
            _ringColors = new Color[RingPoolSize];

            var root = new GameObject("StudioShockwaveRings").transform;
            root.SetParent(transform, false);

            for (int i = 0; i < RingPoolSize; i++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = $"Ring_{i}";
                var col = quad.GetComponent<Collider>();
                if (col != null) Destroy(col);
                quad.transform.SetParent(root, false);
                quad.SetActive(false);

                var rend = quad.GetComponent<Renderer>();
                rend.sharedMaterial = _shockRingMat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;

                _ringTransforms[i] = quad.transform;
                _ringRenderers[i] = rend;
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
            _speedLineImages = new Image[lineCount];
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
                _speedLineImages[i] = img;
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

        private static Texture2D CreateShockwaveRingTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "DinoStudioShockwaveRing",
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
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerRing = Mathf.Clamp01(1f - Mathf.Abs(r - 0.80f) / 0.16f);
                    float innerRing = Mathf.Clamp01(1f - Mathf.Abs(r - 0.56f) / 0.08f) * 0.55f;
                    float a = Mathf.Clamp01(outerRing * outerRing + innerRing);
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
                    float heel = EllipseMask(nx, ny + 0.34f, 0.36f, 0.30f);
                    float toeMid = EllipseMask(nx, ny - 0.38f, 0.16f, 0.38f);
                    float toeL = EllipseMask(nx + 0.36f, ny - 0.22f, 0.15f, 0.30f);
                    float toeR = EllipseMask(nx - 0.36f, ny - 0.22f, 0.15f, 0.30f);
                    float shape = Mathf.Clamp01(Mathf.Max(Mathf.Max(heel, toeMid), Mathf.Max(toeL, toeR)));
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
                float ny = y / (float)(h - 1);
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
