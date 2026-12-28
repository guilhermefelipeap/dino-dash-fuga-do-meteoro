#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using DinoDash;

namespace DinoDash.Editor
{
    /// <summary>
    /// Builds and wires the complete 2.5D Unity 6 scene (Assets/Scenes/DinoDashMain.unity)
    /// using our real imported FBX models, PBR textures, Cinemachine 3.x camera, URP lighting & Volume.
    /// </summary>
    public static class DinoSceneBuilder
    {
        [MenuItem("DinoDash/Build Main 2.5D Scene")]
        public static string BuildMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Lighting & Skybox from Art Bible
            var skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Mat_Sky_Jurassic.mat");
            if (skyMat != null) RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = DinoPalette.Biomes[0].AmbientSky;
            RenderSettings.ambientEquatorColor = DinoPalette.Biomes[0].AmbientEquator;
            RenderSettings.ambientGroundColor = DinoPalette.Biomes[0].AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = DinoPalette.Biomes[0].FogColor;
            RenderSettings.fogDensity = DinoPalette.Biomes[0].FogDensity;

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = DinoPalette.Biomes[0].SunColor;
            sun.intensity = DinoPalette.Biomes[0].SunIntensity;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(40f, -34f, 0f);

            // Subtle warm rim backlight from the looming meteor in the upper-right distance
            var rimGo = new GameObject("Meteor Rim Light");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = DinoPalette.AmberGold;
            rim.intensity = 0.55f;
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(24f, 148f, 0f);

            // Global Post-Processing Volume
            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DinoDashPostProcessProfile.asset");
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = volProfile;

            // 2. Main Camera + CinemachineBrain + CinemachineCamera (2.5D 12-degree cinematic framing)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 180f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.AddComponent<CinemachineBrain>();

            var followTarget = new GameObject("CameraFollowTarget").transform;
            followTarget.position = new Vector3(1.5f, 1.6f, 0f);

