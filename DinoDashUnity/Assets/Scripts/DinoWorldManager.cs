using System.Collections.Generic;
using UnityEngine;

namespace DinoDash
{
    public enum ObstacleKind
    {
        Log,         // Low horizontal small log ("tronquinho") across 1 lane -> JUMP OVER or switch lane
        BoneBarrier, // Giant fossil rib/bone barrier across 1 lane on the bridge -> JUMP OVER or smash
        Boulder,     // Tall fragile boulder blocking 1 lane -> SMASH with Dash/Fast-Fall or switch lane
        RockPillar,  // Tall canyon/volcanic rock blocking 1 lane -> switch lane or Dash
        Pterodactyl, // Swooping overhead aerial enemy down 1 lane -> ROLL/SLIDE UNDER or switch lane
        Meteor,      // Falling meteorite targeting 1 lane with pulsing ground ring
        LavaGeyser   // Erupting lava column in 1 lane
    }

    public enum CollectibleKind
    {
        Amber,
        RareEgg,
        PowerMagnet,
        PowerShield,
        PowerFrenzy
    }

    public enum PacingWave
    {
        Construction, // 0-250m: learning flow, clear amber lines
        Escalation,   // 250-380m: multi-lane combos + bridges
        Climax,       // ~380m+: Boss Chase (Apex Alpha / Quetzalcoatlus / Colosso)
        Respite       // 5s post-boss golden amber shower!
    }

    public class ActiveObstacle
    {
        public ObstacleKind Kind;
        public GameObject Root;
        public Transform PlumePivot;
        public GameObject WarningRing;
        public int Lane;
        public float Width;
        public float Height;
        public float LengthZ;
        public float BaseY;
        public float ExtraSpeed;
        public float WarnTimer;
        public bool CloseCallAwarded;
        public bool HitProcessed;
    }

    public class ActiveBridge
    {
        public GameObject Root;
        public int Lane;
        public float DeckY;
        public float RampStartZ; // Relative to Root.z: ramp climbs from -5.2 to -2.6, flat deck from -2.6 to +2.8
        public float DeckEndZ;
        public bool CrumbleTriggered;
        public float CrumbleTimer;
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
    /// Subway Surfers 3-Lane 3D World Director (+Z forward, objects scroll toward -Z)
    /// with Object Pooling, Pacing Waves, Deterministic Daily Seed, Grounded Bridges with Ramps,
    /// Real Hunyuan 3D Props/Enemies/Bosses, 4 Biomes, and Climatic Events!
    /// </summary>
    public class DinoWorldManager : MonoBehaviour
    {
        [Header("Real Hunyuan 3D Prefab Templates")]
        public GameObject PrefabLog;
        public GameObject PrefabBoneObstacle;
        public GameObject PrefabBoulder;
        public GameObject PrefabRockPillar;
        public GameObject PrefabBridgeWithRamp;
        public GameObject PrefabMainBridgeSegment;
        public GameObject PrefabPterodactyl;
        public GameObject PrefabMeteor;
        public GameObject PrefabLavaGeyser;
        public GameObject PrefabAmber;
        public GameObject PrefabEgg;
        public GameObject PrefabPalmTree;
        public GameObject PrefabFossilRib;
        public GameObject PrefabBossApex;
        public GameObject PrefabBossQuetz;

        [Header("Track, Biome & Atmosphere")]
        public Renderer TrackRenderer;
        public Renderer ValleyFloorRenderer;
        public Renderer[] FarMountainRenderers;
        public Texture2D[] BiomeGroundTextures;
        public Light KeyDirectionalLight;
        public Material SkyboxMat;
        public Renderer MeteorSkyRenderer;
        public ParticleSystem ForegroundEmbers;

        private DinoGameManager _gm;
        private System.Random _rng;
        private readonly List<ActiveObstacle> _obstacles = new List<ActiveObstacle>();
        private readonly List<ActiveBridge> _bridges = new List<ActiveBridge>();
        private readonly List<ActiveCollectible> _collectibles = new List<ActiveCollectible>();
        private readonly List<Transform> _sideScenery = new List<Transform>();
        private readonly List<Transform> _bridgeDeckSegments = new List<Transform>();

        // Object Pools (zero Instantiate/Destroy spikes during active runs!)
        private readonly Dictionary<ObstacleKind, Queue<GameObject>> _obsPools = new Dictionary<ObstacleKind, Queue<GameObject>>();
        private readonly Dictionary<CollectibleKind, Queue<GameObject>> _colPools = new Dictionary<CollectibleKind, Queue<GameObject>>();
        private readonly Queue<GameObject> _bridgePool = new Queue<GameObject>();
        private readonly Queue<GameObject> _ringPool = new Queue<GameObject>();

        // Pursuing Boss behind the player (Subway Surfers guard!) & Aerial Quetzalcoatlus
        private GameObject _apexPursuer;
        private GameObject _quetzBoss;
        private GameObject _quetzWarningStrip;

