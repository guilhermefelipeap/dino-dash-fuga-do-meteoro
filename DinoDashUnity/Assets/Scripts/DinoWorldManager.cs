using System.Collections.Generic;
using UnityEngine;

namespace DinoDash
{
    public enum ObstacleKind
    {
        Log,
        Boulder,
        RockPillar,
        Pterodactyl,
        Meteor,
        LavaGeyser
    }

    public enum CollectibleKind
    {
        Amber,
        RareEgg,
        PowerMagnet,
        PowerShield,
        PowerFrenzy
    }

    public class ActiveObstacle
    {
        public ObstacleKind Kind;
        public GameObject Root;
        public Transform WingL;
        public Transform WingR;
        public Transform PlumePivot;
        public GameObject WarningRing;
        public float Width;
        public float Height;
        public float ExtraSpeed;
        public float WingPhase;
        public float VelX;
        public float VelY;
        public float WarnTimer;
        public bool CloseCallAwarded;
        public bool HitProcessed;
    }

    public class ActivePlatform
    {
        public GameObject Root;
        public float HalfWidth;
        public float SurfaceY;
    }

    public class ActiveCollectible
    {
        public CollectibleKind Kind;
        public GameObject Root;
        public float BaseY;
        public float BobPhase;
        public float Radius;
    }

    /// <summary>
    /// Full 2.5D World Director: 4 biomes, High/Low routes, 6 obstacle/enemy types (including Lava Geysers),
    /// ALL 3 Biome Boss Chases (Apex Alpha, Quetzalcoatlus Aerial Boss, Colosso Volcanic Eruption),
    /// Climatic Micro-Events (Storm Wind, Ash Rain, Seismic Tremor), and Ankylo Seismic Slam shockwave!
    /// </summary>
    public class DinoWorldManager : MonoBehaviour
    {
        [Header("3D Prefab Templates (Wired by Scene Builder)")]
        public GameObject PrefabLog;
        public GameObject PrefabBoulder;
        public GameObject PrefabRockPillar;
        public GameObject PrefabBridge;
        public GameObject PrefabPterodactyl;
        public GameObject PrefabMeteor;
        public GameObject PrefabLavaGeyser;
        public GameObject PrefabAmber;
        public GameObject PrefabEgg;
        public GameObject PrefabPalmTree;
        public GameObject PrefabFossilRib;
        public GameObject PrefabBossApex;
        public GameObject PrefabBossQuetz;

        [Header("Terrain & Biome Materials")]
        public Renderer[] GroundTrackSegments;
        public Renderer ValleyFloorRenderer;
        public Renderer[] FarMountainRenderers;
        public Texture2D[] BiomeGroundTextures;
        public Light KeyDirectionalLight;
        public Material SkyboxMat;
        public Renderer MeteorSkyRenderer;
        public Transform ShockwaveWall;
        public Light ShockwaveLight;
        public ParticleSystem ForegroundEmbers;

        private DinoGameManager _gm;
        private readonly List<ActiveObstacle> _obstacles = new List<ActiveObstacle>();
        private readonly List<ActivePlatform> _platforms = new List<ActivePlatform>();
        private readonly List<ActiveCollectible> _collectibles = new List<ActiveCollectible>();
        private readonly List<Transform> _midgroundScenery = new List<Transform>();
        private readonly List<Transform> _backgroundScenery = new List<Transform>();

        // Boss Chase state (cycles Jungle -> Canyon -> Volcanic)
        private GameObject _activeApexBoss;
        private GameObject _activeQuetzBoss;
        private Transform _quetzWingL;
        private Transform _quetzWingR;
        private GameObject _quetzDiveRing;

        public BossKind ActiveBoss { get; private set; } = BossKind.None;
        public bool IsBossChaseActive => ActiveBoss != BossKind.None;
        public int CurrentBiomeIndex => _currBiomeIdx;
        public ClimateEvent ActiveClimate { get; private set; } = ClimateEvent.None;

        private float _bossTimer;
        private float _bossActionCooldown;
        private float _bossX = -14f;
        private float _quetzY = 6.2f;
        private float _quetzDivePhase;
        private int _nextBossMilestone = 380;
        private int _bossCycleIndex;

        // Climate Micro-Event state
        private float _climateCooldown = 22f;
        private float _climateTimer;
        private float _tremorTick;

        // Spawner timers
        private float _obstacleTimer = 1.4f;
        private float _collectibleTimer = 0.7f;
        private float _platformTimer = 3.2f;
        private float _powerupTimer = 9.5f;

        private int _prevBiomeIdx;
        private int _currBiomeIdx;
        private float _biomeBlend = 1f;
        private float _trackUvOffset;

        private Material _matPowerMagnet;
        private Material _matPowerShield;
        private Material _matPowerFrenzy;
        private Material _matWarnRing;

        public void Initialize(DinoGameManager gm)
        {
            _gm = gm;
            CreateRuntimeMaterials();
            SpawnInitialScenery();
            ApplyBiomeVisuals(0, 0, 1f);
            ResetWorld();
        }

