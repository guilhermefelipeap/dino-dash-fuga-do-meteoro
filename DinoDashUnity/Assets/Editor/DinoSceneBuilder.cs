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
    /// Builds the complete Subway Surfers 3-Lane 3D scene (Assets/Scenes/DinoDashMain.unity)
    /// using ALL 12 real Hunyuan 3D FBX models, ScriptableObjects, grounded Vine Bridge with Ramp,
    /// 3-lane track with divider rails & curbs, flanking jungle/canyon/volcanic scenery, and behind-the-dino Cinemachine 3.x rig!
    /// </summary>
    public static class DinoSceneBuilder
    {
        [MenuItem("DinoDash/Build Main 3-Lane Subway Surfers Scene")]
        public static string BuildMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Lighting & Skybox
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
            sunGo.transform.rotation = Quaternion.Euler(42f, -26f, 0f);

            var rimGo = new GameObject("Meteor Rim Light");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = DinoPalette.AmberGold;
            rim.intensity = 0.65f;
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(18f, 180f, 0f); // Warm rim light coming straight from the meteor ahead!

            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DinoDashPostProcessProfile.asset");
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = volProfile;

            // 2. Main Camera + Subway Surfers Behind-the-Dino Cinemachine 3.x Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.AddComponent<CinemachineBrain>();

            var followTarget = new GameObject("CameraFollowTarget").transform;
            followTarget.position = new Vector3(0f, 1.5f, 10f);

            var vcamGo = new GameObject("CM_Subway3Lane_Camera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = followTarget;
            vcam.Lens.FieldOfView = 52f;
            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 3.8f, -17.5f);
            follow.TrackerSettings.PositionDamping = new Vector3(0.25f, 0.35f, 0.25f);
            var rotComp = vcamGo.AddComponent<CinemachineRotationComposer>();
            rotComp.TargetOffset = Vector3.zero;
            vcamGo.AddComponent<CinemachineImpulseListener>();

            // 3. Build 3-Lane Track along +Z (X = -2.65, 0, +2.65) with divider rails & raised stone curbs!
            var worldRoot = new GameObject("World");
            var worldMgr = worldRoot.AddComponent<DinoWorldManager>();
            worldMgr.KeyDirectionalLight = sun;
            worldMgr.SkyboxMat = skyMat;

            var texJungle = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_jungle.png");
            var texCanyon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_canyon.png");
            var texVolcanic = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_volcanic.png");
            var texFossil = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_fossil.png");
            var texBridgeDeck = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_bridge_deck.png");
            var texLavaSea = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_lava_sea.png");
            worldMgr.BiomeGroundTextures = new[] { texJungle, texCanyon, texVolcanic, texFossil };

            // Mark bridge deck normal map as NormalMap
            string bridgeNrmPath = "Assets/Art/Textures/tex_bridge_deck_nrm.png";
            var bNrmImp = AssetImporter.GetAtPath(bridgeNrmPath) as TextureImporter;
            if (bNrmImp != null && bNrmImp.textureType != TextureImporterType.NormalMap)
            {
                bNrmImp.textureType = TextureImporterType.NormalMap;
                bNrmImp.SaveAndReimport();
            }
            var texBridgeNrm = AssetDatabase.LoadAssetAtPath<Texture2D>(bridgeNrmPath);

            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            // Brand-new hand-painted Jurassic Wooden Plank & Rope Bridge Deck material!
            var trackMat = EnsureMaterial("Assets/Art/Materials/Mat_TrackGround.mat", litShader, Color.white, texBridgeDeck != null ? texBridgeDeck : texJungle, new Vector2(1f, 18f));
            trackMat.SetFloat("_Smoothness", 0.22f);
            if (texBridgeNrm != null) { trackMat.EnableKeyword("_NORMALMAP"); trackMat.SetTexture("_BumpMap", texBridgeNrm); trackMat.SetFloat("_BumpScale", 0.9f); }
            EditorUtility.SetDirty(trackMat);

            // Matching Mini-Bridge material (tiling 1x2 for widened mini-bridges & ramps)
            var miniBridgeMat = EnsureMaterial("Assets/Art/Materials/Mat_MiniBridgeDeck.mat", litShader, Color.white, texBridgeDeck != null ? texBridgeDeck : texJungle, new Vector2(1f, 2.2f));
            miniBridgeMat.SetFloat("_Smoothness", 0.22f);
            if (texBridgeNrm != null) { miniBridgeMat.EnableKeyword("_NORMALMAP"); miniBridgeMat.SetTexture("_BumpMap", texBridgeNrm); miniBridgeMat.SetFloat("_BumpScale", 0.9f); }
            EditorUtility.SetDirty(miniBridgeMat);

            var curbMat = EnsureMaterial("Assets/Art/Materials/Mat_TrackCurb.mat", litShader, DinoPalette.Hex("#5B3418"), texBridgeDeck != null ? texBridgeDeck : texCanyon, new Vector2(0.3f, 24f));
            var railMat = EnsureMaterial("Assets/Art/Materials/Mat_LaneRail.mat", litShader, DinoPalette.Hex("#2F1B0E"), null, Vector2.one);

            // Permanent Glowing Molten Lava Sea below the bridge!
            var valleyMat = EnsureMaterial("Assets/Art/Materials/Mat_ValleyFloor.mat", litShader, DinoPalette.Hex("#FF5E1A"), texLavaSea != null ? texLavaSea : texVolcanic, new Vector2(18f, 18f));
            valleyMat.EnableKeyword("_EMISSION");
            valleyMat.SetTexture("_EmissionMap", texLavaSea != null ? texLavaSea : texVolcanic);
            valleyMat.SetColor("_EmissionColor", DinoPalette.Hex("#FF4200") * 1.35f);
            valleyMat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(valleyMat);

            var mountainMat = EnsureMaterial("Assets/Art/Materials/Mat_FarMountains.mat", litShader, DinoPalette.Biomes[0].MountainTint, null, Vector2.one);

            // Main WIDE Elevated Jurassic Bridge running forward along +Z (width 9.8m so 3 lanes at -2.9, 0, +2.9 fit comfortably!)
            var trackGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trackGo.name = "Track_3Lane_Deck";
            Object.DestroyImmediate(trackGo.GetComponent<Collider>());
            trackGo.transform.SetParent(worldRoot.transform, false);
            trackGo.transform.position = new Vector3(0f, -0.32f, 56f);
            trackGo.transform.localScale = new Vector3(9.8f, 0.64f, 155f);
            var trackRend = trackGo.GetComponent<Renderer>();
            trackRend.sharedMaterial = trackMat;
            worldMgr.TrackRenderer = trackRend;

            // Subtle dark plank lane dividers separating Left / Center / Right lanes on the wide bridge!
            foreach (float rx in new[] { -1.45f, 1.45f })
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = rx < 0 ? "LaneDivider_L" : "LaneDivider_R";
                Object.DestroyImmediate(rail.GetComponent<Collider>());
                rail.transform.SetParent(worldRoot.transform, false);
                rail.transform.position = new Vector3(rx, 0.012f, 56f);
                rail.transform.localScale = new Vector3(0.10f, 0.024f, 155f);
                rail.GetComponent<Renderer>().sharedMaterial = railMat;
            }

            // Sleek low wooden bridge side beams (low enough so the glowing lava drop-off is clearly visible on both sides!)
            foreach (float cx in new[] { -4.98f, 4.98f })
            {
                var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                curb.name = cx < 0 ? "TrackCurb_L" : "TrackCurb_R";
                Object.DestroyImmediate(curb.GetComponent<Collider>());
                curb.transform.SetParent(worldRoot.transform, false);
                curb.transform.position = new Vector3(cx, -0.10f, 56f);
                curb.transform.localScale = new Vector3(0.28f, 0.36f, 155f);
                curb.GetComponent<Renderer>().sharedMaterial = curbMat;
            }

            // Bridge support pillars plunging down into the glowing lava sea!
            for (int pz = 0; pz < 10; pz++)
            {
                float zPos = -4f + pz * 14f;
                foreach (float px in new[] { -4.4f, 4.4f })
                {
                    var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pillar.name = $"BridgePillar_{pz}_{px}";
                    Object.DestroyImmediate(pillar.GetComponent<Collider>());
                    pillar.transform.SetParent(worldRoot.transform, false);
                    pillar.transform.position = new Vector3(px, -2.0f, zPos);
                    pillar.transform.localScale = new Vector3(0.55f, 1.9f, 0.55f);
                    pillar.GetComponent<Renderer>().sharedMaterial = curbMat;
                }
            }

            // Glowing Molten Lava Sea far below the bridge (Y = -3.4f)!
            var valleyGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            valleyGo.name = "MoltenLavaSea";
            Object.DestroyImmediate(valleyGo.GetComponent<Collider>());
            valleyGo.transform.SetParent(worldRoot.transform, false);
            valleyGo.transform.position = new Vector3(0f, -3.9f, 65f);
            valleyGo.transform.localScale = new Vector3(190f, 1.0f, 190f);
            var valleyRend = valleyGo.GetComponent<Renderer>();
            valleyRend.sharedMaterial = valleyMat;
            worldMgr.ValleyFloorRenderer = valleyRend;

            // Distant Volcanic Mountain Range dead ahead on the +Z horizon!
            var coneMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Materials/Mesh_VolcanoCone.asset");
            var mtRenderers = new List<Renderer>();
            float[] mtX = { -42f, -24f, -9f, 9f, 26f, 44f };
            float[] mtZ = { 108f, 122f, 132f, 128f, 118f, 106f };
            float[] mtH = { 28f, 38f, 32f, 42f, 34f, 26f };
            float[] mtR = { 20f, 24f, 22f, 26f, 22f, 18f };
            for (int i = 0; i < mtX.Length; i++)
            {
                var mt = new GameObject($"HorizonVolcano_{i}");
                mt.transform.SetParent(worldRoot.transform, false);
                mt.transform.position = new Vector3(mtX[i], -1.1f, mtZ[i]);
                mt.transform.localScale = new Vector3(mtR[i], mtH[i], mtR[i]);
                if (coneMesh != null) mt.AddComponent<MeshFilter>().sharedMesh = coneMesh;
                var mr = mt.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mountainMat;
                mtRenderers.Add(mr);
            }
            worldMgr.FarMountainRenderers = mtRenderers.ToArray();

            var softTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_particle_soft.png");

            // Colossal Burning Meteor streaking across the sky straight ahead!
            var meteorSky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            meteorSky.name = "SkyMeteor";
            Object.DestroyImmediate(meteorSky.GetComponent<Collider>());
            meteorSky.transform.SetParent(worldRoot.transform, false);
            meteorSky.transform.position = new Vector3(14f, 24f, 102f);
            meteorSky.transform.localScale = Vector3.one * 5.2f;
            var meteorMat = EnsureMaterial("Assets/Art/Materials/Mat_SkyMeteor.mat", litShader, DinoPalette.AmberBright, null, Vector2.one);
            meteorMat.EnableKeyword("_EMISSION");
            meteorMat.SetColor("_EmissionColor", DinoPalette.AmberGold * 3.4f);
            var meteorRend = meteorSky.GetComponent<Renderer>();
            meteorRend.sharedMaterial = meteorMat;
            worldMgr.MeteorSkyRenderer = meteorRend;

            var cometPs = CreateStyledParticles(meteorSky, "SkyMeteorTrail", DinoPalette.AccentOrange, 4.2f, 20f, 1.5f, softTex, true);
            var cometVel = cometPs.velocityOverLifetime;
            cometVel.enabled = true;
            cometVel.x = 4.5f;
            cometVel.y = 4.2f;

            // Drifting glowing embers rushing past camera along -Z!
            var embGo = new GameObject("ForegroundEmbers");
            embGo.transform.SetParent(worldRoot.transform, false);
            embGo.transform.position = new Vector3(0f, 3.2f, 18f);
            var embPs = CreateStyledParticles(embGo, "Embers", new Color(DinoPalette.AmberBright.r, DinoPalette.AmberBright.g, DinoPalette.AmberBright.b, 0.78f), 0.22f, 16f, 2.8f, softTex, true);
            var embShape = embPs.shape;
            embShape.shapeType = ParticleSystemShapeType.Box;
            embShape.scale = new Vector3(16f, 5.5f, 32f);
            var embVel = embPs.velocityOverLifetime;
            embVel.enabled = true;
            embVel.z = -12f;
            worldMgr.ForegroundEmbers = embPs;

            // 4. Wire ALL 12 Real Hunyuan 3D Models + Grounded Vine Bridge with Ramp!
            var templatesRoot = new GameObject("AssetTemplates");
            templatesRoot.transform.SetParent(worldRoot.transform, false);

            worldMgr.PrefabLog = SpawnTemplate("Assets/Art/Models/Prop_Log.fbx", templatesRoot.transform, new Vector3(1.05f, 0.85f, 0.90f), Vector3.zero, "Prop_Log", litShader);
            worldMgr.PrefabBoneObstacle = SpawnTemplate("Assets/Art/Models/Env_FossilRib.fbx", templatesRoot.transform, new Vector3(0.46f, 0.40f, 0.45f), new Vector3(0f, 90f, 0f), null, litShader);
            worldMgr.PrefabBoulder = SpawnTemplate("Assets/Art/Models/Prop_Boulder.fbx", templatesRoot.transform, Vector3.one, Vector3.zero, "Prop_Boulder", litShader);
            worldMgr.PrefabRockPillar = SpawnTemplate("Assets/Art/Models/Env_RockPillar.fbx", templatesRoot.transform, Vector3.one, Vector3.zero, null, litShader);
            worldMgr.PrefabPterodactyl = SpawnTemplate("Assets/Art/Models/Enemy_Pterodactyl.fbx", templatesRoot.transform, Vector3.one, Vector3.zero, "Enemy_Pterodactyl", litShader);
            worldMgr.PrefabMeteor = SpawnTemplate("Assets/Art/Models/Hazard_Meteor.fbx", templatesRoot.transform, Vector3.one * 1.15f, Vector3.zero, null, litShader);
            worldMgr.PrefabLavaGeyser = SpawnTemplate("Assets/Art/Models/Hazard_LavaGeyser.fbx", templatesRoot.transform, Vector3.one * 1.1f, Vector3.zero, null, litShader);
            worldMgr.PrefabAmber = SpawnTemplate("Assets/Art/Models/Prop_Amber.fbx", templatesRoot.transform, Vector3.one * 0.92f, Vector3.zero, "Prop_Amber", litShader);
            worldMgr.PrefabEgg = SpawnTemplate("Assets/Art/Models/Prop_Egg.fbx", templatesRoot.transform, Vector3.one * 0.95f, Vector3.zero, "Prop_Egg", litShader);
            worldMgr.PrefabPalmTree = SpawnTemplate("Assets/Art/Models/Env_PalmTree.fbx", templatesRoot.transform, Vector3.one, Vector3.zero, null, litShader);
            worldMgr.PrefabFossilRib = SpawnTemplate("Assets/Art/Models/Env_FossilRib.fbx", templatesRoot.transform, Vector3.one, Vector3.zero, null, litShader);
            worldMgr.PrefabBossApex = SpawnTemplate("Assets/Art/Models/Boss_ApexAlpha.fbx", templatesRoot.transform, Vector3.one, Vector3.zero, "Boss_ApexAlpha", litShader);
            worldMgr.PrefabBossQuetz = SpawnTemplate("Assets/Art/Models/Boss_Quetzalcoatlus.fbx", templatesRoot.transform, Vector3.one, Vector3.zero, "Boss_Quetzalcoatlus", litShader);

            // Apply lush emerald material to palm tree fronds
            var matPalmLeaf = EnsureMaterial("Assets/Art/Materials/Mat_PalmLeaf_URP.mat", litShader, DinoPalette.Hex("#47A856"), texJungle, Vector2.one);
            if (worldMgr.PrefabPalmTree != null)
                foreach (var r in worldMgr.PrefabPalmTree.GetComponentsInChildren<Renderer>(true))
                    if (r.gameObject.name.Contains("Frond")) r.sharedMaterial = matPalmLeaf;

            // Build WIDENED, Newly-Textured Elevated Mini-Bridge + Smooth Wooden Plank Ramp!
            var bridgeWrapper = new GameObject("Template_GroundedBridge");
            bridgeWrapper.transform.SetParent(templatesRoot.transform, false);
            var bridgeMesh = SpawnTemplate("Assets/Art/Models/Prop_Bridge.fbx", bridgeWrapper.transform, new Vector3(1.36f, 1.0f, 1.05f), new Vector3(0f, 90f, 0f), null, litShader);
            if (bridgeMesh != null)
            {
                bridgeMesh.SetActive(true);
                foreach (var r in bridgeMesh.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = miniBridgeMat;
            }
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "BridgeEntryRamp";
            Object.DestroyImmediate(ramp.GetComponent<Collider>());
            ramp.transform.SetParent(bridgeWrapper.transform, false);
            ramp.transform.localPosition = new Vector3(0f, 0.72f, -4.15f);
            ramp.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            ramp.transform.localScale = new Vector3(3.15f, 0.22f, 3.65f);
            ramp.GetComponent<Renderer>().sharedMaterial = miniBridgeMat;
            bridgeWrapper.SetActive(false);
            worldMgr.PrefabBridgeWithRamp = bridgeWrapper;

            // 5. Build Player Dinosaur Controller with REAL Hunyuan 3D Dinosaurs (Rexy, Velo, Trike, Ptera) + Ankylo!
            var playerGo = new GameObject("DinoPlayer");
            var playerCtrl = playerGo.AddComponent<DinoPlayerController>();
            var visualPivot = new GameObject("VisualPivot").transform;
            visualPivot.SetParent(playerGo.transform, false);
            playerCtrl.VisualPivot = visualPivot;

            var rexyModel = SpawnPlayerModel("Assets/Art/Models/Rexy.fbx", visualPivot, "Model_Rexy", Vector3.one, new Vector3(0f, 180f, 0f), "Rexy", litShader);
            var veloModel = SpawnPlayerModel("Assets/Art/Models/Velo.fbx", visualPivot, "Model_Velo", Vector3.one, new Vector3(0f, 180f, 0f), "Velo", litShader);
            var trikeModel = SpawnPlayerModel("Assets/Art/Models/Trike.fbx", visualPivot, "Model_Trike", Vector3.one, new Vector3(0f, 180f, 0f), "Trike", litShader);
            var ankyloModel = SpawnPlayerModel("Assets/Art/Models/Ankylo.fbx", visualPivot, "Model_Ankylo", Vector3.one, new Vector3(0f, 90f, 0f), null, litShader);
            var pteraModel = SpawnPlayerModel("Assets/Art/Models/Ptera.fbx", visualPivot, "Model_Ptera", Vector3.one, new Vector3(0f, 180f, 0f), "Ptera", litShader);
            var texAnkylo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_ankylo_armor.png");
            if (ankyloModel != null && texAnkylo != null)
            {
                var matAnkylo = EnsureMaterial("Assets/Art/Materials/Mat_HY_Ankylo.mat", litShader, Color.white, texAnkylo, Vector2.one);
                matAnkylo.SetFloat("_Smoothness", 0.28f);
                foreach (var r in ankyloModel.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = matAnkylo;
            }
            veloModel.SetActive(false);
            trikeModel.SetActive(false);
            ankyloModel.SetActive(false);
            pteraModel.SetActive(false);
            playerCtrl.DinoModels = new[] { rexyModel, veloModel, trikeModel, ankyloModel, pteraModel };

            var texMagma = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_magma_skin.png");
            var texFossilSkin = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/tex_fossil_skin.png");
            var matSkinMagma = EnsureMaterial("Assets/Art/Materials/Mat_Skin_Magma.mat", litShader, Color.white, texMagma, Vector2.one);
            matSkinMagma.EnableKeyword("_EMISSION");
            matSkinMagma.SetColor("_EmissionColor", DinoPalette.FrenzyFlame * 0.55f);
            EditorUtility.SetDirty(matSkinMagma);
            var matSkinFossil = EnsureMaterial("Assets/Art/Materials/Mat_Skin_Fossil.mat", litShader, Color.white, texFossilSkin, Vector2.one);
            playerCtrl.SkinMagmaMaterial = matSkinMagma;
            playerCtrl.SkinFossilMaterial = matSkinFossil;

            // Translucent Shield Bubble
            var shieldGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shieldGo.name = "ShieldBubble";
            Object.DestroyImmediate(shieldGo.GetComponent<Collider>());
            shieldGo.transform.SetParent(visualPivot, false);
            shieldGo.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            shieldGo.transform.localScale = Vector3.one * 2.4f;
            var shieldMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Mat_ShieldBubble.mat");
            if (shieldMat != null) shieldGo.GetComponent<Renderer>().sharedMaterial = shieldMat;
            shieldGo.SetActive(false);
            playerCtrl.ShieldBubble = shieldGo;

            playerCtrl.DustParticles = CreateStyledParticles(playerGo, "FootDust", new Color(DinoPalette.DustWarm.r, DinoPalette.DustWarm.g, DinoPalette.DustWarm.b, 0.65f), 0.42f, 12f, 0.55f, softTex, false);
            playerCtrl.DustParticles.transform.localPosition = new Vector3(0f, 0.15f, -0.5f);

            playerCtrl.DashFlameParticles = CreateStyledParticles(playerGo, "DashFlames", DinoPalette.AccentOrange, 0.75f, 30f, 0.42f, softTex, true);
            playerCtrl.DashFlameParticles.transform.localPosition = new Vector3(0f, 0.85f, -0.5f);

            playerCtrl.BurstParticles = CreateStyledParticles(playerGo, "ImpactBurst", DinoPalette.AmberGold, 0.45f, 0f, 0.55f, softTex, true);
            playerCtrl.BurstParticles.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var burstMain = playerCtrl.BurstParticles.main;
            burstMain.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 8.5f);

            // 6. Generate Data-Driven ScriptableObjects in Assets/Data/ (CONCEPT.md Section 12!)
            var dinoProfiles = CreateDinoProfileAssets();
            var biomeConfigs = CreateBiomeConfigAssets(worldMgr.BiomeGroundTextures);
            var missions = CreateMissionAssets();

            // 7. Audio, UI & GameManager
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
            gm.CameraFollow = follow;
            gm.ImpulseSource = impulse;
            gm.CameraFollowTarget = followTarget;
            gm.DinoProfiles = dinoProfiles;
            gm.BiomeConfigs = biomeConfigs;
            gm.DailyMissions = missions;

            // 8. Studio Juice (Claude-Code-Game-Studios polish): Contact Shadow, Speed Trail & Dynamic URP Volume
            var shadowGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadowGo.name = "DinoContactShadow";
            Object.DestroyImmediate(shadowGo.GetComponent<Collider>());
            shadowGo.transform.position = new Vector3(0f, 0.03f, 0f);
            shadowGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(1.65f, 2.2f, 1f);
            var unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            var shadowMat = EnsureMaterial("Assets/Art/Materials/Mat_ContactShadow.mat", unlitShader != null ? unlitShader : litShader, new Color(0.04f, 0.05f, 0.07f, 0.56f), softTex, Vector2.one);
            shadowMat.SetFloat("_Surface", 1f);
            shadowMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            shadowMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            shadowMat.SetInt("_ZWrite", 0);
            shadowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            shadowMat.renderQueue = 2950;
            EditorUtility.SetDirty(shadowMat);
            var shadowRend = shadowGo.GetComponent<Renderer>();
            shadowRend.sharedMaterial = shadowMat;
            shadowRend.shadowCastingMode = ShadowCastingMode.Off;

            var trailGo = new GameObject("SpeedTrail");
            trailGo.transform.SetParent(playerGo.transform, false);
            trailGo.transform.localPosition = new Vector3(0f, 0.85f, -0.6f);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.28f;
            trail.startWidth = 0.65f;
            trail.endWidth = 0.05f;
            trail.emitting = false;
            var trailGrad = new Gradient();
            trailGrad.SetKeys(
                new[] { new GradientColorKey(DinoPalette.AmberBright, 0f), new GradientColorKey(DinoPalette.AccentOrange, 1f) },
                new[] { new GradientAlphaKey(0.82f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = trailGrad;
            var trailMat = EnsureMaterial("Assets/Art/Materials/Mat_SpeedTrail.mat", unlitShader != null ? unlitShader : litShader, Color.white, softTex, Vector2.one);
            trailMat.SetFloat("_Surface", 1f);
            trailMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            trailMat.SetInt("_DstBlend", (int)BlendMode.One);
            trailMat.SetInt("_ZWrite", 0);
            trailMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            trailMat.renderQueue = 3010;
            EditorUtility.SetDirty(trailMat);
            trail.sharedMaterial = trailMat;

            var juice = gmGo.AddComponent<DinoStudioJuice>();
            juice.GameManager = gm;
            juice.Player = playerCtrl;
            juice.GlobalVolume = vol;
            juice.ContactShadow = shadowGo.transform;
            juice.ContactShadowRenderer = shadowRend;
            juice.SpeedTrail = trail;

            string scenePath = "Assets/Scenes/DinoDashMain.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();

            return $"SUBWAY_3LANE_SCENE_OK: {scenePath} (12 Real Hunyuan 3D Models + ScriptableObjects + Grounded Bridge Ramp)";
        }

        private static DinoProfileSO[] CreateDinoProfileAssets()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
            var list = new DinoProfileSO[DinoPalette.Dinos.Length];
            for (int i = 0; i < DinoPalette.Dinos.Length; i++)
            {
                var d = DinoPalette.Dinos[i];
                string p = $"Assets/Data/DinoProfile_{d.Name}.asset";
                var so = AssetDatabase.LoadAssetAtPath<DinoProfileSO>(p);
                if (so == null) { so = ScriptableObject.CreateInstance<DinoProfileSO>(); AssetDatabase.CreateAsset(so, p); }
                so.Id = d.Id; so.DisplayName = d.Name; so.RoleLabel = d.Role; so.PassiveDescription = d.Perk;
                so.ThemeColor = d.PrimaryColor; so.UnlockAmberCost = DinoSaveSystem.DinoAmberCosts[i];
                so.UnlockDnaCost = DinoSaveSystem.DinoDnaCosts[i]; so.SpeedMultiplier = d.SpeedMult;
                so.JumpMultiplier = d.JumpMult; so.FuryGainMultiplier = d.FuryGainMult; so.DashDuration = d.DashDuration;
                so.SmashBonus = d.SmashBonus; so.StartsWithShield = d.StartsWithShield;
                so.RegenShieldOnBiome = d.RegenShieldOnBiome; so.HasSeismicSlam = d.HasSeismicSlam; so.CanGlide = d.CanGlide;
                EditorUtility.SetDirty(so);
                list[i] = so;
            }
            return list;
        }

        private static BiomeConfigSO[] CreateBiomeConfigAssets(Texture2D[] textures)
        {
            var list = new BiomeConfigSO[DinoPalette.Biomes.Length];
            for (int i = 0; i < DinoPalette.Biomes.Length; i++)
            {
                var b = DinoPalette.Biomes[i];
                string p = $"Assets/Data/Biome_{i}.asset";
                var so = AssetDatabase.LoadAssetAtPath<BiomeConfigSO>(p);
                if (so == null) { so = ScriptableObject.CreateInstance<BiomeConfigSO>(); AssetDatabase.CreateAsset(so, p); }
                so.BiomeName = b.Name; so.SkyTint = b.SkyTint; so.HorizonColor = b.GroundHorizonColor;
                so.FogColor = b.FogColor; so.FogDensity = b.FogDensity; so.SunColor = b.SunColor;
                so.SunIntensity = b.SunIntensity;
                if (textures != null && i < textures.Length) so.TrackTexture = textures[i];
                EditorUtility.SetDirty(so);
                list[i] = so;
            }
            return list;
        }

        private static MissionSO[] CreateMissionAssets()
        {
            string[] titles = { "Corra 500m", "Colete 40 Âmbares", "Esmague 5 Obstáculos" };
            int[] targets = { 500, 40, 5 };
            int[] rewards = { 120, 150, 180 };
            var list = new MissionSO[3];
            for (int i = 0; i < 3; i++)
            {
                string p = $"Assets/Data/Mission_{i}.asset";
                var so = AssetDatabase.LoadAssetAtPath<MissionSO>(p);
                if (so == null) { so = ScriptableObject.CreateInstance<MissionSO>(); AssetDatabase.CreateAsset(so, p); }
                so.MissionIndex = i; so.Title = titles[i]; so.TargetAmount = targets[i]; so.RewardAmber = rewards[i];
                EditorUtility.SetDirty(so);
                list[i] = so;
            }
            return list;
        }

        private static GameObject SpawnTemplate(string fbxPath, Transform parent, Vector3 scale, Vector3 euler, string hyTexKey, Shader litShader)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab == null) { Debug.LogError($"Missing model: {fbxPath}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            if (!string.IsNullOrEmpty(hyTexKey)) ApplyHunyuanPBR(go, hyTexKey, litShader);
            go.SetActive(false);
            return go;
        }

        private static GameObject SpawnPlayerModel(string fbxPath, Transform parent, string name, Vector3 scale, Vector3 euler, string hyTexKey, Shader litShader)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            if (!string.IsNullOrEmpty(hyTexKey)) ApplyHunyuanPBR(go, hyTexKey, litShader);
            return go;
        }

        private static void ApplyHunyuanPBR(GameObject go, string key, Shader litShader)
        {
            if (go == null || litShader == null) return;
            var tex0 = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/{key}_tex_0.png");
            if (tex0 == null) return;
            var mat = EnsureMaterial($"Assets/Art/Materials/Mat_HY_{key}.mat", litShader, Color.white, tex0, Vector2.one);
            mat.SetFloat("_Smoothness", key == "Prop_Amber" ? 0.72f : 0.26f);
            mat.SetFloat("_Metallic", 0.04f);
            mat.enableInstancing = true;

            // Wire tangent-space normal map (*_tex_2.png) for crisp directional relief on scales/bark/rock
            string nrmPath = $"Assets/Art/Textures/{key}_tex_2.png";
            var nrmImp = AssetImporter.GetAtPath(nrmPath) as TextureImporter;
            if (nrmImp != null && nrmImp.textureType != TextureImporterType.NormalMap)
            {
                nrmImp.textureType = TextureImporterType.NormalMap;
                nrmImp.SaveAndReimport();
            }
            var texNrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            if (texNrm != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", texNrm);
                mat.SetFloat("_BumpScale", 0.75f);
            }

            if (key == "Prop_Amber")
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", DinoPalette.AmberGold * 0.65f);
            }
            EditorUtility.SetDirty(mat);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
        }

        private static Material EnsureMaterial(string path, Shader shader, Color color, Texture2D tex, Vector2 tiling)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.enableInstancing = true;
            if (tex != null) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", tiling); }
            EditorUtility.SetDirty(mat);
            return mat;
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
            pMat.SetFloat("_Surface", 1f);
            pMat.SetFloat("_Blend", additive ? 2f : 0f);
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