        public BossKind ActiveBoss { get; private set; } = BossKind.None;
        public PacingWave CurrentWave { get; private set; } = PacingWave.Construction;
        public bool IsBossChaseActive => ActiveBoss != BossKind.None;
        public int CurrentBiomeIndex => _currBiomeIdx;
        public ClimateEvent ActiveClimate { get; private set; } = ClimateEvent.None;

        private float _bossTimer;
        private float _bossActionCooldown;
        private float _respiteTimer;
        private int _nextBossMilestone = 380;
        private int _bossCycleIndex;
        private int _quetzLane;
        private float _quetzZ = 80f;
        private bool _quetzDiving;

        private float _climateCooldown = 20f;
        private float _climateTimer;
        private float _tremorTick;

        private float _chunkTimer = 0.8f;
        private float _powerupTimer = 11f;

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
            _rng = new System.Random();
            CreateRuntimeMaterials();
            PrewarmPools();
            SpawnSideScenery();
            ApplyBiomeVisuals(0, 0, 1f);
            ResetWorld(false);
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

        private void PrewarmPools()
        {
            foreach (ObstacleKind k in System.Enum.GetValues(typeof(ObstacleKind)))
                _obsPools[k] = new Queue<GameObject>();
            foreach (CollectibleKind k in System.Enum.GetValues(typeof(CollectibleKind)))
                _colPools[k] = new Queue<GameObject>();

            if (PrefabBossApex != null)
            {
                _apexPursuer = Instantiate(PrefabBossApex, new Vector3(0f, 0f, -12f), Quaternion.identity, transform);
                _apexPursuer.SetActive(false);
            }
            if (PrefabBossQuetz != null)
            {
                _quetzBoss = Instantiate(PrefabBossQuetz, new Vector3(0f, 7f, 80f), Quaternion.identity, transform);
                _quetzBoss.SetActive(false);
            }

            _quetzWarningStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(_quetzWarningStrip.GetComponent<Collider>());
            _quetzWarningStrip.transform.SetParent(transform, false);
            _quetzWarningStrip.transform.localScale = new Vector3(2.2f, 0.04f, 44f);
            _quetzWarningStrip.GetComponent<Renderer>().sharedMaterial = _matWarnRing;
            _quetzWarningStrip.SetActive(false);
        }

        private GameObject RentObstacle(ObstacleKind kind)
        {
            if (!_obsPools.ContainsKey(kind)) _obsPools[kind] = new Queue<GameObject>();
            if (_obsPools[kind].Count > 0)
            {
                var pooled = _obsPools[kind].Dequeue();
                pooled.SetActive(true);
                return pooled;
            }
            GameObject src = kind switch
            {
                ObstacleKind.Log => PrefabLog,
                ObstacleKind.BoneBarrier => PrefabBoneObstacle != null ? PrefabBoneObstacle : PrefabLog,
                ObstacleKind.Boulder => PrefabBoulder,
                ObstacleKind.RockPillar => PrefabRockPillar,
                ObstacleKind.Pterodactyl => PrefabPterodactyl,
                ObstacleKind.Meteor => PrefabMeteor,
                ObstacleKind.LavaGeyser => PrefabLavaGeyser,
                _ => PrefabBoulder
            };
            if (src == null) return null;
            var go = Instantiate(src, transform);
            go.SetActive(true);
            return go;
        }

        private void ReturnObstacle(ActiveObstacle o)
        {
            if (o.Root != null)
            {
                o.Root.SetActive(false);
                _obsPools[o.Kind].Enqueue(o.Root);
            }
            if (o.WarningRing != null)
            {
                o.WarningRing.SetActive(false);
                _ringPool.Enqueue(o.WarningRing);
            }
        }

        private GameObject RentCollectible(CollectibleKind kind)
        {
            if (!_colPools.ContainsKey(kind)) _colPools[kind] = new Queue<GameObject>();
            if (_colPools[kind].Count > 0)
            {
                var pooled = _colPools[kind].Dequeue();
                pooled.SetActive(true);
                return pooled;
            }
            if (kind == CollectibleKind.Amber && PrefabAmber != null)
            {
                var go = Instantiate(PrefabAmber, transform);
                go.SetActive(true);
                return go;
            }
            if (kind == CollectibleKind.RareEgg && PrefabEgg != null)
            {
                var go = Instantiate(PrefabEgg, transform);
                go.SetActive(true);
                return go;
            }
            var orb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(orb.GetComponent<Collider>());
            orb.transform.SetParent(transform, false);
            orb.transform.rotation = Quaternion.Euler(45f, 45f, 45f);
            orb.transform.localScale = Vector3.one * 0.65f;
            orb.GetComponent<Renderer>().sharedMaterial = kind == CollectibleKind.PowerMagnet ? _matPowerMagnet
                : kind == CollectibleKind.PowerShield ? _matPowerShield
                : _matPowerFrenzy;
            return orb;
        }

        private void ReturnCollectible(ActiveCollectible c)
        {
            if (c.Root != null)
            {
                c.Root.SetActive(false);
                _colPools[c.Kind].Enqueue(c.Root);
            }
        }

