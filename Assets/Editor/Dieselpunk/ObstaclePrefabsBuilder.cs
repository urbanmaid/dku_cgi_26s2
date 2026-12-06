using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CityCourier.Editor
{
    /// <summary>
    /// Builds 11 environment-matched Victorian Gothic x Dieselpunk Obstacle Prefabs
    /// (Stone Walls, Spiked Fences, Briar Rose Bushes, Victorian Watchman Guard,
    /// Clockwork Automaton Guard, and Translucent Triangular Stealth Vision Cones)
    /// remapped 100% onto the town's existing 2K PBR MAT_DP_* material library,
    /// and renders 5 live URP verification showcase shots without modifying any game scene.
    /// </summary>
    public static class ObstaclePrefabsBuilder
    {
        private const string ObsModelDir = "Assets/Art/Dieselpunk/BlenderModels/Obstacles";
        private const string DpMatDir = "Assets/Art/Dieselpunk/Materials";
        private const string ObsMatDir = "Assets/Art/Dieselpunk/Materials/Obstacles";
        private const string ObsPrefDir = "Assets/Prefabs/Dieselpunk/Obstacles";
        private const string PreviewDir = "Assets/Art/Dieselpunk/Previews/Obstacles";
        private const string SkyMatPath = "Assets/Art/WitchCourier/Materials/MAT_Sky_AcropolisTwilight.mat";
        private const string VolProfilePath = "Assets/Settings/WitchAcropolisVolumeProfile.asset";
        private const string WitchPrefabPath = "Assets/Prefabs/WitchCourier/PF_WitchCourier_Player.prefab";

        [MenuItem("Tools/Dieselpunk/Build Obstacle Prefabs & URP Previews")]
        public static void BuildObstaclePrefabsAndPreviews()
        {
            EnsureFolder(ObsMatDir);
            EnsureFolder(ObsPrefDir);
            EnsureFolder(PreviewDir);

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 1. Load all 16 original 2K PBR Dieselpunk environment materials + create 5 cohesive obstacle materials
            var matMap = LoadAllTownAndObstacleMaterials();

            // 2. Configure & remap all 10 Obstacle FBX importers
            string[] modelNames =
            {
                "SM_DP_Obs_StoneWall_6m",
                "SM_DP_Obs_StoneWall_CornerPillar",
                "SM_DP_Obs_StoneWall_DamagedGap_6m",
                "SM_DP_Obs_SpikedFence_6m",
                "SM_DP_Obs_BarbedBarricade_4m",
                "SM_DP_Obs_RoseThornBush_Cluster",
                "SM_DP_Obs_RoseThornHedge_4m",
                "CH_DP_Obs_TownGuard_Watchman",
                "CH_DP_Obs_ClockworkGuard_Automaton",
                "SM_DP_Obs_StealthVisionCone",
            };

            var loadedModels = new Dictionary<string, GameObject>();
            foreach (var name in modelNames)
            {
                string fbxPath = $"{ObsModelDir}/{name}.fbx";
                var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (imp != null)
                {
                    imp.animationType = ModelImporterAnimationType.None;
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    imp.meshCompression = name.Contains("VisionCone")
                        ? ModelImporterMeshCompression.Off
                        : ModelImporterMeshCompression.Low;
                    foreach (var kv in matMap)
                    {
                        if (kv.Value != null)
                            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                    }
                    imp.SaveAndReimport();
                }

                var modelGo = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (modelGo != null)
                    loadedModels[name] = modelGo;
                else
                    Debug.LogError($"[ObstaclePrefabsBuilder] Missing FBX at {fbxPath}");
            }

            // 3. Build 11 ready-to-drop-in Unity Prefabs (pure visual + collider assets, zero gameplay script coupling!)
            var prefabs = new Dictionary<string, GameObject>();

            // Standalone Triangular Translucent Vision Cones (Patrol Amber & Alert Crimson presets)
            prefabs["PF_DP_Obs_StealthVisionCone_Patrol"] = CreateVisionConePrefab(
                loadedModels["SM_DP_Obs_StealthVisionCone"],
                "PF_DP_Obs_StealthVisionCone_Patrol",
                matMap["MAT_DP_Obs_VisionCone_Patrol"]);

            prefabs["PF_DP_Obs_StealthVisionCone_Alert"] = CreateVisionConePrefab(
                loadedModels["SM_DP_Obs_StealthVisionCone"],
                "PF_DP_Obs_StealthVisionCone_Alert",
                matMap["MAT_DP_Obs_VisionCone_Alert"]);

            // Stone Walls (3 modular variants)
            prefabs["PF_DP_Obs_StoneWall_6m"] = CreateStaticObstaclePrefab(
                loadedModels["SM_DP_Obs_StoneWall_6m"], "PF_DP_Obs_StoneWall_6m",
                colliderType: "box");

            prefabs["PF_DP_Obs_StoneWall_CornerPillar"] = CreateStaticObstaclePrefab(
                loadedModels["SM_DP_Obs_StoneWall_CornerPillar"], "PF_DP_Obs_StoneWall_CornerPillar",
                colliderType: "box",
                lightLocalPos: new Vector3(0f, 3.72f, 0f), lightColorHex: "#FFBE62", lightIntensity: 5.5f, lightRange: 13f);

            prefabs["PF_DP_Obs_StoneWall_DamagedGap_6m"] = CreateStaticObstaclePrefab(
                loadedModels["SM_DP_Obs_StoneWall_DamagedGap_6m"], "PF_DP_Obs_StoneWall_DamagedGap_6m",
                colliderType: "box");

            // Spiked Fences & Street Barricade (2 variants)
            prefabs["PF_DP_Obs_SpikedFence_6m"] = CreateStaticObstaclePrefab(
                loadedModels["SM_DP_Obs_SpikedFence_6m"], "PF_DP_Obs_SpikedFence_6m",
                colliderType: "box");

            prefabs["PF_DP_Obs_BarbedBarricade_4m"] = CreateStaticObstaclePrefab(
                loadedModels["SM_DP_Obs_BarbedBarricade_4m"], "PF_DP_Obs_BarbedBarricade_4m",
                colliderType: "box",
                lightLocalPos: new Vector3(1.88f, 1.22f, 0.34f), lightColorHex: "#FFB44C", lightIntensity: 4.2f, lightRange: 9.5f);

            // Enchanted Gothic Briar Rose Bushes (2 variants)
            prefabs["PF_DP_Obs_RoseThornBush_Cluster"] = CreateStaticObstaclePrefab(
                loadedModels["SM_DP_Obs_RoseThornBush_Cluster"], "PF_DP_Obs_RoseThornBush_Cluster",
                colliderType: "capsule", capsuleRadius: 1.35f, capsuleHeight: 1.75f);

            prefabs["PF_DP_Obs_RoseThornHedge_4m"] = CreateStaticObstaclePrefab(
                loadedModels["SM_DP_Obs_RoseThornHedge_4m"], "PF_DP_Obs_RoseThornHedge_4m",
                colliderType: "box");

            // Guards with Built-in Forward Triangular Stealth Vision Cones!
            prefabs["PF_DP_Obs_TownGuard_Watchman"] = CreateGuardWithVisionConePrefab(
                loadedModels["CH_DP_Obs_TownGuard_Watchman"],
                prefabs["PF_DP_Obs_StealthVisionCone_Patrol"],
                "PF_DP_Obs_TownGuard_Watchman",
                capsuleRadius: 0.38f, capsuleHeight: 1.92f,
                lanternLocalPos: new Vector3(0.28f, 0.96f, 0.42f), lanternIntensity: 4.8f, lanternRange: 11f);

            prefabs["PF_DP_Obs_ClockworkGuard_Automaton"] = CreateGuardWithVisionConePrefab(
                loadedModels["CH_DP_Obs_ClockworkGuard_Automaton"],
                prefabs["PF_DP_Obs_StealthVisionCone_Patrol"],
                "PF_DP_Obs_ClockworkGuard_Automaton",
                capsuleRadius: 0.44f, capsuleHeight: 2.08f,
                lanternLocalPos: new Vector3(0.0f, 1.83f, 0.35f), lanternIntensity: 5.2f, lanternRange: 12f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ObstaclePrefabsBuilder] Created {prefabs.Count} unified Dieselpunk Obstacle Prefabs in {ObsPrefDir}!");

            // 4. Render 5 URP Verification Showcase Previews inside a temporary scene (NEVER overwrites game scenes!)
            RenderObstacleShowcaseURP(prefabs, matMap);
        }

        private static Dictionary<string, Material> LoadAllTownAndObstacleMaterials()
        {
            var map = new Dictionary<string, Material>();
            string[] existingNames =
            {
                "MAT_DP_AntiqueBrass", "MAT_DP_ArcaneGlow", "MAT_DP_AutumnFoliage", "MAT_DP_CharcoalIron",
                "MAT_DP_Coal", "MAT_DP_Cobblestone", "MAT_DP_DarkGlass", "MAT_DP_DarkTimber",
                "MAT_DP_DeepBurgundy", "MAT_DP_DirtyBeigeStone", "MAT_DP_GunmetalSlate", "MAT_DP_PineFoliage",
                "MAT_DP_RustBrown", "MAT_DP_RustedSteel", "MAT_DP_SlateRoof", "MAT_DP_WarmGaslight"
            };
            foreach (var n in existingNames)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/{n}.mat");
                if (m != null) map[n] = m;
            }

            var linaShader = Shader.Find("Lina/StylizedSoftLit_URP") ?? Shader.Find("Universal Render Pipeline/Lit");
            var coneShader = Shader.Find("WitchCourier/GuardVisionCone_URP") ?? Shader.Find("Universal Render Pipeline/Unlit");

            map["MAT_DP_Obs_CrimsonRose"] = CreateOrUpdateLinaMat(
                linaShader, "MAT_DP_Obs_CrimsonRose",
                baseHex: "#A81E38", shadeHex: "#4E0B1A", rimHex: "#FFB878",
                specStrength: 0.24f, rimStrength: 0.30f);

            map["MAT_DP_Obs_BriarThorn"] = CreateOrUpdateLinaMat(
                linaShader, "MAT_DP_Obs_BriarThorn",
                baseHex: "#2E1F18", shadeHex: "#150E0B", rimHex: "#9E7852",
                specStrength: 0.14f, rimStrength: 0.22f);

            map["MAT_DP_Obs_GuardNavy"] = CreateOrUpdateLinaMat(
                linaShader, "MAT_DP_Obs_GuardNavy",
                baseHex: "#222C3E", shadeHex: "#101520", rimHex: "#D4A86A",
                specStrength: 0.22f, rimStrength: 0.28f);

            // Translucent Triangular Stealth Vision Cone Materials (Patrol Amber & Alert Crimson)
            map["MAT_DP_Obs_VisionCone_Patrol"] = CreateOrUpdateVisionConeMat(
                coneShader, "MAT_DP_Obs_VisionCone_Patrol",
                baseColor: new Color(1.00f, 0.72f, 0.18f, 1f),
                borderColor: new Color(1.00f, 0.93f, 0.56f, 1f),
                fillOpacity: 0.27f, borderOpacity: 0.90f, rimOpacity: 0.44f, pulseSpeed: 0.52f);

            map["MAT_DP_Obs_VisionCone_Alert"] = CreateOrUpdateVisionConeMat(
                coneShader, "MAT_DP_Obs_VisionCone_Alert",
                baseColor: new Color(1.00f, 0.16f, 0.22f, 1f),
                borderColor: new Color(1.00f, 0.54f, 0.58f, 1f),
                fillOpacity: 0.34f, borderOpacity: 0.95f, rimOpacity: 0.52f, pulseSpeed: 1.05f);

            AssetDatabase.SaveAssets();
            return map;
        }

        private static Material CreateOrUpdateLinaMat(Shader shader, string name, string baseHex, string shadeHex,
            string rimHex, float specStrength, float rimStrength)
        {
            string p = $"{ObsMatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
            else m.shader = shader;

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", ParseHex(baseHex));
            if (m.HasProperty("_ShadeColor")) m.SetColor("_ShadeColor", ParseHex(shadeHex));
            if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", ParseHex(rimHex));
            if (m.HasProperty("_Ambient")) m.SetFloat("_Ambient", 0.44f);
            if (m.HasProperty("_LightWrap")) m.SetFloat("_LightWrap", 0.38f);
            if (m.HasProperty("_ShadowSoftness")) m.SetFloat("_ShadowSoftness", 0.55f);
            if (m.HasProperty("_ShadowStrength")) m.SetFloat("_ShadowStrength", 0.60f);
            if (m.HasProperty("_SpecPower")) m.SetFloat("_SpecPower", 28f);
            if (m.HasProperty("_SpecStrength")) m.SetFloat("_SpecStrength", specStrength);
            if (m.HasProperty("_RimPower")) m.SetFloat("_RimPower", 3.2f);
            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", rimStrength);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateVisionConeMat(Shader shader, string name,
            Color baseColor, Color borderColor, float fillOpacity, float borderOpacity, float rimOpacity, float pulseSpeed)
        {
            string p = $"{ObsMatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
            else m.shader = shader;

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
            if (m.HasProperty("_BorderColor")) m.SetColor("_BorderColor", borderColor);
            if (m.HasProperty("_FillOpacity")) m.SetFloat("_FillOpacity", fillOpacity);
            if (m.HasProperty("_BorderOpacity")) m.SetFloat("_BorderOpacity", borderOpacity);
            if (m.HasProperty("_RimOpacity")) m.SetFloat("_RimOpacity", rimOpacity);
            if (m.HasProperty("_BorderWidth")) m.SetFloat("_BorderWidth", 0.032f);
            if (m.HasProperty("_PulseSpeed")) m.SetFloat("_PulseSpeed", pulseSpeed);
            if (m.HasProperty("_PulseStrength")) m.SetFloat("_PulseStrength", 0.40f);
            if (m.HasProperty("_StripeDensity")) m.SetFloat("_StripeDensity", 16.0f);
            m.renderQueue = 3015;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject CreateVisionConePrefab(GameObject modelAsset, string prefabName, Material coneMat)
        {
            var root = new GameObject(prefabName);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            visual.name = "VisionConeMesh";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;

            foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = coneMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            // Optional trigger MeshCollider ready for teammate stealth logic (non-blocking!)
            var mf = visual.GetComponentInChildren<MeshFilter>(true);
            if (mf != null && mf.sharedMesh != null)
            {
                var mc = visual.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = true;
                mc.isTrigger = true;
            }

            string path = $"{ObsPrefDir}/{prefabName}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateStaticObstaclePrefab(GameObject modelAsset, string prefabName,
            string colliderType = "box", float capsuleRadius = 0.8f, float capsuleHeight = 1.6f,
            Vector3? lightLocalPos = null, string lightColorHex = "#FFB85C", float lightIntensity = 4.5f, float lightRange = 10f)
        {
            var root = new GameObject(prefabName);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            visual.name = "Model";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;

            if (colliderType == "capsule")
            {
                var cap = root.AddComponent<CapsuleCollider>();
                cap.radius = capsuleRadius;
                cap.height = capsuleHeight;
                cap.center = new Vector3(0f, capsuleHeight * 0.5f, 0f);
            }
            else if (colliderType == "box")
            {
                var rends = visual.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    var bc = root.AddComponent<BoxCollider>();
                    bc.center = root.transform.InverseTransformPoint(b.center);
                    bc.size = b.size;
                }
            }

            if (lightLocalPos.HasValue)
                AddPointLight(root.transform, "LanternGlowLight", lightLocalPos.Value, ParseHex(lightColorHex), lightIntensity, lightRange);

            string path = $"{ObsPrefDir}/{prefabName}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateGuardWithVisionConePrefab(GameObject guardModel, GameObject visionConePrefab,
            string prefabName, float capsuleRadius, float capsuleHeight,
            Vector3 lanternLocalPos, float lanternIntensity, float lanternRange)
        {
            var root = new GameObject(prefabName);

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(guardModel);
            visual.name = "GuardVisual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;

            var cap = root.AddComponent<CapsuleCollider>();
            cap.radius = capsuleRadius;
            cap.height = capsuleHeight;
            cap.center = new Vector3(0f, capsuleHeight * 0.5f, 0f);

            AddPointLight(root.transform, "GuardLanternLight", lanternLocalPos, ParseHex("#FFC268"), lanternIntensity, lanternRange);

            if (visionConePrefab != null)
            {
                var cone = (GameObject)PrefabUtility.InstantiatePrefab(visionConePrefab);
                cone.name = "StealthVisionCone_Triangle";
                cone.transform.SetParent(root.transform, false);
                cone.transform.localPosition = Vector3.zero;
                cone.transform.localRotation = Quaternion.identity;
            }

            string path = $"{ObsPrefDir}/{prefabName}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void RenderObstacleShowcaseURP(Dictionary<string, GameObject> prefabs, Dictionary<string, Material> mats)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Match exact Acropolis Twilight Sky, Lighting & Post-Processing so materials look 100% authentic!
            var skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
            if (skyMat != null) RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ParseHex("#546B9E");
            RenderSettings.ambientEquatorColor = ParseHex("#6E5466");
            RenderSettings.ambientGroundColor = ParseHex("#26222E");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ParseHex("#24283D");
            RenderSettings.fogDensity = 0.0045f;

            var sunGo = new GameObject("TwilightKeySun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = ParseHex("#FFD9A6");
            sun.intensity = 1.65f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
            sunGo.transform.rotation = Quaternion.Euler(34f, -35f, 0f);

            var rimGo = new GameObject("MoonlightRim");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = ParseHex("#7DA4F5");
            rim.intensity = 0.55f;
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(46f, 145f, 0f);

            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolProfilePath);
            if (volProfile != null)
            {
                var vg = new GameObject("PostProcess");
                var vol = vg.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = volProfile;
            }

            // Cobblestone Town Courtyard Floor (real 2K PBR MAT_DP_Cobblestone + surrounding Victorian buildings backdrop!)
            var root = new GameObject("ShowcaseStage").transform;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "CobbleCourtyard";
            floor.transform.SetParent(root, false);
            floor.transform.position = new Vector3(0f, -0.05f, 0f);
            floor.transform.localScale = new Vector3(44f, 0.10f, 44f);
            var cobMat = new Material(mats["MAT_DP_Cobblestone"]);
            cobMat.SetTextureScale("_BaseMap", new Vector2(11f, 11f));
            cobMat.SetTextureScale("_BumpMap", new Vector2(11f, 11f));
            floor.GetComponent<Renderer>().sharedMaterial = cobMat;

            // Backdrop Victorian Gothic Town Buildings for authentic in-world silhouette & color comparison!
            PlaceBackdrop("Assets/Prefabs/Dieselpunk/Buildings/PF_DP_House_CornerTurret_C.prefab", root, new Vector3(-12f, 0f, 13f), 175f);
            PlaceBackdrop("Assets/Prefabs/Dieselpunk/Buildings/PF_DP_House_Mansard_Shop_A.prefab", root, new Vector3(0f, 0f, 14f), 180f);
            PlaceBackdrop("Assets/Prefabs/Dieselpunk/Buildings/PF_DP_House_GothicGable_B.prefab", root, new Vector3(11.5f, 0f, 13.5f), 185f);
            PlaceBackdrop("Assets/Prefabs/Dieselpunk/Props/PF_DP_VictorianLamp_Double.prefab", root, new Vector3(-11f, 0f, 6.2f), 0f);
            PlaceBackdrop("Assets/Prefabs/Dieselpunk/Props/PF_DP_VictorianLamp_Double.prefab", root, new Vector3(11f, 0f, 6.2f), 0f);

            // Back Row: Modular Walls & Spiked Fence (connected seamlessly!)
            InstantiatePrefab(prefabs["PF_DP_Obs_StoneWall_6m"], root, new Vector3(-7.4f, 0f, 5.2f), 0f);
            InstantiatePrefab(prefabs["PF_DP_Obs_StoneWall_CornerPillar"], root, new Vector3(-3.9f, 0f, 5.2f), 0f);
            InstantiatePrefab(prefabs["PF_DP_Obs_StoneWall_DamagedGap_6m"], root, new Vector3(-0.4f, 0f, 5.2f), 0f);
            InstantiatePrefab(prefabs["PF_DP_Obs_SpikedFence_6m"], root, new Vector3(6.2f, 0f, 5.2f), 0f);

            // Middle Row: Street Barricade + Briar Rose Thorn Cluster + Briar Rose Thorn Hedge
            InstantiatePrefab(prefabs["PF_DP_Obs_BarbedBarricade_4m"], root, new Vector3(-6.2f, 0f, 0.2f), 180f);
            InstantiatePrefab(prefabs["PF_DP_Obs_RoseThornBush_Cluster"], root, new Vector3(-1.3f, 0f, 0.0f), 0f);
            InstantiatePrefab(prefabs["PF_DP_Obs_RoseThornHedge_4m"], root, new Vector3(3.8f, 0f, 0.2f), 180f);

            // Front Row: BOTH Guards casting Crisp Triangular Translucent Vision Cones!
            // Guard 1 (Left): Victorian Town Watchman with Amber Patrol Vision Cone facing toward camera-right!
            InstantiatePrefab(prefabs["PF_DP_Obs_TownGuard_Watchman"], root, new Vector3(-4.2f, 0f, -4.6f), 158f);

            // Guard 2 (Right): Clockwork Automaton Guard with Alert Crimson Vision Cone (demonstrating both shader presets!)
            var autoGuard = InstantiatePrefab(prefabs["PF_DP_Obs_ClockworkGuard_Automaton"], root, new Vector3(3.6f, 0f, -4.6f), 202f);
            if (autoGuard != null)
            {
                var alertConeMat = mats["MAT_DP_Obs_VisionCone_Alert"];
                var coneTr = autoGuard.transform.Find("StealthVisionCone_Triangle");
                if (coneTr != null)
                    foreach (var r in coneTr.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterial = alertConeMat;
            }

            // Place Victoria (Heroine) sneaking right near the edge of the Watchman's vision cone for exact scale comparison!
            var witchPf = AssetDatabase.LoadAssetAtPath<GameObject>(WitchPrefabPath);
            if (witchPf != null)
            {
                var witch = (GameObject)PrefabUtility.InstantiatePrefab(witchPf);
                witch.transform.SetParent(root, false);
                witch.transform.position = new Vector3(-0.35f, 0f, -7.2f);
                witch.transform.rotation = Quaternion.Euler(0f, -22f, 0f);
                var anim = witch.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    var clip = LoadClipByName("Assets/Art/WitchCourier/Models/AN_WitchCustomActions.fbx", "Witch_RelaxedIdle_Loop");
                    if (clip != null) clip.SampleAnimation(anim.gameObject, 0.25f);
                }
            }

            // Setup URP Camera
            var camGo = new GameObject("ShowcaseCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            string outDir = Path.Combine(Directory.GetCurrentDirectory(), PreviewDir);
            Directory.CreateDirectory(outDir);

            // Warmup render pass so Unity batchmode finishes compiling all URP shaders before Shot 1!
            cam.fieldOfView = 52f;
            RenderShot(cam, new Vector3(0.0f, 5.2f, -16.8f), new Vector3(0.0f, 1.5f, 0.0f), null);

            // Shot 1: Complete Obstacle Lineup + Victoria in authentic Acropolis Twilight!
            cam.fieldOfView = 52f;
            RenderShot(cam, new Vector3(0.0f, 5.2f, -16.8f), new Vector3(0.0f, 1.5f, 0.0f), Path.Combine(outDir, "obs_urp_01_all_lineup_with_witch.png"));

            // Shot 2: Stone Walls, Corner Lantern Pillar, Gothic Grille Wall, Spiked Fence & Barbed Barricade
            cam.fieldOfView = 48f;
            RenderShot(cam, new Vector3(-1.5f, 3.0f, -4.2f), new Vector3(-1.2f, 1.6f, 5.2f), Path.Combine(outDir, "obs_urp_02_walls_fences_barricade.png"));

            // Shot 3: Enchanted Briar Rose Bush Cluster & Briar Rose Thorn Hedge Close-Up!
            cam.fieldOfView = 44f;
            RenderShot(cam, new Vector3(1.1f, 1.85f, -4.4f), new Vector3(1.2f, 0.95f, 0.2f), Path.Combine(outDir, "obs_urp_03_rose_briars_closeup.png"));

            // Shot 4: Victorian Watchman & Clockwork Automaton Guards + Translucent Triangular Stealth Vision Cones + Victoria!
            cam.fieldOfView = 48f;
            RenderShot(cam, new Vector3(-0.2f, 2.55f, -12.8f), new Vector3(-0.2f, 1.05f, -5.2f), Path.Combine(outDir, "obs_urp_04_guards_stealth_cones.png"));

            // Shot 5: High Stealth-Action Top-3/4 View showing crisp triangular vision cones over cobblestones!
            cam.fieldOfView = 52f;
            RenderShot(cam, new Vector3(-0.2f, 10.6f, -14.8f), new Vector3(-0.2f, 0.4f, -6.4f), Path.Combine(outDir, "obs_urp_05_guards_overhead_stealth.png"));

            Object.DestroyImmediate(cobMat);
            Debug.Log($"[ObstaclePrefabsBuilder] Saved 5 URP obstacle preview renders to {outDir}");
            AssetDatabase.Refresh();
        }

        private static AnimationClip LoadClipByName(string fbxPath, string targetName)
        {
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                if (obj is AnimationClip ac && ac.name.Contains(targetName))
                    return ac;
            return null;
        }

        private static GameObject InstantiatePrefab(GameObject pf, Transform parent, Vector3 pos, float yaw)
        {
            if (pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        private static void PlaceBackdrop(string assetPath, Transform parent, Vector3 pos, float yaw)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (pf != null) InstantiatePrefab(pf, parent, pos, yaw);
        }

        private static void RenderShot(Camera cam, Vector3 pos, Vector3 lookAt, string pngPath)
        {
            const int W = 1600, H = 900;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();

            if (!string.IsNullOrEmpty(pngPath))
            {
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                RenderTexture.active = prev;
                Object.DestroyImmediate(tex);
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
        }

        private static void AddPointLight(Transform parent, string name, Vector3 localPos, Color col, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static Color ParseHex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