        private void CreateRuntimeMaterials()
        {
            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            var unlitShader = Shader.Find("Universal Render Pipeline/Unlit");

            _matPowerMagnet = MakeEmissiveMat(litShader, DinoPalette.MagnetViolet, 1.8f);
            _matPowerShield = MakeEmissiveMat(litShader, DinoPalette.ShieldCyan, 1.8f);
            _matPowerFrenzy = MakeEmissiveMat(litShader, DinoPalette.FrenzyFlame, 2.2f);

            _matWarnRing = new Material(unlitShader != null ? unlitShader : litShader);
            _matWarnRing.SetColor("_BaseColor", DinoPalette.FrenzyFlame);
        }

        private static Material MakeEmissiveMat(Shader shader, Color col, float emIntensity)
        {
            var m = new Material(shader);
            m.SetColor("_BaseColor", col);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col * emIntensity);
            return m;
        }

        private void SpawnInitialScenery()
        {
            for (int i = 0; i < 9; i++)
            {
                float x = -14f + i * 7.8f + Random.Range(-1.0f, 1.0f);
                float z = Random.Range(6.4f, 11.4f);
                GameObject src = (i % 3 == 0 && PrefabRockPillar != null) ? PrefabRockPillar : PrefabPalmTree;
                if (src == null) continue;
                var go = Instantiate(src, new Vector3(x, -0.25f, z), Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f), transform);
                go.transform.localScale = Vector3.one * Random.Range(0.85f, 1.25f);
                go.SetActive(true);
                _midgroundScenery.Add(go.transform);
            }

            for (int i = 0; i < 8; i++)
            {
                float x = -18f + i * 9.5f;
                float z = Random.Range(15.5f, 24.0f);
                GameObject src = (i % 4 == 0 && PrefabFossilRib != null) ? PrefabFossilRib
                    : (i % 2 == 0 && PrefabRockPillar != null) ? PrefabRockPillar
                    : PrefabPalmTree;
                if (src == null) continue;
                var go = Instantiate(src, new Vector3(x, -0.45f, z), Quaternion.Euler(0f, Random.Range(-20f, 20f), 0f), transform);
                go.transform.localScale = Vector3.one * Random.Range(1.45f, 2.2f);
                go.SetActive(true);
                _backgroundScenery.Add(go.transform);
            }

            if (PrefabBossApex != null)
            {
                _activeApexBoss = Instantiate(PrefabBossApex, new Vector3(-18f, 0f, 0.8f), PrefabBossApex.transform.rotation, transform);
                _activeApexBoss.SetActive(false);
            }

            if (PrefabBossQuetz != null)
            {
                _activeQuetzBoss = Instantiate(PrefabBossQuetz, new Vector3(18f, 7f, 0.2f), PrefabBossQuetz.transform.rotation, transform);
                _quetzWingL = _activeQuetzBoss.transform.Find("Wing_L");
                _quetzWingR = _activeQuetzBoss.transform.Find("Wing_R");
                _activeQuetzBoss.SetActive(false);
            }