        private GameObject RentBridge()
        {
            if (_bridgePool.Count > 0)
            {
                var b = _bridgePool.Dequeue();
                b.SetActive(true);
                return b;
            }
            if (PrefabBridgeWithRamp == null) return null;
            var go = Instantiate(PrefabBridgeWithRamp, transform);
            go.SetActive(true);
            return go;
        }

        private GameObject RentRing()
        {
            if (_ringPool.Count > 0)
            {
                var r = _ringPool.Dequeue();
                r.SetActive(true);
                return r;
            }
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(transform, false);
            ring.transform.localScale = new Vector3(1.8f, 0.03f, 1.8f);
            ring.GetComponent<Renderer>().sharedMaterial = _matWarnRing;
            return ring;
        }

        private void SpawnSideScenery()
        {
            // Build continuous tiled 3D Main Bridge from natural-proportion original Hunyuan Prop_Bridge.fbx segments!
            // Bridge plank deck top is at local Z=0.893 * scaleY(1.02) = 0.911 -> Y = -0.91f places wooden planks flush at Y=0.000!
            if (PrefabMainBridgeSegment != null)
            {
                for (int i = 0; i < 24; i++)
                {
                    float z = -10f + i * 6.35f;
                    var seg = Instantiate(PrefabMainBridgeSegment, new Vector3(0f, -0.91f, z), PrefabMainBridgeSegment.transform.rotation, transform);
                    seg.SetActive(true);
                    _bridgeDeckSegments.Add(seg.transform);
                }
            }

            // Monumental prehistoric ribcage portals & lush palms framing BOTH sides of the bridge (THEME_GUIDE.md P1)
            for (int i = 0; i < 20; i++)
            {
                float z = -10f + i * 7.2f;
                for (int side = -1; side <= 1; side += 2)
                {
                    bool isRib = (i % 3 != 1) && PrefabFossilRib != null;
                    GameObject src = isRib ? PrefabFossilRib
                        : (i % 6 == 1 && PrefabRockPillar != null) ? PrefabRockPillar
                        : PrefabPalmTree;
                    if (src == null) continue;
                    float x = isRib ? side * (7.2f + (i % 2) * 1.8f) : side * (8.6f + (i % 3) * 2.2f);
                    float y = isRib ? -3.35f : -3.45f;
                    float yaw = isRib ? (side > 0 ? 12f : 168f) + (i % 3) * 6f : side * 18f + (i * 23f);
                    var go = Instantiate(src, new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f), transform);
                    float s = isRib ? (2.35f + (i % 2) * 0.45f) : (src == PrefabRockPillar ? 2.5f : 1.95f);
                    go.transform.localScale = Vector3.one * s;
                    go.SetActive(true);
                    _sideScenery.Add(go.transform);
                }
            }
        }

        private float NextFloat() => (float)_rng.NextDouble();
        private int NextRange(int minInclusive, int maxExclusive) => _rng.Next(minInclusive, maxExclusive);

        public void ResetWorld(bool useDailySeed)
        {
            _rng = useDailySeed ? new System.Random(DinoSaveSystem.TodaySeed) : new System.Random();

            for (int i = 0; i < _obstacles.Count; i++) ReturnObstacle(_obstacles[i]);
            _obstacles.Clear();

            for (int i = 0; i < _bridges.Count; i++)
            {
                if (_bridges[i].Root != null) { _bridges[i].Root.SetActive(false); _bridgePool.Enqueue(_bridges[i].Root); }
            }
            _bridges.Clear();

            for (int i = 0; i < _collectibles.Count; i++) ReturnCollectible(_collectibles[i]);
            _collectibles.Clear();

            ActiveBoss = BossKind.None;
            CurrentWave = PacingWave.Construction;
            _bossTimer = 0f;
            _respiteTimer = 0f;
            _nextBossMilestone = 380;
            _bossCycleIndex = 0;
            _quetzDiving = false;
            if (_apexPursuer != null) _apexPursuer.SetActive(false);
            if (_quetzBoss != null) _quetzBoss.SetActive(false);
            if (_quetzWarningStrip != null) _quetzWarningStrip.SetActive(false);

            ActiveClimate = ClimateEvent.None;
            _climateCooldown = 20f;
            _climateTimer = 0f;

            _chunkTimer = 0.7f;
            _powerupTimer = 10f;

            _prevBiomeIdx = 0;
            _currBiomeIdx = 0;
            _biomeBlend = 1f;
            ApplyBiomeVisuals(0, 0, 1f);

            // Seed scenic opening: welcoming Golden Amber trail down center lane + grounded Vine Bridge ahead on right lane!
            SpawnAmberLine(0, 16f, 5, 0.75f);
            SpawnGroundedBridge(1, 34f);
            SpawnObstacleInLane(-1, ObstacleKind.Log, 26f);
        }