            var vcamGo = new GameObject("CM_25D_Camera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = followTarget;
            vcam.Lens.FieldOfView = 46f;
            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(-2.1f, 2.35f, -12.6f); // Slight 2.5D angle showing depth & horizon!
            follow.TrackerSettings.PositionDamping = new Vector3(0.4f, 0.55f, 0.5f);
            var rotComp = vcamGo.AddComponent<CinemachineRotationComposer>();
            rotComp.TargetOffset = new Vector3(1.4f, 0.25f, 0f);
            vcamGo.AddComponent<CinemachineImpulseListener>();

            // 3. Build Ground Track (textured PBR surface + stone edge curb — zero bare planes!)
            var worldRoot = new GameObject("World");
            var worldMgr = worldRoot.AddComponent<DinoWorldManager>();
            worldMgr.KeyDirectionalLight = sun;
            worldMgr.SkyboxMat = skyMat;

            var texJungle = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_jungle.png");
            var texCanyon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_canyon.png");
            var texVolcanic = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_volcanic.png");
            var texFossil = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_fossil.png");
            worldMgr.BiomeGroundTextures = new[] { texJungle, texCanyon, texVolcanic, texFossil };

            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            var trackMat = EnsureMaterial("Assets/Art/Materials/Mat_TrackGround.mat", litShader, DinoPalette.Biomes[0].TrackTint, texJungle, new Vector2(18f, 2.5f));
            var curbMat = EnsureMaterial("Assets/Art/Materials/Mat_TrackCurb.mat", litShader, DinoPalette.Biomes[0].GroundHorizonColor, texCanyon, new Vector2(22f, 1f));
            var mountainMat = EnsureMaterial("Assets/Art/Materials/Mat_FarMountains.mat", litShader, DinoPalette.Biomes[0].MountainTint, null, Vector2.one);

            var trackGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trackGo.name = "GroundTrackDeck";
            Object.DestroyImmediate(trackGo.GetComponent<Collider>());
            trackGo.transform.SetParent(worldRoot.transform, false);
            trackGo.transform.position = new Vector3(10f, -0.5f, 0.5f);
            trackGo.transform.localScale = new Vector3(90f, 1.0f, 7.5f);
            var trackRend = trackGo.GetComponent<Renderer>();
            trackRend.sharedMaterial = trackMat;
            worldMgr.GroundTrackSegments = new[] { trackRend };

            // Raised front stone curb for crisp 2.5D foreground depth
            var curbGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            curbGo.name = "GroundFrontCurb";
            Object.DestroyImmediate(curbGo.GetComponent<Collider>());
            curbGo.transform.SetParent(worldRoot.transform, false);
            curbGo.transform.position = new Vector3(10f, -1.35f, -3.45f);
            curbGo.transform.localScale = new Vector3(90f, 2.1f, 0.8f);
            curbGo.GetComponent<Renderer>().sharedMaterial = curbMat;

            // Seamless atmospheric valley floor extending to horizon (eliminates any dark void gap)
            var valleyMat = EnsureMaterial("Assets/Art/Materials/Mat_ValleyFloor.mat", litShader, DinoPalette.Biomes[0].GroundHorizonColor, null, Vector2.one);
            var valleyGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            valleyGo.name = "DistantValleyFloor";
            Object.DestroyImmediate(valleyGo.GetComponent<Collider>());
            valleyGo.transform.SetParent(worldRoot.transform, false);
            valleyGo.transform.position = new Vector3(14f, -1.2f, 28f);
            valleyGo.transform.localScale = new Vector3(160f, 1.0f, 56f);
            var valleyRend = valleyGo.GetComponent<Renderer>();
            valleyRend.sharedMaterial = valleyMat;
            worldMgr.ValleyFloorRenderer = valleyRend;

            // Stylized smooth conical 3D volcano / mountain peaks along the horizon
            var coneMesh = CreateConeMesh(14, 1.0f, 0.16f, 1.0f);
            AssetDatabase.CreateAsset(coneMesh, "Assets/Art/Materials/Mesh_VolcanoCone.asset");
            var mtRenderers = new List<Renderer>();
            float[] mtX = { -28f, -10f, 8f, 26f, 46f, 64f };
            float[] mtH = { 16f, 24f, 19f, 28f, 21f, 17f };
            float[] mtR = { 13f, 17f, 15f, 19f, 15f, 14f };
            for (int i = 0; i < mtX.Length; i++)
            {
                var mt = new GameObject($"FarVolcano_{i}");
                mt.transform.SetParent(worldRoot.transform, false);
                mt.transform.position = new Vector3(mtX[i], -1.2f, 38f + (i % 2) * 9f);
                mt.transform.localScale = new Vector3(mtR[i], mtH[i], mtR[i]);
                mt.AddComponent<MeshFilter>().sharedMesh = coneMesh;
                var mr = mt.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mountainMat;
                mtRenderers.Add(mr);
            }
            worldMgr.FarMountainRenderers = mtRenderers.ToArray();

            // Generate soft radial glowing circle texture for ALL particle systems (no harsh square quads!)
            var softTex = EnsureSoftParticleTexture("Assets/Art/Textures/tex_particle_soft.png");

            // Giant Looming Fiery Meteor cleanly framed in the upper-right sky
            var meteorSky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            meteorSky.name = "SkyMeteor";
            Object.DestroyImmediate(meteorSky.GetComponent<Collider>());
            meteorSky.transform.SetParent(worldRoot.transform, false);
            meteorSky.transform.position = new Vector3(23f, 10.6f, 36f);
            meteorSky.transform.localScale = Vector3.one * 2.5f;
            var meteorMat = EnsureMaterial("Assets/Art/Materials/Mat_SkyMeteor.mat", litShader, DinoPalette.AmberBright, null, Vector2.one);
            meteorMat.EnableKeyword("_EMISSION");
            meteorMat.SetColor("_EmissionColor", DinoPalette.AmberGold * 3.4f);
            var meteorRend = meteorSky.GetComponent<Renderer>();
            meteorRend.sharedMaterial = meteorMat;
            worldMgr.MeteorSkyRenderer = meteorRend;

            var cometPs = CreateStyledParticles(meteorSky, "SkyMeteorTrail", DinoPalette.AccentOrange, 2.2f, 18f, 1.4f, softTex, true);
            var cometVel = cometPs.velocityOverLifetime;
            cometVel.enabled = true;
            cometVel.x = 4.2f;
            cometVel.y = 3.2f;

            // Pursuing Volumetric Volcanic Shockwave on the left (soft glowing orange/smoke clouds!)
            var swGo = new GameObject("VolcanicShockwave");
            swGo.transform.SetParent(worldRoot.transform, false);
            swGo.transform.position = new Vector3(-9.5f, 2.2f, 0.2f);
            var swPs = CreateStyledParticles(swGo, "ShockwaveSmoke", new Color(DinoPalette.ShockwaveCore.r, DinoPalette.ShockwaveCore.g, DinoPalette.ShockwaveCore.b, 0.55f), 2.8f, 14f, 2.2f, softTex, false);
            var swShape = swPs.shape;
            swShape.shapeType = ParticleSystemShapeType.Box;
            swShape.scale = new Vector3(1.8f, 4.6f, 4.2f);
            var swLightGo = new GameObject("ShockwaveGlow");
            swLightGo.transform.SetParent(swGo.transform, false);
            swLightGo.transform.localPosition = new Vector3(1.2f, 0f, 0f);
            var swLight = swLightGo.AddComponent<Light>();
            swLight.type = LightType.Point;
            swLight.color = DinoPalette.FrenzyFlame;
            swLight.range = 10f;
            swLight.intensity = 4f;
            worldMgr.ShockwaveWall = swGo.transform;
            worldMgr.ShockwaveLight = swLight;

            // Ambient soft glowing embers drifting across the 2.5D atmosphere
            var embGo = new GameObject("ForegroundEmbers");
            embGo.transform.SetParent(worldRoot.transform, false);
            embGo.transform.position = new Vector3(6f, 2.5f, -2.2f);
            var embPs = CreateStyledParticles(embGo, "Embers", new Color(DinoPalette.AmberBright.r, DinoPalette.AmberBright.g, DinoPalette.AmberBright.b, 0.78f), 0.18f, 12f, 4.2f, softTex, true);
            var embShape = embPs.shape;
            embShape.shapeType = ParticleSystemShapeType.Box;
            embShape.scale = new Vector3(24f, 6.5f, 2f);
            var embVel = embPs.velocityOverLifetime;
            embVel.enabled = true;
            embVel.x = -4.2f;
            embVel.y = 0.6f;
            worldMgr.ForegroundEmbers = embPs;

            // 4. Wire Hidden Prefab Templates from real imported FBX Models
            var templatesRoot = new GameObject("AssetTemplates");
            templatesRoot.transform.SetParent(worldRoot.transform, false);

            worldMgr.PrefabLog = SpawnTemplate("Assets/Art/Models/Prop_Log.fbx", templatesRoot.transform, Vector3.one, Vector3.zero);
            worldMgr.PrefabBoulder = SpawnTemplate("Assets/Art/Models/Prop_Boulder.fbx", templatesRoot.transform, Vector3.one, Vector3.zero);
            worldMgr.PrefabRockPillar = SpawnTemplate("Assets/Art/Models/Env_RockPillar.fbx", templatesRoot.transform, Vector3.one, Vector3.zero);
            worldMgr.PrefabBridge = SpawnTemplate("Assets/Art/Models/Prop_Bridge.fbx", templatesRoot.transform, Vector3.one, Vector3.zero);
            worldMgr.PrefabPterodactyl = SpawnTemplate("Assets/Art/Models/Enemy_Pterodactyl.fbx", templatesRoot.transform, Vector3.one * 0.95f, new Vector3(0f, 180f, 0f));
            worldMgr.PrefabMeteor = SpawnTemplate("Assets/Art/Models/Hazard_Meteor.fbx", templatesRoot.transform, Vector3.one * 0.95f, Vector3.zero);
            worldMgr.PrefabLavaGeyser = SpawnTemplate("Assets/Art/Models/Hazard_LavaGeyser.fbx", templatesRoot.transform, Vector3.one * 0.95f, Vector3.zero);
            worldMgr.PrefabAmber = SpawnTemplate("Assets/Art/Models/Prop_Amber.fbx", templatesRoot.transform, Vector3.one * 0.88f, Vector3.zero);
            worldMgr.PrefabEgg = SpawnTemplate("Assets/Art/Models/Prop_Egg.fbx", templatesRoot.transform, Vector3.one * 0.92f, Vector3.zero);
            worldMgr.PrefabPalmTree = SpawnTemplate("Assets/Art/Models/Env_PalmTree.fbx", templatesRoot.transform, Vector3.one, Vector3.zero);
            worldMgr.PrefabFossilRib = SpawnTemplate("Assets/Art/Models/Env_FossilRib.fbx", templatesRoot.transform, Vector3.one, Vector3.zero);
            worldMgr.PrefabBossApex = SpawnTemplate("Assets/Art/Models/Boss_ApexAlpha.fbx", templatesRoot.transform, Vector3.one * 0.95f, new Vector3(0f, 180f, 0f));
            worldMgr.PrefabBossQuetz = SpawnTemplate("Assets/Art/Models/Boss_Quetzalcoatlus.fbx", templatesRoot.transform, Vector3.one * 0.92f, new Vector3(0f, 180f, 0f));

            // Assign crisp URP PBR materials to Palm fronds and sculpted Apex Alpha boss (avoids FBX Mix-node fallback)
            var texMagma = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_magma_skin.png");
            var texFossilSkin = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_fossil_skin.png");

            var matPalmLeaf = EnsureMaterial("Assets/Art/Materials/Mat_PalmLeaf_URP.mat", litShader, DinoPalette.Hex("#47A856"), texJungle, Vector2.one);
            if (worldMgr.PrefabPalmTree != null)
            {
                foreach (var r in worldMgr.PrefabPalmTree.GetComponentsInChildren<Renderer>(true))
                    if (r.gameObject.name.Contains("Frond")) r.sharedMaterial = matPalmLeaf;
            }

            var matApexBody = EnsureMaterial("Assets/Art/Materials/Mat_ApexAlpha_URP.mat", litShader, DinoPalette.Hex("#A82028"), texMagma, Vector2.one);
            matApexBody.EnableKeyword("_EMISSION");
            matApexBody.SetColor("_EmissionColor", DinoPalette.Hex("#7A1208") * 0.95f);
            EditorUtility.SetDirty(matApexBody);
            if (worldMgr.PrefabBossApex != null)
            {
                foreach (var r in worldMgr.PrefabBossApex.GetComponentsInChildren<Renderer>(true))
                    if (r.gameObject.name.Contains("Body")) r.sharedMaterial = matApexBody;
            }

            // 5. Build Player Dinosaur Controller with ALL 5 real 3D playable species + Magma/Fossil Skins!
            var playerGo = new GameObject("DinoPlayer");
            var playerCtrl = playerGo.AddComponent<DinoPlayerController>();
            var visualPivot = new GameObject("VisualPivot").transform;
            visualPivot.SetParent(playerGo.transform, false);
            playerCtrl.VisualPivot = visualPivot;

            var rexyModel = SpawnPlayerModel("Assets/Art/Models/Rexy.fbx", visualPivot, "Model_Rexy", Vector3.one, new Vector3(0f, 180f, 0f));
            var veloModel = SpawnPlayerModel("Assets/Art/Models/Velo.fbx", visualPivot, "Model_Velo", Vector3.one * 1.15f, new Vector3(0f, 180f, 0f));
            var trikeModel = SpawnPlayerModel("Assets/Art/Models/Trike.fbx", visualPivot, "Model_Trike", Vector3.one * 1.05f, new Vector3(0f, 180f, 0f));
            var ankyloModel = SpawnPlayerModel("Assets/Art/Models/Ankylo.fbx", visualPivot, "Model_Ankylo", Vector3.one * 1.05f, new Vector3(0f, 180f, 0f));
            var pteraModel = SpawnPlayerModel("Assets/Art/Models/Ptera.fbx", visualPivot, "Model_Ptera", Vector3.one * 1.02f, new Vector3(0f, 180f, 0f));
            veloModel.SetActive(false);
            trikeModel.SetActive(false);
            ankyloModel.SetActive(false);
            pteraModel.SetActive(false);
            playerCtrl.DinoModels = new[] { rexyModel, veloModel, trikeModel, ankyloModel, pteraModel };

            var matSkinMagma = EnsureMaterial("Assets/Art/Materials/Mat_Skin_Magma.mat", litShader, Color.white, texMagma, Vector2.one);
            matSkinMagma.EnableKeyword("_EMISSION");
            matSkinMagma.SetColor("_EmissionColor", DinoPalette.FrenzyFlame * 0.55f);
            EditorUtility.SetDirty(matSkinMagma);
            var matSkinFossil = EnsureMaterial("Assets/Art/Materials/Mat_Skin_Fossil.mat", litShader, Color.white, texFossilSkin, Vector2.one);
            playerCtrl.SkinMagmaMaterial = matSkinMagma;
            playerCtrl.SkinFossilMaterial = matSkinFossil;

            // Translucent Shield Bubble (URP Unlit Transparent so Rexy stays crystal clear inside!)
            var shieldGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shieldGo.name = "ShieldBubble";
            Object.DestroyImmediate(shieldGo.GetComponent<Collider>());
            shieldGo.transform.SetParent(visualPivot, false);
            shieldGo.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            shieldGo.transform.localScale = Vector3.one * 2.35f;
            var unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            var shieldMat = EnsureMaterial("Assets/Art/Materials/Mat_ShieldBubble.mat", unlitShader != null ? unlitShader : litShader, new Color(DinoPalette.ShieldCyan.r, DinoPalette.ShieldCyan.g, DinoPalette.ShieldCyan.b, 0.22f), null, Vector2.one);
            shieldMat.SetFloat("_Surface", 1f);
            shieldMat.SetFloat("_Blend", 0f);
            shieldMat.SetFloat("_AlphaClip", 0f);
            shieldMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            shieldMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            shieldMat.SetInt("_ZWrite", 0);
            shieldMat.SetOverrideTag("RenderType", "Transparent");
            shieldMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            shieldMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            shieldMat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(shieldMat);
            shieldGo.GetComponent<Renderer>().sharedMaterial = shieldMat;
            shieldGo.SetActive(false);
            playerCtrl.ShieldBubble = shieldGo;

            // Player Particle Systems (Soft Radial Dust, Dash Flame, Impact Burst)
            playerCtrl.DustParticles = CreateStyledParticles(playerGo, "FootDust", new Color(DinoPalette.DustWarm.r, DinoPalette.DustWarm.g, DinoPalette.DustWarm.b, 0.65f), 0.42f, 12f, 0.55f, softTex, false);
            playerCtrl.DustParticles.transform.localPosition = new Vector3(-0.3f, 0.15f, 0f);

            playerCtrl.DashFlameParticles = CreateStyledParticles(playerGo, "DashFlames", DinoPalette.AccentOrange, 0.72f, 30f, 0.42f, softTex, true);
            playerCtrl.DashFlameParticles.transform.localPosition = new Vector3(-0.2f, 0.85f, 0f);

            playerCtrl.BurstParticles = CreateStyledParticles(playerGo, "ImpactBurst", DinoPalette.AmberGold, 0.44f, 0f, 0.55f, softTex, true);
            playerCtrl.BurstParticles.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var burstMain = playerCtrl.BurstParticles.main;
            burstMain.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 8.5f);