            _quetzDiveRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(_quetzDiveRing.GetComponent<Collider>());
            _quetzDiveRing.transform.SetParent(transform, false);
            _quetzDiveRing.transform.localScale = new Vector3(2.8f, 0.03f, 2.2f);
            _quetzDiveRing.GetComponent<Renderer>().sharedMaterial = _matWarnRing;
            _quetzDiveRing.SetActive(false);
        }

        public void ResetWorld()
        {
            foreach (var o in _obstacles)
            {
                if (o.Root != null) Destroy(o.Root);
                if (o.WarningRing != null) Destroy(o.WarningRing);
            }
            _obstacles.Clear();

            foreach (var p in _platforms)
                if (p.Root != null) Destroy(p.Root);
            _platforms.Clear();

            foreach (var c in _collectibles)
                if (c.Root != null) Destroy(c.Root);
            _collectibles.Clear();

            ActiveBoss = BossKind.None;
            _bossTimer = 0f;
            _bossX = -16f;
            _nextBossMilestone = 380;
            _bossCycleIndex = 0;
            if (_activeApexBoss != null) _activeApexBoss.SetActive(false);
            if (_activeQuetzBoss != null) _activeQuetzBoss.SetActive(false);
            if (_quetzDiveRing != null) _quetzDiveRing.SetActive(false);

            ActiveClimate = ClimateEvent.None;
            _climateCooldown = 22f;
            _climateTimer = 0f;

            _obstacleTimer = 1.5f;
            _collectibleTimer = 0.65f;
            _platformTimer = 2.8f;
            _powerupTimer = 9.0f;

            _prevBiomeIdx = 0;
            _currBiomeIdx = 0;
            _biomeBlend = 1f;
            ApplyBiomeVisuals(0, 0, 1f);

            SpawnBridgeWithAmbers(15f);
        }

        public float GetSupportPlatformHeight(float playerX, float playerY)
        {
            for (int i = 0; i < _platforms.Count; i++)
            {
                var p = _platforms[i];
                if (p.Root == null) continue;
                float px = p.Root.transform.position.x;
                if (Mathf.Abs(playerX - px) <= p.HalfWidth + 0.35f)
                    return p.SurfaceY;
            }
            return 0f;
        }

        /// <summary>
        /// Ankylo Passive (Impacto de Clava): shatters all obstacles within radius on Fast-Fall landing!
        /// </summary>
        public int TriggerSeismicSlamShockwave(float centerX, float radius)
        {
            int count = 0;
            for (int i = _obstacles.Count - 1; i >= 0; i--)
            {
                var o = _obstacles[i];
                if (o.Root == null) continue;
                if (Mathf.Abs(o.Root.transform.position.x - centerX) <= radius)
                {
                    _gm.OnObstacleSmashed(o.Root.transform.position, true);
                    Destroy(o.Root);
                    if (o.WarningRing != null) Destroy(o.WarningRing);
                    _obstacles.RemoveAt(i);
                    count++;
                }
            }
            return count;
        }

        public void TickWorld(float dt, float speed, bool isPlaying)
        {
            float scrollSpeed = isPlaying ? speed : 2.2f;
            _trackUvOffset += scrollSpeed * dt * 0.14f;

            if (GroundTrackSegments != null)
            {
                for (int i = 0; i < GroundTrackSegments.Length; i++)
                {
                    if (GroundTrackSegments[i] != null && GroundTrackSegments[i].sharedMaterial != null)
                        GroundTrackSegments[i].sharedMaterial.SetTextureOffset("_BaseMap", new Vector2(_trackUvOffset, 0f));
                }
            }

            ScrollSceneryList(_midgroundScenery, scrollSpeed * 0.52f * dt, -22f, 48f);
            ScrollSceneryList(_backgroundScenery, scrollSpeed * 0.24f * dt, -26f, 54f);

            if (ShockwaveWall != null)
            {
                float targetX = isPlaying ? Mathf.Lerp(-8.8f, -2.4f, _gm.ShockwaveTension) : -10.5f;
                Vector3 pos = ShockwaveWall.position;
                pos.x = Mathf.Lerp(pos.x, targetX, dt * 4f);
                ShockwaveWall.position = pos;
                if (ShockwaveLight != null)
                    ShockwaveLight.intensity = Mathf.Lerp(2.5f, 8.5f, _gm.ShockwaveTension) + Mathf.Sin(Time.time * 12f) * 0.6f;
            }

            if (!isPlaying) return;

            // Biome progression every 400m
            int desiredBiome = Mathf.FloorToInt(_gm.Distance / 400f) % DinoPalette.Biomes.Length;
            if (desiredBiome != _currBiomeIdx)
            {
                _prevBiomeIdx = _currBiomeIdx;
                _currBiomeIdx = desiredBiome;
                _biomeBlend = 0f;
                _gm.OnBiomeChanged(_currBiomeIdx);
            }
            if (_biomeBlend < 1f)
            {
                _biomeBlend = Mathf.Min(1f, _biomeBlend + dt * 0.45f);
                ApplyBiomeVisuals(_prevBiomeIdx, _currBiomeIdx, _biomeBlend);
            }

            // Climatic Micro-Events
            TickClimateEvents(dt);

            // Boss Chase trigger (~380m -> Apex Alpha, ~780m -> Quetzalcoatlus, ~1180m -> Colosso Eruption)
            if (ActiveBoss == BossKind.None && _gm.Distance >= _nextBossMilestone)
            {
                BossKind nextKind = (_bossCycleIndex % 3) switch
                {
                    0 => BossKind.ApexAlpha,
                    1 => BossKind.Quetzalcoatlus,
                    _ => BossKind.ColossoEruption
                };
                _bossCycleIndex++;
                _nextBossMilestone += 400;
                StartBossChase(nextKind);
            }
            if (ActiveBoss != BossKind.None)
                TickBossChase(dt);

            // Spawners
            _obstacleTimer -= dt;
            if (_obstacleTimer <= 0f)
            {
                SpawnObstacle();
                float minGap = Mathf.Max(0.70f, 1.55f - _gm.Distance * 0.00045f);
                _obstacleTimer = minGap + Random.Range(0.25f, 0.72f);
            }

            _platformTimer -= dt;
            if (_platformTimer <= 0f)
            {
                SpawnBridgeWithAmbers(30f);
                _platformTimer = ActiveBoss == BossKind.ColossoEruption ? Random.Range(3.2f, 4.8f) : Random.Range(5.2f, 8.2f);
            }

            _collectibleTimer -= dt;
            if (_collectibleTimer <= 0f)
            {
                SpawnCollectibleArc();
                _collectibleTimer = Random.Range(1.7f, 2.8f);
            }

            _powerupTimer -= dt;
            if (_powerupTimer <= 0f)
            {
                SpawnPowerupOrb();
                _powerupTimer = Random.Range(12f, 18f);
            }

            TickPlatforms(dt, scrollSpeed);
            TickObstacles(dt, scrollSpeed);
            TickCollectibles(dt, scrollSpeed);
        }

        private void TickClimateEvents(float dt)
        {
            if (ActiveClimate == ClimateEvent.None)
            {
                _climateCooldown -= dt;
                if (_climateCooldown <= 0f && ActiveBoss == BossKind.None)
                {
                    ActiveClimate = (ClimateEvent)Random.Range(1, 4);
                    _climateTimer = 13f;
                    _climateCooldown = 28f;
                    string label = ActiveClimate == ClimateEvent.StormWind ? "VENTO DE TEMPESTADE! (+SALTO)"
                        : ActiveClimate == ClimateEvent.AshRain ? "CHUVA DE CINZAS!"
                        : "TREMOR SÍSMICO!";
                    _gm.SpawnCallout(new Vector3(0f, 3.4f, 0f), label, DinoPalette.AmberBright);
                    ApplyClimateParticles(true);
                }
            }
            else
            {
                _climateTimer -= dt;
                if (ActiveClimate == ClimateEvent.SeismicTremor)
                {
                    _tremorTick -= dt;
                    if (_tremorTick <= 0f)
                    {
                        _tremorTick = 1.6f;
                        _gm.TriggerShake(0.14f);
                    }
                }
                if (_climateTimer <= 0f)
                {
                    ActiveClimate = ClimateEvent.None;
                    ApplyClimateParticles(false);
                }
            }
        }

        private void ApplyClimateParticles(bool active)
        {
            if (ForegroundEmbers == null) return;
            var em = ForegroundEmbers.emission;
            var vel = ForegroundEmbers.velocityOverLifetime;
            if (active && ActiveClimate == ClimateEvent.StormWind)
            {
                em.rateOverTime = 26f;
                vel.x = -12f;
            }
            else if (active && ActiveClimate == ClimateEvent.AshRain)
            {
                em.rateOverTime = 34f;
                vel.x = -6f;
            }
            else
            {
                em.rateOverTime = 12f;
                vel.x = -4.2f;
            }
        }

        private void ScrollSceneryList(List<Transform> list, float dx, float minX, float wrapSpan)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i];
                if (t == null) continue;
                Vector3 p = t.position;
                p.x -= dx;
                if (p.x < minX) p.x += wrapSpan;
                t.position = p;
            }
        }

        private void StartBossChase(BossKind kind)
        {
            ActiveBoss = kind;
            _bossTimer = 18f;
            _bossActionCooldown = 3.2f;
            DinoAudioManager.Instance?.PlayDash();
            _gm.TriggerShake(0.42f);

            if (kind == BossKind.ApexAlpha)
            {
                _bossX = -12f;
                if (_activeApexBoss != null)
                {
                    _activeApexBoss.SetActive(true);
                    _activeApexBoss.transform.position = new Vector3(_bossX, 0f, 0.6f);
                }
                _gm.SpawnCallout(new Vector3(0f, 3.6f, 0f), "APEX ALPHA NA CAÇA!", DinoPalette.FrenzyFlame);
            }
            else if (kind == BossKind.Quetzalcoatlus)
            {
                _bossX = 16f;
                _quetzY = 6.2f;
                _quetzDivePhase = 0f;
                if (_activeQuetzBoss != null)
                {
                    _activeQuetzBoss.SetActive(true);
                    _activeQuetzBoss.transform.position = new Vector3(_bossX, _quetzY, 0.2f);
                }
                _gm.SpawnCallout(new Vector3(0f, 3.6f, 0f), "QUETZALCOATLUS NO CÉU!", DinoPalette.AmberGold);
            }
            else if (kind == BossKind.ColossoEruption)
            {
                _gm.SpawnCallout(new Vector3(0f, 3.6f, 0f), "ERUPÇÃO DO COLOSSO!", DinoPalette.FrenzyFlame);
                SpawnBridgeWithAmbers(22f);
            }
        }

        private void TickBossChase(float dt)
        {
            _bossTimer -= dt;

            if (ActiveBoss == BossKind.ApexAlpha && _activeApexBoss != null)
            {
                float targetX = _bossTimer > 1.5f ? -3.6f + Mathf.Sin(Time.time * 2.2f) * 0.7f : -16f;
                _bossActionCooldown -= dt;
                if (_bossActionCooldown <= 0f && _bossTimer > 3f)
                {
                    _bossActionCooldown = 5.2f;
                    targetX = -2.2f;
                    _gm.TriggerShake(0.34f);
                    DinoAudioManager.Instance?.PlaySlam();
                    SpawnMeteorHazard();
                    _gm.SpawnCallout(new Vector3(-2.4f, 3.1f, 0f), "CUIDADO! INVESTIDA!", DinoPalette.AmberBright);
                }
                _bossX = Mathf.Lerp(_bossX, targetX, dt * 3.2f);
                float stompY = Mathf.Abs(Mathf.Sin(Time.time * 11f)) * 0.25f;
                _activeApexBoss.transform.position = new Vector3(_bossX, stompY, 0.55f);
                _activeApexBoss.transform.rotation = Quaternion.Euler(Mathf.Cos(Time.time * 11f) * 3f, 180f, Mathf.Sin(Time.time * 11f) * 4f);
            }
            else if (ActiveBoss == BossKind.Quetzalcoatlus && _activeQuetzBoss != null)
            {
                // Flapping giant wings!
                float flap = Mathf.Sin(Time.time * 9.5f) * 26f;
                if (_quetzWingL != null) _quetzWingL.localRotation = Quaternion.Euler(flap, 0f, 0f);
                if (_quetzWingR != null) _quetzWingR.localRotation = Quaternion.Euler(-flap, 0f, 0f);

                _bossActionCooldown -= dt;
                if (_quetzDivePhase <= 0f && _bossActionCooldown <= 0f && _bossTimer > 2.5f)
                {
                    // Start telegraphed dive-bomb!
                    _quetzDivePhase = 2.4f;
                    _bossActionCooldown = 4.6f;
                    if (_quetzDiveRing != null)
                    {
                        _quetzDiveRing.SetActive(true);
                        _quetzDiveRing.transform.position = new Vector3(1.5f, 0.05f, 0f);
                    }
                    _gm.SpawnCallout(new Vector3(1.5f, 3.2f, 0f), "MERGULHO AÉREO! ABAIXE!", DinoPalette.FrenzyFlame);
                    DinoAudioManager.Instance?.PlayDash();
                }

                if (_quetzDivePhase > 0f)
                {
                    _quetzDivePhase -= dt;
                    if (_quetzDivePhase > 1.4f)
                    {
                        // Telegraph hover upper-right
                        _bossX = Mathf.Lerp(_bossX, 11.5f, dt * 4f);
                        _quetzY = Mathf.Lerp(_quetzY, 6.4f, dt * 4f);
                        if (_quetzDiveRing != null)
                        {
                            float p = 2.4f + Mathf.Sin(Time.time * 24f) * 0.45f;
                            _quetzDiveRing.transform.localScale = new Vector3(p, 0.03f, 2.2f);
                        }
                    }
                    else
                    {
                        // Fast swoop across mid-height (slide under or double-jump over!)
                        if (_quetzDiveRing != null) _quetzDiveRing.SetActive(false);
                        _bossX -= 22f * dt;
                        _quetzY = Mathf.Lerp(_quetzY, 1.55f, dt * 8f);

                        // Collision check with player during dive!
                        var pBox = _gm.Player.GetHitbox();
                        var qBox = new Bounds(new Vector3(_bossX, _quetzY, 0f), new Vector3(2.8f, 1.0f, 1.4f));
                        if (pBox.Intersects(qBox) && !_gm.Player.IsSmashing && _gm.Player.InvulnTimer <= 0f)
                        {
                            if (!_gm.Player.TryConsumeShield())
                            {
                                _gm.TriggerGameOver(ObstacleKind.Pterodactyl);
                                return;
                            }
                        }
                        if (_bossX < -13f)
                        {
                            _bossX = 18f;
                            _quetzY = 6.5f;
                            _quetzDivePhase = 0f;
                        }
                    }
                }
                else
                {
                    // Menacing patrol in upper-right sky
                    float targetX = _bossTimer > 1.5f ? 8.5f + Mathf.Sin(Time.time * 1.8f) * 2.2f : 22f;
                    _bossX = Mathf.Lerp(_bossX, targetX, dt * 3f);
                    _quetzY = Mathf.Lerp(_quetzY, 5.4f + Mathf.Cos(Time.time * 2.4f) * 0.45f, dt * 3f);
                }

                _activeQuetzBoss.transform.position = new Vector3(_bossX, _quetzY, 0.1f);
            }
            else if (ActiveBoss == BossKind.ColossoEruption)
            {
                _bossActionCooldown -= dt;
                if (_bossActionCooldown <= 0f && _bossTimer > 2f)
                {
                    _bossActionCooldown = 2.1f;
                    SpawnLavaGeyser(24f);
                    SpawnMeteorHazard();
                    _gm.TriggerShake(0.24f);
                }
            }

            if (_bossTimer <= 0f)
                FinishBossChase();
        }

        private void FinishBossChase()
        {
            BossKind finished = ActiveBoss;
            ActiveBoss = BossKind.None;
            if (_activeApexBoss != null) _activeApexBoss.SetActive(false);
            if (_activeQuetzBoss != null) _activeQuetzBoss.SetActive(false);
            if (_quetzDiveRing != null) _quetzDiveRing.SetActive(false);
            _gm.OnBossChaseSurvived(finished);
            SpawnSingleCollectible(CollectibleKind.RareEgg, 19f, 2.2f);
        }

        private void SpawnObstacle()
        {
            float roll = Random.value;
            float spawnX = 28f;

            if (roll < 0.24f && PrefabLog != null)
            {
                var go = Instantiate(PrefabLog, new Vector3(spawnX, 0f, 0f), Quaternion.identity, transform);
                go.SetActive(true);
                _obstacles.Add(new ActiveObstacle { Kind = ObstacleKind.Log, Root = go, Width = 1.25f, Height = 0.88f });
            }
            else if (roll < 0.48f && PrefabBoulder != null)
            {
                var go = Instantiate(PrefabBoulder, new Vector3(spawnX, 0f, 0f), Quaternion.identity, transform);
                go.SetActive(true);
                _obstacles.Add(new ActiveObstacle { Kind = ObstacleKind.Boulder, Root = go, Width = 1.25f, Height = 1.25f });
            }
            else if (roll < 0.64f && PrefabRockPillar != null)
            {
                var go = Instantiate(PrefabRockPillar, new Vector3(spawnX, 0f, 0f), Quaternion.identity, transform);
                go.SetActive(true);
                _obstacles.Add(new ActiveObstacle { Kind = ObstacleKind.RockPillar, Root = go, Width = 1.2f, Height = 2.1f });
            }
            else if (roll < 0.78f && (_currBiomeIdx >= 1 || Random.value < 0.35f) && PrefabLavaGeyser != null)
            {
                SpawnLavaGeyser(spawnX);
            }
            else if ((roll < 0.92f || _currBiomeIdx == 0) && PrefabPterodactyl != null)
            {
                bool midHigh = Random.value < 0.62f;
                float y = midHigh ? 1.55f : 0.75f;
                var go = Instantiate(PrefabPterodactyl, new Vector3(spawnX + 2f, y, 0f), PrefabPterodactyl.transform.rotation, transform);
                go.SetActive(true);
                Transform wl = go.transform.Find("Wing_L");
                Transform wr = go.transform.Find("Wing_R");
                _obstacles.Add(new ActiveObstacle
                {
                    Kind = ObstacleKind.Pterodactyl,
                    Root = go,
                    WingL = wl,
                    WingR = wr,
                    Width = 1.45f,
                    Height = 0.78f,
                    ExtraSpeed = 3.2f + _currBiomeIdx * 0.9f,
                    WingPhase = Random.Range(0f, 6.28f)
                });
            }
            else
            {
                SpawnMeteorHazard();
            }
        }

        private void SpawnLavaGeyser(float spawnX)
        {
            if (PrefabLavaGeyser == null) return;
            var go = Instantiate(PrefabLavaGeyser, new Vector3(spawnX, 0f, 0f), Quaternion.identity, transform);
            go.SetActive(true);
            Transform plume = go.transform.Find("PlumePivot");
            if (plume != null) plume.localScale = new Vector3(1f, 0.12f, 1f);
            _obstacles.Add(new ActiveObstacle
            {
                Kind = ObstacleKind.LavaGeyser,
                Root = go,
                PlumePivot = plume,
                Width = 1.25f,
                Height = 2.45f,
                WarnTimer = 0.65f
            });
        }

        private void SpawnMeteorHazard()
        {
            if (PrefabMeteor == null) return;
            float targetX = Random.Range(7f, 15f);
            var go = Instantiate(PrefabMeteor, new Vector3(targetX + 8.5f, 11.5f, 0f), Quaternion.identity, transform);
            go.SetActive(true);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(transform, false);
            ring.transform.position = new Vector3(targetX, 0.04f, 0f);
            ring.transform.localScale = new Vector3(1.5f, 0.02f, 1.5f);
            ring.GetComponent<Renderer>().sharedMaterial = _matWarnRing;

            _obstacles.Add(new ActiveObstacle
            {
                Kind = ObstacleKind.Meteor,
                Root = go,
                WarningRing = ring,
                Width = 1.15f,
                Height = 1.15f,
                VelX = -10.5f,
                VelY = -14.2f,
                WarnTimer = 0.45f
            });
        }

        private void SpawnBridgeWithAmbers(float x)
        {
            if (PrefabBridge == null) return;
            const float deckY = 2.65f;
            var go = Instantiate(PrefabBridge, new Vector3(x, deckY - 0.55f, 0f), Quaternion.identity, transform);
            go.SetActive(true);
            _platforms.Add(new ActivePlatform { Root = go, HalfWidth = 2.75f, SurfaceY = deckY });

            for (int i = -2; i <= 2; i++)
            {
                bool isEgg = (i == 0 && Random.value < 0.35f);
                SpawnSingleCollectible(isEgg ? CollectibleKind.RareEgg : CollectibleKind.Amber, x + i * 1.15f, deckY + 0.85f);
            }
        }

        private void SpawnCollectibleArc()
        {
            float baseX = 27f;
            if (Random.value < 0.55f)
            {
                for (int i = 0; i < 5; i++)
                {
                    float t = i / 4f;
                    float y = 0.85f + Mathf.Sin(t * Mathf.PI) * 2.2f;
                    SpawnSingleCollectible(CollectibleKind.Amber, baseX + i * 1.25f, y);
                }
            }
            else
            {
                for (int i = 0; i < 4; i++)
                    SpawnSingleCollectible(CollectibleKind.Amber, baseX + i * 1.2f, 0.65f);
            }
        }

        private void SpawnPowerupOrb()
        {
            CollectibleKind kind = (CollectibleKind)Random.Range((int)CollectibleKind.PowerMagnet, (int)CollectibleKind.PowerFrenzy + 1);
            SpawnSingleCollectible(kind, 29f, Random.Range(1.6f, 3.2f));
        }

        private void SpawnSingleCollectible(CollectibleKind kind, float x, float y)
        {
            GameObject go;
            if (kind == CollectibleKind.Amber && PrefabAmber != null)
            {
                go = Instantiate(PrefabAmber, new Vector3(x, y, 0f), Quaternion.identity, transform);
                go.SetActive(true);
            }
            else if (kind == CollectibleKind.RareEgg && PrefabEgg != null)
            {
                go = Instantiate(PrefabEgg, new Vector3(x, y, 0f), Quaternion.identity, transform);
                go.SetActive(true);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(x, y, 0f);
                go.transform.rotation = Quaternion.Euler(45f, 45f, 45f);
                go.transform.localScale = Vector3.one * 0.62f;
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = kind == CollectibleKind.PowerMagnet ? _matPowerMagnet
                    : kind == CollectibleKind.PowerShield ? _matPowerShield
                    : _matPowerFrenzy;
            }

            _collectibles.Add(new ActiveCollectible
            {
                Kind = kind,
                Root = go,
                BaseY = y,
                BobPhase = Random.Range(0f, 6.28f),
                Radius = kind == CollectibleKind.Amber ? 0.65f : 0.82f
            });
        }

        private void TickPlatforms(float dt, float speed)
        {
            for (int i = _platforms.Count - 1; i >= 0; i--)
            {
                var p = _platforms[i];
                if (p.Root == null) { _platforms.RemoveAt(i); continue; }
                p.Root.transform.position += Vector3.left * (speed * dt);
                if (p.Root.transform.position.x < -16f)
                {
                    Destroy(p.Root);
                    _platforms.RemoveAt(i);
                }
            }
        }

        private void TickObstacles(float dt, float speed)
        {
            var player = _gm.Player;
            Bounds pBox = player.GetHitbox();

            for (int i = _obstacles.Count - 1; i >= 0; i--)
            {
                var o = _obstacles[i];
                if (o.Root == null) { _obstacles.RemoveAt(i); continue; }

                if (o.Kind == ObstacleKind.Meteor)
                {
                    if (o.WarnTimer > 0f)
                    {
                        o.WarnTimer -= dt;
                        if (o.WarningRing != null)
                        {
                            float pulse = 1.25f + Mathf.Sin(Time.time * 24f) * 0.3f;
                            o.WarningRing.transform.localScale = new Vector3(pulse, 0.02f, pulse);
                        }
                    }
                    else
                    {
                        o.Root.transform.position += new Vector3(o.VelX * dt, o.VelY * dt, 0f);
                        o.Root.transform.Rotate(240f * dt, 180f * dt, 0f, Space.Self);
                        if (o.Root.transform.position.y <= 0.1f)
                        {
                            player.EmitBurst(DinoPalette.FrenzyFlame, 14);
                            _gm.TriggerShake(0.18f);
                            Destroy(o.Root);
                            if (o.WarningRing != null) Destroy(o.WarningRing);
                            _obstacles.RemoveAt(i);
                            continue;
                        }
                    }
                }
                else
                {
                    o.Root.transform.position += Vector3.left * ((speed + o.ExtraSpeed) * dt);
                    if (o.Kind == ObstacleKind.Pterodactyl)
                    {
                        o.WingPhase += dt * 15f;
                        float flap = Mathf.Sin(o.WingPhase) * 32f;
                        if (o.WingL != null) o.WingL.localRotation = Quaternion.Euler(flap, 0f, 0f);
                        if (o.WingR != null) o.WingR.localRotation = Quaternion.Euler(-flap, 0f, 0f);
                    }
                    else if (o.Kind == ObstacleKind.LavaGeyser && o.PlumePivot != null)
                    {
                        // Erupt upward dramatically as the geyser approaches the player!
                        float distToPlayer = o.Root.transform.position.x - player.transform.position.x;
                        float targetScaleY = distToPlayer < 14f ? 1.15f + Mathf.Sin(Time.time * 18f) * 0.12f : 0.15f;
                        Vector3 sc = o.PlumePivot.localScale;
                        sc.y = Mathf.Lerp(sc.y, targetScaleY, dt * 8f);
                        o.PlumePivot.localScale = sc;
                    }
                }

                Vector3 op = o.Root.transform.position;
                if (op.x < -14f)
                {
                    Destroy(o.Root);
                    if (o.WarningRing != null) Destroy(o.WarningRing);
                    _obstacles.RemoveAt(i);
                    continue;
                }

                float effHeight = o.Kind == ObstacleKind.LavaGeyser && o.PlumePivot != null
                    ? Mathf.Max(0.6f, o.Height * o.PlumePivot.localScale.y) : o.Height;
                float centerY = (o.Kind == ObstacleKind.Pterodactyl || o.Kind == ObstacleKind.Meteor)
                    ? op.y : op.y + effHeight * 0.5f;
                Bounds oBox = new Bounds(new Vector3(op.x, centerY, 0f), new Vector3(o.Width, effHeight, 1.2f));

                if (!o.HitProcessed && pBox.Intersects(oBox))
                {
                    o.HitProcessed = true;

                    if (o.Kind == ObstacleKind.Boulder && player.IsFastFalling)
                    {
                        player.TriggerSlamBounce();
                        _gm.OnObstacleSmashed(op, true);
                        Destroy(o.Root);
                        _obstacles.RemoveAt(i);
                        continue;
                    }

                    if (player.IsSmashing)
                    {
                        _gm.OnObstacleSmashed(op, false);
                        Destroy(o.Root);
                        if (o.WarningRing != null) Destroy(o.WarningRing);
                        _obstacles.RemoveAt(i);
                        continue;
                    }

                    if (player.InvulnTimer > 0f) continue;

                    if (o.Kind == ObstacleKind.Log && _gm.ShockwaveTension < 0.72f)
                    {
                        player.ApplyTripStumble();
                        _gm.OnPlayerTripped(op);
                        Destroy(o.Root);
                        _obstacles.RemoveAt(i);
                        continue;
                    }

                    if (player.TryConsumeShield())
                    {
                        Destroy(o.Root);
                        if (o.WarningRing != null) Destroy(o.WarningRing);
                        _obstacles.RemoveAt(i);
                        continue;
                    }

                    _gm.TriggerGameOver(o.Kind);
                    return;
                }

                if (!o.CloseCallAwarded && !o.HitProcessed && op.x < player.transform.position.x - 0.5f && op.x > player.transform.position.x - 1.6f)
                {
                    float dist = Vector2.Distance(new Vector2(player.transform.position.x, pBox.center.y), new Vector2(op.x, centerY));
                    if (dist < 2.25f)
                    {
                        o.CloseCallAwarded = true;
                        _gm.OnCloseCall(player.transform.position + Vector3.up * 2.0f);
                    }
                }
            }
        }

        private void TickCollectibles(float dt, float speed)
        {
            var player = _gm.Player;
            Bounds pBox = player.GetHitbox();
            Vector3 pCenter = pBox.center;

            for (int i = _collectibles.Count - 1; i >= 0; i--)
            {
                var c = _collectibles[i];
                if (c.Root == null) { _collectibles.RemoveAt(i); continue; }

                c.BobPhase += dt * 4.5f;
                Vector3 pos = c.Root.transform.position;
                pos.x -= speed * dt;
                pos.y = c.BaseY + Mathf.Sin(c.BobPhase) * 0.16f;

                if (player.MagnetTimer > 0f && (c.Kind == CollectibleKind.Amber || c.Kind == CollectibleKind.RareEgg))
                {
                    Vector3 toPlayer = pCenter - pos;
                    if (toPlayer.magnitude < 8.5f)
                    {
                        pos += toPlayer.normalized * (24f * dt);
                        c.BaseY = pos.y;
                    }
                }

                c.Root.transform.position = pos;
                c.Root.transform.Rotate(0f, 110f * dt, 0f, Space.Self);

                if (pos.x < -12f)
                {
                    Destroy(c.Root);
                    _collectibles.RemoveAt(i);
                    continue;
                }

                Bounds cBox = new Bounds(pos, Vector3.one * (c.Radius * 2f));
                if (pBox.Intersects(cBox))
                {
                    _gm.OnCollectiblePicked(c.Kind, pos);
                    Destroy(c.Root);
                    _collectibles.RemoveAt(i);
                }
            }
        }

        private void ApplyBiomeVisuals(int idxA, int idxB, float t)
        {
            var a = DinoPalette.Biomes[idxA];
            var b = DinoPalette.Biomes[idxB];

            RenderSettings.fogColor = Color.Lerp(a.FogColor, b.FogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t);
            RenderSettings.ambientSkyColor = Color.Lerp(a.AmbientSky, b.AmbientSky, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.AmbientEquator, b.AmbientEquator, t);
            RenderSettings.ambientGroundColor = Color.Lerp(a.AmbientGround, b.AmbientGround, t);

            if (KeyDirectionalLight != null)
            {
                KeyDirectionalLight.color = Color.Lerp(a.SunColor, b.SunColor, t);
                KeyDirectionalLight.intensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t);
            }

            if (SkyboxMat != null)
            {
                SkyboxMat.SetColor("_SkyTint", Color.Lerp(a.SkyTint, b.SkyTint, t));
                SkyboxMat.SetColor("_GroundColor", Color.Lerp(a.GroundHorizonColor, b.GroundHorizonColor, t));
            }

            if (MeteorSkyRenderer != null && MeteorSkyRenderer.sharedMaterial != null)
            {
                Color mg = Color.Lerp(a.MeteorGlow, b.MeteorGlow, t);
                MeteorSkyRenderer.sharedMaterial.SetColor("_BaseColor", mg);
                MeteorSkyRenderer.sharedMaterial.SetColor("_EmissionColor", mg * 2.8f);
            }

            if (GroundTrackSegments != null && BiomeGroundTextures != null && BiomeGroundTextures.Length > 0)
            {
                Texture2D targetTex = BiomeGroundTextures[idxB % BiomeGroundTextures.Length];
                Color trackTint = Color.Lerp(a.TrackTint, b.TrackTint, t);
                for (int i = 0; i < GroundTrackSegments.Length; i++)
                {
                    if (GroundTrackSegments[i] == null || GroundTrackSegments[i].sharedMaterial == null) continue;
                    GroundTrackSegments[i].sharedMaterial.SetColor("_BaseColor", trackTint);
                    if (t >= 0.45f && targetTex != null)
                        GroundTrackSegments[i].sharedMaterial.SetTexture("_BaseMap", targetTex);
                }
            }

            if (ValleyFloorRenderer != null && ValleyFloorRenderer.sharedMaterial != null)
            {
                ValleyFloorRenderer.sharedMaterial.SetColor("_BaseColor", Color.Lerp(a.GroundHorizonColor, b.GroundHorizonColor, t));
            }

            if (FarMountainRenderers != null)
            {
                Color mt = Color.Lerp(a.MountainTint, b.MountainTint, t);
                for (int i = 0; i < FarMountainRenderers.Length; i++)
                {
                    if (FarMountainRenderers[i] != null && FarMountainRenderers[i].sharedMaterial != null)
                        FarMountainRenderers[i].sharedMaterial.SetColor("_BaseColor", mt);
                }
            }
        }
    }
}