        /// <summary>
        /// Computes grounded bridge ramp & deck height when player runs up a Vine Bridge in that lane.
        /// Also triggers Seismic Tremor crumble (0.6s) per CONCEPT.md Section 6!
        /// </summary>
        public float GetSupportSurfaceHeight(float playerX, float playerZ, float playerY)
        {
            for (int i = 0; i < _bridges.Count; i++)
            {
                var b = _bridges[i];
                if (b.Root == null || !b.Root.activeSelf) continue;
                float laneX = b.Lane * DinoPlayerController.LaneWidth;
                if (Mathf.Abs(playerX - laneX) > 1.35f) continue;

                float relZ = playerZ - b.Root.transform.position.z;
                if (relZ >= b.RampStartZ && relZ <= b.DeckEndZ)
                {
                    if (ActiveClimate == ClimateEvent.SeismicTremor && !b.CrumbleTriggered)
                    {
                        b.CrumbleTriggered = true;
                        b.CrumbleTimer = 0.6f; // CONCEPT.md: platforms crumble 0.6s after touch in Seismic Tremor!
                    }
                    // Smooth entry ramp from RampStartZ (-5.2) up to FlatDeckStart (-2.5)
                    if (relZ < -2.5f)
                    {
                        float t = Mathf.InverseLerp(b.RampStartZ, -2.5f, relZ);
                        return Mathf.Lerp(0f, b.DeckY, t);
                    }
                    return b.DeckY;
                }
            }
            return 0f;
        }

        public int TriggerSeismicSlamShockwave(float centerZ, float radiusZ)
        {
            int count = 0;
            for (int i = _obstacles.Count - 1; i >= 0; i--)
            {
                var o = _obstacles[i];
                if (o.Root == null) continue;
                if (Mathf.Abs(o.Root.transform.position.z - centerZ) <= radiusZ)
                {
                    _gm.OnObstacleSmashed(o.Root.transform.position, true);
                    ReturnObstacle(o);
                    _obstacles.RemoveAt(i);
                    count++;
                }
            }
            return count;
        }

        public void TickWorld(float dt, float speed, bool isPlaying)
        {
            float scrollSpeed = isPlaying ? speed : 0f;
            _trackUvOffset += scrollSpeed * dt * 0.08f;

            if (TrackRenderer != null && TrackRenderer.sharedMaterial != null)
                TrackRenderer.sharedMaterial.SetTextureOffset("_BaseMap", new Vector2(0f, _trackUvOffset));
            if (ValleyFloorRenderer != null && ValleyFloorRenderer.sharedMaterial != null)
            {
                // Gentle molten lava drift even on Title; faster flow while running!
                float lavaScroll = _trackUvOffset * 0.35f + Time.time * 0.015f;
                ValleyFloorRenderer.sharedMaterial.SetTextureOffset("_BaseMap", new Vector2(Mathf.Sin(Time.time * 0.14f) * 0.08f, lavaScroll));
                ValleyFloorRenderer.sharedMaterial.SetTextureOffset("_EmissionMap", new Vector2(Mathf.Sin(Time.time * 0.14f) * 0.08f, lavaScroll));
            }

            // Scroll tiled 3D Hunyuan Main Bridge Deck segments seamlessly along -Z!
            for (int i = 0; i < _bridgeDeckSegments.Count; i++)
            {
                var seg = _bridgeDeckSegments[i];
                if (seg == null) continue;
                Vector3 p = seg.position;
                p.z -= scrollSpeed * dt;
                if (p.z < -16f) p.z += _bridgeDeckSegments.Count * 6.35f;
                seg.position = p;
            }

            // Scroll side scenery along -Z toward camera
            for (int i = 0; i < _sideScenery.Count; i++)
            {
                var t = _sideScenery[i];
                if (t == null) continue;
                Vector3 p = t.position;
                p.z -= scrollSpeed * dt;
                if (p.z < -16f) p.z += 139.2f;
                t.position = p;
            }

            if (!isPlaying) return;

            // Biome transition every 400m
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

            // Pacing Waves & Boss Chases (CONCEPT.md Section 6)
            TickPacingAndBosses(dt);
            TickClimateEvents(dt);

            // Spawn 3-lane chunks (skipped during 5s Respite celebration!)
            _chunkTimer -= dt;
            if (_chunkTimer <= 0f)
            {
                if (CurrentWave == PacingWave.Respite)
                {
                    SpawnRespiteAmberShower(52f);
                    _chunkTimer = 1.15f;
                }
                else
                {
                    SpawnSolvable3LaneChunk(64f);
                    float minGap = Mathf.Max(0.75f, 1.48f - _gm.Distance * 0.0004f);
                    _chunkTimer = minGap + NextFloat() * 0.35f;
                }
            }

            _powerupTimer -= dt;
            if (_powerupTimer <= 0f)
            {
                SpawnPowerup(NextRange(-1, 2), 62f);
                _powerupTimer = 11f + NextFloat() * 6f;
            }

            TickBridges(dt, scrollSpeed);
            TickObstacles(dt, scrollSpeed);
            TickCollectibles(dt, scrollSpeed);
        }

