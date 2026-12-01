using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CityCourier.Editor
{
    public static class DieselpunkAssetSetup
    {
        private const string BaseDir = "Assets/Art/Dieselpunk";
        private const string BlenderModelsDir = "Assets/Art/Dieselpunk/BlenderModels";
        private const string PolyHavenTexDir = "Assets/Art/Dieselpunk/CC0_PolyHaven/Textures";
        private const string MaterialsDir = "Assets/Art/Dieselpunk/Materials";
        private const string PrefabsDir = "Assets/Prefabs/Dieselpunk";

        [MenuItem("Tools/City Courier/Setup Dieselpunk Village Materials & Prefabs")]
        public static void SetupAll()
        {
            EnsureFolder("Assets/Art");
            EnsureFolder(BaseDir);
            EnsureFolder(MaterialsDir);
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabsDir);

            AssetDatabase.Refresh();

            var stylizedShader = Shader.Find("LinaStyle/StylizedSoftLit_URP")
                                 ?? Shader.Find("Universal Render Pipeline/Lit")
                                 ?? Shader.Find("Standard");

            var urpLitShader = Shader.Find("Universal Render Pipeline/Lit") ?? stylizedShader;

            // Create cohesive Materials using the team's LinaStyle/StylizedSoftLit_URP shader
            // + exact Art Design Document 6-color palette (#25282A, #874B32, #454D52, #B08D57, #C0B49A, #642E32)
            // + Poly Haven 2K CC0 Diffuse & Normal Maps!
            var mats = new Dictionary<string, Material>
            {
                ["MAT_DP_CharcoalIron"] = CreateStyledMat(stylizedShader, "MAT_DP_CharcoalIron", "#25282A", "#15171C",
                    FindTex("rusty_metal_02", "_diff_"), FindTex("rusty_metal_02", "_nor_gl_"), 0.55f, 0.35f, Color.black, 0f, 1.2f),

                ["MAT_DP_SlateRoof"] = CreateStyledMat(stylizedShader, "MAT_DP_SlateRoof", "#2E353B", "#181C22",
                    FindTex("roof_slates_02", "_diff_"), FindTex("roof_slates_02", "_nor_gl_"), 0.45f, 0.25f, Color.black, 0f, 1.4f),

                ["MAT_DP_RustBrown"] = CreateStyledMat(stylizedShader, "MAT_DP_RustBrown", "#874B32", "#3E1E16",
                    FindTex("castle_brick_02_red", "_diff_"), FindTex("castle_brick_02_red", "_nor_gl_"), 0.25f, 0.20f, Color.black, 0f, 1.2f),

                ["MAT_DP_RustedSteel"] = CreateStyledMat(stylizedShader, "MAT_DP_RustedSteel", "#874B32", "#3B1E17",
                    FindTex("rusty_metal_04", "_diff_"), FindTex("rusty_metal_04", "_nor_gl_"), 0.48f, 0.30f, Color.black, 0f, 1.4f),

                ["MAT_DP_GunmetalSlate"] = CreateStyledMat(stylizedShader, "MAT_DP_GunmetalSlate", "#454D52", "#22272E",
                    FindTex("medieval_blocks_03", "_diff_"), FindTex("medieval_blocks_03", "_nor_gl_"), 0.35f, 0.25f, Color.black, 0f, 1.1f),

                ["MAT_DP_AntiqueBrass"] = CreateStyledMat(stylizedShader, "MAT_DP_AntiqueBrass", "#B08D57", "#563E21",
                    null, null, 0.85f, 0.55f, Color.black, 0f, 1.0f),

                ["MAT_DP_DirtyBeigeStone"] = CreateStyledMat(stylizedShader, "MAT_DP_DirtyBeigeStone", "#C0B49A", "#685C4E",
                    FindTex("rustic_stone_wall_02", "_diff_"), FindTex("rustic_stone_wall_02", "_nor_gl_"), 0.22f, 0.18f, Color.black, 0f, 1.0f),

                ["MAT_DP_DeepBurgundy"] = CreateStyledMat(stylizedShader, "MAT_DP_DeepBurgundy", "#642E32", "#2F1218",
                    FindTex("painted_plaster_wall", "_diff_"), FindTex("painted_plaster_wall", "_nor_gl_"), 0.40f, 0.32f, Color.black, 0f, 1.2f),

                ["MAT_DP_DarkTimber"] = CreateStyledMat(stylizedShader, "MAT_DP_DarkTimber", "#3A271E", "#1E130E",
                    FindTex("dark_wood", "_diff_"), FindTex("dark_wood", "_nor_gl_"), 0.25f, 0.18f, Color.black, 0f, 1.4f),

                ["MAT_DP_Cobblestone"] = CreateStyledMat(stylizedShader, "MAT_DP_Cobblestone", "#454D52", "#20242A",
                    FindTex("cobblestone_floor_01", "_diff_"), FindTex("cobblestone_floor_01", "_nor_gl_"), 0.42f, 0.22f, Color.black, 0f, 0.85f),

                ["MAT_DP_DarkGlass"] = CreateStyledMat(urpLitShader, "MAT_DP_DarkGlass", "#1B242B", "#0E1318",
                    null, null, 0.88f, 0.45f, Color.black, 0f, 1.0f),

                ["MAT_DP_WarmGaslight"] = CreateStyledMat(stylizedShader, "MAT_DP_WarmGaslight", "#FFE1A8", "#B08D57",
                    null, null, 0.35f, 0.45f, ParseHex("#FFB85C"), 3.2f, 1.0f),

                ["MAT_DP_ArcaneGlow"] = CreateStyledMat(stylizedShader, "MAT_DP_ArcaneGlow", "#B8F4FF", "#3A7C99",
                    null, null, 0.35f, 0.45f, ParseHex("#6CE0FF"), 2.8f, 1.0f),

                ["MAT_DP_AutumnFoliage"] = CreateStyledMat(stylizedShader, "MAT_DP_AutumnFoliage", "#7A392C", "#3A1816",
                    null, null, 0.18f, 0.25f, Color.black, 0f, 1.0f),

                ["MAT_DP_PineFoliage"] = CreateStyledMat(stylizedShader, "MAT_DP_PineFoliage", "#2A3D34", "#15211D",
                    null, null, 0.18f, 0.22f, Color.black, 0f, 1.0f),

                ["MAT_DP_Coal"] = CreateStyledMat(stylizedShader, "MAT_DP_Coal", "#151618", "#0A0B0D",
                    null, null, 0.12f, 0.10f, Color.black, 0f, 1.0f),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Remap FBX material slots & generate modular Prefabs for all 36 Blender Dieselpunk models!
            var fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { BlenderModelsDir });
            int prefabCount = 0;
            var prefabByName = new Dictionary<string, GameObject>();

            foreach (var guid in fbxGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                    continue;

                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer != null)
                {
                    importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    importer.materialLocation = ModelImporterMaterialLocation.External;
                    foreach (var kv in mats)
                    {
                        var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                        importer.AddRemap(id, kv.Value);
                    }
                    importer.SaveAndReimport();
                }

                var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (modelAsset == null) continue;

                var relDir = Path.GetDirectoryName(path)?.Replace('\\', '/').Replace(BlenderModelsDir, "").Trim('/');
                var targetPrefDir = string.IsNullOrEmpty(relDir) ? PrefabsDir : $"{PrefabsDir}/{relDir}";
                EnsureFolder(targetPrefDir);

                var baseName = Path.GetFileNameWithoutExtension(path);
                var prefName = baseName.StartsWith("SM_") ? "PF_" + baseName.Substring(3) : "PF_" + baseName;
                var prefPath = $"{targetPrefDir}/{prefName}.prefab";

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                instance.name = prefName;

                // Ensure every Renderer uses the mapped LinaStyle/StylizedSoftLit_URP material cleanly
                foreach (var rend in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var shared = rend.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < shared.Length; i++)
                    {
                        if (shared[i] != null && mats.TryGetValue(shared[i].name, out var mapped))
                        {
                            shared[i] = mapped;
                            changed = true;
                        }
                    }
                    if (changed) rend.sharedMaterials = shared;
                }

                // Add BoxCollider only to walkable civil/railway/vehicle obstacles so level designers can jump/run on them
                if (relDir == "Vehicles" || relDir == "Civil" || relDir == "Railway")
                {
                    if (instance.GetComponentInChildren<Collider>() == null)
                    {
                        foreach (var mf in instance.GetComponentsInChildren<MeshFilter>())
                        {
                            var mc = mf.gameObject.AddComponent<MeshCollider>();
                            mc.sharedMesh = mf.sharedMesh;
                        }
                    }
                }

                var saved = PrefabUtility.SaveAsPrefabAsset(instance, prefPath);
                Object.DestroyImmediate(instance);
                if (saved != null)
                {
                    prefabByName[prefName] = saved;
                    prefabCount++;
                }
            }

            // Build one ready-to-drop Demo Village Street Block Prefab so teammates can preview a cohesive village in 1 click!
            BuildDemoVillageBlockPrefab(prefabByName);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[DieselpunkAssetSetup] Configured {mats.Count} LinaStyle Dieselpunk Materials and {prefabCount} modular Prefabs (+ Demo Village Block)!");
        }

        private static void BuildDemoVillageBlockPrefab(Dictionary<string, GameObject> prefabs)
        {
            var root = new GameObject("PF_DP_DemoVillageStreetBlock");

            void Place(string name, Vector3 pos, float yawDeg)
            {
                if (!prefabs.TryGetValue(name, out var pf)) return;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = pos;
                go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            }

            // Main street along Unity +Z axis!
            for (int z = -12; z <= 36; z += 8)
            {
                Place("PF_DP_CobbleRoad_8m", new Vector3(0, 0, z), 0);
                Place("PF_DP_RailwayTrack_10m", new Vector3(0, 0.02f, z), 0);
            }
            Place("PF_DP_CobblePlaza_12m", new Vector3(-13.5f, 0, 4), 0);

            // Left & Right village rows
            Place("PF_DP_House_Mansard_Shop_A", new Vector3(-9.4f, 0, -7), 90);
            Place("PF_DP_House_CornerTurret_C", new Vector3(-10.2f, 0, 13.5f), 90);
            Place("PF_DP_House_GothicGable_B", new Vector3(-9.6f, 0, 22.8f), 90);
            Place("PF_DP_House_WitchWorkshop_E", new Vector3(-20.5f, 0, 4), 90);
            Place("PF_DP_ClockTower_Gothic", new Vector3(-18.5f, 0, 16.5f), 35);

            Place("PF_DP_House_GothicGable_B", new Vector3(9.6f, 0, -6.5f), -90);
            Place("PF_DP_House_Mansard_Shop_A", new Vector3(9.4f, 0, 2.2f), -90);
            Place("PF_DP_House_TallBrick_D", new Vector3(9.4f, 0, 9.8f), -90);
            Place("PF_DP_House_CornerTurret_C", new Vector3(10.4f, 0, 18.8f), -90);
            Place("PF_DP_BoilerFactory_Hall", new Vector3(14.5f, 0, 31), -90);

            // Viaduct + Galaxy Express 999 Train crossing overhead!
            for (int x = -16; x <= 16; x += 16)
            {
                Place("PF_DP_Viaduct_Arch_16m", new Vector3(x, 0, 24.5f), 90);
                Place("PF_DP_RailwayTrack_10m", new Vector3(x, 8.38f, 24.5f), 90);
            }
            Place("PF_DP_SteamLocomotive_999", new Vector3(6.5f, 8.92f, 24.5f), 90);
            Place("PF_DP_SteamTender", new Vector3(-3.1f, 8.92f, 24.5f), 90);
            Place("PF_DP_VintageCoach", new Vector3(-12.7f, 8.92f, 24.5f), 90);

            // Chibitic Tram + Arch Gate + Steam Pipe Gantry
            Place("PF_DP_OldTram_Chibitic", new Vector3(0, 0.54f, 6.0f), 180);
            Place("PF_DP_TownArchGate", new Vector3(0, 0, 16.5f), 0);
            Place("PF_DP_SteamPipe_OverheadArch", new Vector3(0, 0, -3.5f), 0);

            // Plaza Fountain, Streetlamps, Trees, Market Stall, Handcart, Postbox, Magic Broom!
            Place("PF_DP_PlazaFountain", new Vector3(-12.5f, 0, 4.0f), 0);
            Place("PF_DP_StreetTree_Autumn", new Vector3(-16.2f, 0, -0.5f), 0);
            Place("PF_DP_StreetTree_Pine", new Vector3(-16.0f, 0, 8.5f), 0);
            Place("PF_DP_StreetTree_Autumn", new Vector3(5.2f, 0, 13.0f), 0);
            foreach (var z in new[] { -8f, 1.5f, 11.5f, 20.5f })
            {
                Place("PF_DP_VictorianLamp_Double", new Vector3(-4.2f, 0.16f, z), 90);
                Place("PF_DP_VictorianLamp_Double", new Vector3(4.2f, 0.16f, z), 90);
            }
            Place("PF_DP_MarketStall_Awning", new Vector3(-7.6f, 0, 4.0f), 90);
            Place("PF_DP_ParkBench_Victorian", new Vector3(-12.5f, 0, -0.4f), 0);
            Place("PF_DP_WoodenHandcart", new Vector3(4.6f, 0.18f, -1.2f), -22);
            Place("PF_DP_PostBox_Victorian", new Vector3(4.5f, 0.18f, 5.2f), 90);
            Place("PF_DP_MagicBroom_Rack", new Vector3(-5.2f, 0.18f, -5.2f), -75);

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/PF_DP_DemoVillageStreetBlock.prefab");
            Object.DestroyImmediate(root);
        }

        private static Color ParseHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.gray;
        }

        private static Texture2D FindTex(string folderHint, string token)
        {
            var folder = $"{PolyHavenTexDir}/{folderHint}";
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (var g in guids)
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (p.ToLowerInvariant().Contains(token))
                {
                    if (token.Contains("nor"))
                    {
                        var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                        if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                        {
                            ti.textureType = TextureImporterType.NormalMap;
                            ti.SaveAndReimport();
                        }
                    }
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                }
            }
            return null;
        }

        private static Material CreateStyledMat(
            Shader shader, string name, string baseHex, string shadeHex,
            Texture2D diff, Texture2D normal, float specStrength, float rimStrength,
            Color emissionColor, float emissionStrength, float tiling)
        {
            var path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            var baseCol = ParseHex(baseHex);
            var shadeCol = ParseHex(shadeHex);

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
            if (mat.HasProperty("_ShadeColor")) mat.SetColor("_ShadeColor", shadeCol);
            if (mat.HasProperty("_ShadowStrength")) mat.SetFloat("_ShadowStrength", 0.62f);
            if (mat.HasProperty("_ShadowSoftness")) mat.SetFloat("_ShadowSoftness", 0.55f);
            if (mat.HasProperty("_LightWrap")) mat.SetFloat("_LightWrap", 0.38f);
            if (mat.HasProperty("_Ambient")) mat.SetFloat("_Ambient", 0.42f);
            if (mat.HasProperty("_SpecStrength")) mat.SetFloat("_SpecStrength", specStrength);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", ParseHex("#B08D57"));
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStrength);

            if (diff != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", diff);
                mat.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            }
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.85f);
            }
            if (emissionStrength > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);
                if (mat.HasProperty("_EmissionStrength")) mat.SetFloat("_EmissionStrength", emissionStrength);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folder))
            {
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, folder);
            }
        }
    }
}