            // 6. Audio Manager, UI Manager, and GameManager
            var audioGo = new GameObject("DinoAudioManager");
            audioGo.AddComponent<DinoAudioManager>();

            var uiGo = new GameObject("DinoUIManager");
            var uiMgr = uiGo.AddComponent<DinoUIManager>();
            uiMgr.UICamera = cam;

            var gmGo = new GameObject("DinoGameManager");
            var gm = gmGo.AddComponent<DinoGameManager>();
            var impulse = gmGo.AddComponent<CinemachineImpulseSource>();
            gm.Player = playerCtrl;
            gm.World = worldMgr;
            gm.UI = uiMgr;
            gm.GameplayCamera = vcam;
            gm.ImpulseSource = impulse;
            gm.CameraFollowTarget = followTarget;

            // 7. Save Scene and register in EditorBuildSettings as Scene 0
            string scenePath = "Assets/Scenes/DinoDashMain.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();

            return $"SCENE_BUILT_OK: {scenePath} (Full Roster wired: Rexy, Velo, Trike, Ankylo, Ptera + Magma/Fossil Skins + ApexAlpha, Quetzalcoatlus, LavaGeyser + all props)";
        }

        private static GameObject SpawnTemplate(string fbxPath, Transform parent, Vector3 scale, Vector3 euler)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab == null)
            {
                Debug.LogError($"Missing model asset at {fbxPath}");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.SetActive(false);
            return go;
        }

        private static GameObject SpawnPlayerModel(string fbxPath, Transform parent, string name, Vector3 scale, Vector3 euler)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            return go;
        }

        private static Material EnsureMaterial(string path, Shader shader, Color color, Texture2D tex, Vector2 tiling)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D EnsureSoftParticleTexture(string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (existing != null) return existing;

            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var cols = new Color[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                    cols[y * sz + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            System.IO.File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Mesh CreateConeMesh(int segments, float bottomR, float topR, float height)
        {
            var mesh = new Mesh { name = "StylizedVolcanoCone" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float a = t * Mathf.PI * 2f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                verts.Add(new Vector3(ca * bottomR, 0f, sa * bottomR));
                uvs.Add(new Vector2(t, 0f));
                verts.Add(new Vector3(ca * topR, height, sa * topR));
                uvs.Add(new Vector2(t, 1f));
            }
            for (int i = 0; i < segments; i++)
            {
                int b0 = i * 2;
                int t0 = b0 + 1;
                int b1 = b0 + 2;
                int t1 = b0 + 3;
                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static ParticleSystem CreateStyledParticles(GameObject parent, string childName, Color color, float size, float rateOverTime, float lifetime, Texture2D softTex, bool additive)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(parent.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = color;
            main.startSize = size;
            main.startLifetime = lifetime;
            main.startSpeed = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var em = ps.emission;
            em.rateOverTime = rateOverTime;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            var pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var pMat = EnsureMaterial($"Assets/Art/Materials/Mat_Particle_{childName}.mat", pShader != null ? pShader : Shader.Find("Universal Render Pipeline/Unlit"), Color.white, softTex, Vector2.one);
            pMat.SetFloat("_Surface", 1f); // Transparent
            pMat.SetFloat("_Blend", additive ? 2f : 0f); // 2 = Additive, 0 = Alpha
            pMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            pMat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            pMat.SetInt("_ZWrite", 0);
            pMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            pMat.renderQueue = 3000;
            EditorUtility.SetDirty(pMat);
            rend.sharedMaterial = pMat;
            return ps;
        }
    }
}
#endif