        private void TickPacingAndBosses(float dt)
        {
            // Pursuing Apex Alpha appears behind the player whenever ShockwaveTension > 0.35 OR during Jungle Boss Chase!
            if (_apexPursuer != null)
            {
                bool showPursuer = ActiveBoss == BossKind.ApexAlpha || _gm.ShockwaveTension > 0.32f;
                _apexPursuer.SetActive(showPursuer);
                if (showPursuer)
                {
                    float targetZ = ActiveBoss == BossKind.ApexAlpha
                        ? -3.8f + Mathf.Sin(Time.time * 2.5f) * 0.7f
                        : Mathf.Lerp(-8.5f, -2.5f, _gm.ShockwaveTension);
                    float targetX = _gm.Player.transform.position.x;
                    Vector3 cur = _apexPursuer.transform.position;
                    cur.x = Mathf.Lerp(cur.x, targetX, dt * 4.5f);
                    cur.z = Mathf.Lerp(cur.z, targetZ, dt * 3.5f);
                    cur.y = Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.22f;
                    _apexPursuer.transform.position = cur;
                }
            }

            if (_respiteTimer > 0f)
            {
                _respiteTimer -= dt;
                CurrentWave = PacingWave.Respite;
                if (_respiteTimer <= 0f) CurrentWave = PacingWave.Construction;
                return;
            }

            if (ActiveBoss == BossKind.None)
            {
                float modDist = _gm.Distance % 400f;
                CurrentWave = modDist < 250f ? PacingWave.Construction : PacingWave.Escalation;

                if (_gm.Distance >= _nextBossMilestone)
                {
                    BossKind kind = (_bossCycleIndex % 3) switch
                    {
                        0 => BossKind.ApexAlpha,
                        1 => BossKind.Quetzalcoatlus,
                        _ => BossKind.ColossoEruption
                    };
                    _bossCycleIndex++;
                    _nextBossMilestone += 400;
                    StartBossChase(kind);
                }
                return;
            }

            // Active Boss Climax!
            CurrentWave = PacingWave.Climax;
            _bossTimer -= dt;
            _bossActionCooldown -= dt;

            if (ActiveBoss == BossKind.ApexAlpha && _bossActionCooldown <= 0f && _bossTimer > 2f)
            {
                _bossActionCooldown = 3.8f;
                SpawnObstacleInLane(_gm.Player.CurrentLane, ObstacleKind.Meteor, 36f);
                _gm.TriggerShake(0.32f);
                DinoAudioManager.Instance?.PlaySlam();
            }
            else if (ActiveBoss == BossKind.Quetzalcoatlus && _quetzBoss != null)
            {
                if (!_quetzDiving && _bossActionCooldown <= 0f && _bossTimer > 2.5f)
                {
                    _quetzDiving = true;
                    _bossActionCooldown = 4.4f;
                    _quetzLane = _gm.Player.CurrentLane;
                    _quetzZ = 56f;
                    if (_quetzWarningStrip != null)
                    {
                        _quetzWarningStrip.SetActive(true);
                        _quetzWarningStrip.transform.position = new Vector3(_quetzLane * DinoPlayerController.LaneWidth, 0.05f, 22f);
                    }
                    _gm.SpawnCallout(new Vector3(_quetzLane * DinoPlayerController.LaneWidth, 2.5f, 6f), "MERGULHO NA PISTA!", DinoPalette.FrenzyFlame);
                }

                if (_quetzDiving)
                {
                    _quetzZ -= 38f * dt;
                    float diveY = _quetzZ > 24f ? Mathf.Lerp(6.2f, 1.55f, Mathf.InverseLerp(56f, 24f, _quetzZ)) : 1.55f;
                    _quetzBoss.transform.position = new Vector3(_quetzLane * DinoPlayerController.LaneWidth, diveY, _quetzZ);

                    // Hit check on player in that lane
                    if (Mathf.Abs(_quetzZ) < 1.6f && _gm.Player.CurrentLane == _quetzLane && !_gm.Player.IsSliding && !_gm.Player.IsSmashing && _gm.Player.InvulnTimer <= 0f)
                    {
                        if (!_gm.Player.TryConsumeShield())
                        {
                            _gm.TriggerGameOver(ObstacleKind.Pterodactyl);
                            return;
                        }
                    }

                    if (_quetzZ < -12f)
                    {
                        _quetzDiving = false;
                        if (_quetzWarningStrip != null) _quetzWarningStrip.SetActive(false);
                    }
                }
                else
                {
                    _quetzBoss.transform.position = new Vector3(Mathf.Sin(Time.time * 1.6f) * 3.5f, 6.2f, 36f);
                }
            }
            else if (ActiveBoss == BossKind.ColossoEruption && _bossActionCooldown <= 0f && _bossTimer > 2f)
            {
                _bossActionCooldown = 2.0f;
                int lane = NextRange(-1, 2);
                SpawnObstacleInLane(lane, ObstacleKind.LavaGeyser, 52f);
                SpawnObstacleInLane(NextRange(-1, 2), ObstacleKind.Meteor, 44f);
                _gm.TriggerShake(0.24f);
            }

            if (_bossTimer <= 0f)
            {
                BossKind finished = ActiveBoss;
                ActiveBoss = BossKind.None;
                _quetzDiving = false;
                if (_quetzBoss != null) _quetzBoss.SetActive(false);
                if (_quetzWarningStrip != null) _quetzWarningStrip.SetActive(false);
                _respiteTimer = 5.0f; // 5-second celebratory Respite wave (CONCEPT.md Section 6!)
                CurrentWave = PacingWave.Respite;
                _gm.OnBossChaseSurvived(finished);
                SpawnSingleCollectible(CollectibleKind.RareEgg, 0, 1.1f, 36f);
            }
        }

        private void StartBossChase(BossKind kind)
        {
            ActiveBoss = kind;
            _bossTimer = 18f;
            _bossActionCooldown = 2.4f;
            DinoAudioManager.Instance?.PlayDash();
            _gm.TriggerShake(0.38f);

            if (kind == BossKind.Quetzalcoatlus && _quetzBoss != null)
            {
                _quetzBoss.SetActive(true);
                _quetzBoss.transform.position = new Vector3(0f, 6.5f, 45f);
            }
            string title = kind == BossKind.Quetzalcoatlus ? "QUETZALCOATLUS NO CÉU!"
                : kind == BossKind.ColossoEruption ? "ERUPÇÃO DO COLOSSO!"
                : "APEX ALPHA NA CAÇA!";
            _gm.SpawnCallout(new Vector3(0f, 2.8f, 6f), title, DinoPalette.FrenzyFlame);
        }

        private void TickClimateEvents(float dt)
        {
            if (ActiveClimate == ClimateEvent.None)
            {
                _climateCooldown -= dt;
                if (_climateCooldown <= 0f && ActiveBoss == BossKind.None)
                {
                    ActiveClimate = (ClimateEvent)NextRange(1, 4);
                    _climateTimer = 12f;
                    _climateCooldown = 26f;
                    string lbl = ActiveClimate == ClimateEvent.StormWind ? "VENTO DE TEMPESTADE! (+SALTO)"
                        : ActiveClimate == ClimateEvent.AshRain ? "CHUVA DE CINZAS!"
                        : "TREMOR SÍSMICO! (PONTES DESABAM)";
                    _gm.SpawnCallout(new Vector3(0f, 2.8f, 6f), lbl, DinoPalette.AmberBright);
                }
            }
            else
            {
                _climateTimer -= dt;
                if (ActiveClimate == ClimateEvent.SeismicTremor)
                {
                    _tremorTick -= dt;
                    if (_tremorTick <= 0f) { _tremorTick = 1.6f; _gm.TriggerShake(0.14f); }
                }
                if (_climateTimer <= 0f) ActiveClimate = ClimateEvent.None;
            }
        }

        /// <summary>
        /// Anti-Frustration 3-Lane Chunk Generator: always guarantees at least 1 open or jumpable/rollable lane!
        /// </summary>
        private void SpawnSolvable3LaneChunk(float z)
        {
            int safeLane = NextRange(-1, 2);
            bool spawnBridge = NextFloat() < 0.28f;

            // Put ground obstacles (bones & small logs!) in the other two lanes
            if (spawnBridge)
            {
                SpawnGroundedBridge(safeLane, z);
                for (int lane = -1; lane <= 1; lane++)
                {
                    if (lane == safeLane) continue;
                    if (NextFloat() < 0.72f)
                        SpawnObstacleInLane(lane, NextFloat() < 0.5f ? ObstacleKind.BoneBarrier : ObstacleKind.Log, z);
                }
                return;
            }

            // Place a guiding Amber line in the safe/reward lane!
            if (NextFloat() < 0.75f)
                SpawnAmberLine(safeLane, z - 4f, 5, 0.75f);

            int count = CurrentWave == PacingWave.Construction ? 1 : 2;
            int placed = 0;
            for (int lane = -1; lane <= 1; lane++)
            {
                if (lane == safeLane) continue;
                if (placed >= count && NextFloat() > 0.35f) continue;

                float r = NextFloat();
                ObstacleKind kind = r < 0.32f ? ObstacleKind.Log
                    : r < 0.62f ? ObstacleKind.BoneBarrier
                    : r < 0.78f ? ObstacleKind.Pterodactyl
                    : r < 0.90f ? ObstacleKind.Boulder
                    : ObstacleKind.LavaGeyser;
                SpawnObstacleInLane(lane, kind, z + NextFloat() * 2.5f);
                placed++;
            }
        }

        private void SpawnRespiteAmberShower(float z)
        {
            for (int lane = -1; lane <= 1; lane++)
                SpawnAmberLine(lane, z, 3, 0.8f);
        }

        private void SpawnGroundedBridge(int lane, float z)
        {
            var go = RentBridge();
            if (go == null) return;
            float x = lane * DinoPlayerController.LaneWidth;
            go.transform.position = new Vector3(x, 0f, z);
            go.transform.rotation = Quaternion.identity;

            _bridges.Add(new ActiveBridge
            {
                Root = go,
                Lane = lane,
                DeckY = 1.68f,
                RampStartZ = -5.6f,
                DeckEndZ = 2.9f,
                CrumbleTriggered = false,
                CrumbleTimer = 0f
            });

            // Guiding ambers climbing the ramp + Rare Egg on top of the bridge!
            SpawnSingleCollectible(CollectibleKind.Amber, lane, 1.15f, z - 4.0f);
            SpawnSingleCollectible(CollectibleKind.Amber, lane, 2.25f, z - 1.5f);
            bool rareEgg = NextFloat() < 0.45f;
            SpawnSingleCollectible(rareEgg ? CollectibleKind.RareEgg : CollectibleKind.Amber, lane, 2.40f, z + 0.5f);
            SpawnSingleCollectible(CollectibleKind.Amber, lane, 2.25f, z + 2.2f);
        }

        private void SpawnObstacleInLane(int lane, ObstacleKind kind, float z)
        {
            var go = RentObstacle(kind);
            if (go == null) return;
            float x = lane * DinoPlayerController.LaneWidth;
            float y = kind == ObstacleKind.Pterodactyl ? 1.55f : kind == ObstacleKind.Meteor ? 11.5f : 0f;
            go.transform.position = new Vector3(x, y, z);

            GameObject ring = null;
            if (kind == ObstacleKind.Meteor)
            {
                ring = RentRing();
                ring.transform.position = new Vector3(x, 0.04f, z - 8f);
            }

            Transform plume = kind == ObstacleKind.LavaGeyser ? go.transform.Find("PlumePivot") : null;
            if (plume != null) plume.localScale = new Vector3(1f, 0.14f, 1f);

            _obstacles.Add(new ActiveObstacle
            {
                Kind = kind,
                Root = go,
                PlumePivot = plume,
                WarningRing = ring,
                Lane = lane,
                Width = 1.05f,
                Height = (kind == ObstacleKind.Log || kind == ObstacleKind.BoneBarrier) ? 0.95f : kind == ObstacleKind.Pterodactyl ? 0.85f : kind == ObstacleKind.Boulder ? 1.45f : 2.1f,
                LengthZ = (kind == ObstacleKind.Log || kind == ObstacleKind.BoneBarrier) ? 1.15f : 1.55f,
                BaseY = y,
                ExtraSpeed = kind == ObstacleKind.Pterodactyl ? 6.5f : 0f,
                WarnTimer = kind == ObstacleKind.Meteor ? 0.5f : 0f
            });
        }

        private void SpawnAmberLine(int lane, float startZ, int count, float y)
        {
            for (int i = 0; i < count; i++)
                SpawnSingleCollectible(CollectibleKind.Amber, lane, y, startZ + i * 2.4f);
        }

        private void SpawnPowerup(int lane, float z)
        {
            CollectibleKind kind = (CollectibleKind)NextRange((int)CollectibleKind.PowerMagnet, (int)CollectibleKind.PowerFrenzy + 1);
            SpawnSingleCollectible(kind, lane, 1.35f, z);
        }

        private void SpawnSingleCollectible(CollectibleKind kind, int lane, float y, float z)
        {
            var go = RentCollectible(kind);
            if (go == null) return;
            go.transform.position = new Vector3(lane * DinoPlayerController.LaneWidth, y, z);
            _collectibles.Add(new ActiveCollectible
            {
                Kind = kind,
                Root = go,
                BaseY = y,
                BobPhase = NextFloat() * 6.28f,
                Radius = kind == CollectibleKind.Amber ? 0.72f : 0.88f
            });
        }

        private void TickBridges(float dt, float speed)
        {
            for (int i = _bridges.Count - 1; i >= 0; i--)
            {
                var b = _bridges[i];
                if (b.Root == null) { _bridges.RemoveAt(i); continue; }
                Vector3 p = b.Root.transform.position;
                p.z -= speed * dt;

                // Seismic Tremor crumble 0.6s after touch!
                if (b.CrumbleTriggered)
                {
                    b.CrumbleTimer -= dt;
                    if (b.CrumbleTimer <= 0f)
                        p.y -= 14f * dt;
                    else
                        p.x = b.Lane * DinoPlayerController.LaneWidth + Mathf.Sin(Time.time * 48f) * 0.08f;
                }

                b.Root.transform.position = p;
                if (p.z < -16f || p.y < -6f)
                {
                    b.Root.SetActive(false);
                    _bridgePool.Enqueue(b.Root);
                    _bridges.RemoveAt(i);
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

                Vector3 pos = o.Root.transform.position;
                if (o.Kind == ObstacleKind.Meteor)
                {
                    pos.z -= speed * dt;
                    if (o.WarningRing != null)
                        o.WarningRing.transform.position = new Vector3(pos.x, 0.04f, pos.z);
                    if (o.WarnTimer > 0f)
                    {
                        o.WarnTimer -= dt;
                    }
                    else
                    {
                        pos.y -= 18f * dt;
                        o.Root.transform.Rotate(220f * dt, 160f * dt, 0f, Space.Self);
                        if (pos.y <= 0.15f)
                        {
                            player.EmitBurst(DinoPalette.FrenzyFlame, 14);
                            _gm.TriggerShake(0.18f);
                            ReturnObstacle(o);
                            _obstacles.RemoveAt(i);
                            continue;
                        }
                    }
                    o.Root.transform.position = pos;
                }
                else
                {
                    pos.z -= (speed + o.ExtraSpeed) * dt;
                    o.Root.transform.position = pos;
                    if (o.Kind == ObstacleKind.LavaGeyser && o.PlumePivot != null)
                    {
                        float targetY = pos.z < 22f ? 1.15f + Mathf.Sin(Time.time * 18f) * 0.12f : 0.14f;
                        Vector3 sc = o.PlumePivot.localScale;
                        sc.y = Mathf.Lerp(sc.y, targetY, dt * 8f);
                        o.PlumePivot.localScale = sc;
                    }
                }

                if (pos.z < -14f)
                {
                    ReturnObstacle(o);
                    _obstacles.RemoveAt(i);
                    continue;
                }

                float centerY = (o.Kind == ObstacleKind.Pterodactyl || o.Kind == ObstacleKind.Meteor)
                    ? pos.y : pos.y + o.Height * 0.5f;
                Bounds oBox = new Bounds(new Vector3(pos.x, centerY, pos.z), new Vector3(o.Width, o.Height, o.LengthZ));

                if (!o.HitProcessed && pBox.Intersects(oBox))
                {
                    o.HitProcessed = true;

                    if (o.Kind == ObstacleKind.Boulder && player.IsFastFalling)
                    {
                        player.TriggerSlamBounce();
                        _gm.OnObstacleSmashed(pos, true);
                        ReturnObstacle(o);
                        _obstacles.RemoveAt(i);
                        continue;
                    }

                    if (player.IsSmashing)
                    {
                        _gm.OnObstacleSmashed(pos, false);
                        ReturnObstacle(o);
                        _obstacles.RemoveAt(i);
                        continue;
                    }

                    if (player.InvulnTimer > 0f) continue;

                    if (o.Kind == ObstacleKind.Log && _gm.ShockwaveTension < 0.72f)
                    {
                        player.ApplyTripStumble();
                        _gm.OnPlayerTripped(pos);
                        ReturnObstacle(o);
                        _obstacles.RemoveAt(i);
                        continue;
                    }

                    if (player.TryConsumeShield())
                    {
                        ReturnObstacle(o);
                        _obstacles.RemoveAt(i);
                        continue;
                    }

                    _gm.TriggerGameOver(o.Kind);
                    return;
                }

                // Close Call (Esquiva Perfeita)
                if (!o.CloseCallAwarded && !o.HitProcessed && pos.z < -0.6f && pos.z > -2.2f)
                {
                    float dx = Mathf.Abs(player.transform.position.x - pos.x);
                    if (dx < 2.2f)
                    {
                        o.CloseCallAwarded = true;
                        _gm.OnCloseCall(player.transform.position + Vector3.up * 2.1f);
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
                pos.z -= speed * dt;
                pos.y = c.BaseY + Mathf.Sin(c.BobPhase) * 0.14f;

                if (player.MagnetTimer > 0f && (c.Kind == CollectibleKind.Amber || c.Kind == CollectibleKind.RareEgg))
                {
                    Vector3 toPlayer = pCenter - pos;
                    if (toPlayer.magnitude < 11f)
                    {
                        pos += toPlayer.normalized * (28f * dt);
                        c.BaseY = pos.y;
                    }
                }

                c.Root.transform.position = pos;
                c.Root.transform.Rotate(0f, 120f * dt, 0f, Space.Self);

                if (pos.z < -12f)
                {
                    ReturnCollectible(c);
                    _collectibles.RemoveAt(i);
                    continue;
                }

                Bounds cBox = new Bounds(pos, Vector3.one * (c.Radius * 2f));
                if (pBox.Intersects(cBox))
                {
                    _gm.OnCollectiblePicked(c.Kind, pos);
                    ReturnCollectible(c);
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
                MeteorSkyRenderer.sharedMaterial.SetColor("_EmissionColor", mg * 3.0f);
            }
            if (TrackRenderer != null && TrackRenderer.sharedMaterial != null)
            {
                // Keep the main wide Jurassic Wooden Bridge texture intact; tint subtly per biome
                Color bridgeTint = Color.Lerp(Color.white, Color.Lerp(a.TrackTint, b.TrackTint, t), 0.22f);
                TrackRenderer.sharedMaterial.SetColor("_BaseColor", bridgeTint);
            }
            if (ValleyFloorRenderer != null && ValleyFloorRenderer.sharedMaterial != null)
            {
                // Preserve dark obsidian crust (~75% dark) + blazing magma vein contrast (THEME_GUIDE.md P0)!
                ValleyFloorRenderer.sharedMaterial.SetColor("_BaseColor", DinoPalette.Hex("#4A3538"));
            }
            if (FarMountainRenderers != null)
            {
                Color mt = Color.Lerp(a.MountainTint, b.MountainTint, t);
                for (int i = 0; i < FarMountainRenderers.Length; i++)
                    if (FarMountainRenderers[i] != null && FarMountainRenderers[i].sharedMaterial != null)
                        FarMountainRenderers[i].sharedMaterial.SetColor("_BaseColor", mt);
            }
        }
    }
}
