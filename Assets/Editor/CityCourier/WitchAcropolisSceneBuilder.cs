using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using WitchCourier;
using Object = UnityEngine.Object;

namespace CityCourier.Editor
{
    /// <summary>
    /// One-click AA Open-Town Scene Builder for "Witch Courier: Acropolis":
    /// 100% Unified 2K-PBR Victorian Gothic x Dieselpunk Hillside & Grand River Metropolis
    /// with 3 Elevation Tiers (Y=0m Riverfront -> Y=+4m Terraces -> Y=+8m Acropolis Hilltop),
    /// Walkable Grand Stone Staircases, Retaining Walls, Rolling Perimeter Hills,
    /// Glossy Normal-Mapped Twilight River Water with Gas-Lamp Reflections,
    /// VRoid Anime Heroine (Victoria Rubin CC0) with Clean Idle/Sprint/Dash-Lunge & Broom-Grip Hand IK!
    /// </summary>
    public static class WitchAcropolisSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/WitchCourier_Acropolis.unity";
        private const string WitchArtDir = "Assets/Art/WitchCourier";
        private const string WitchMatDir = "Assets/Art/WitchCourier/Materials";
        private const string WitchVroidTexDir = "Assets/Art/WitchCourier/Textures/VRoid";
        private const string WitchPrefDir = "Assets/Prefabs/WitchCourier";
        private const string DpPrefDir = "Assets/Prefabs/Dieselpunk";
        private const string DpMatDir = "Assets/Art/Dieselpunk/Materials";
        private const string DpExpModelDir = "Assets/Art/Dieselpunk/Models/Expansion";
        private const string PolyHavenDir = "Assets/Art/Dieselpunk/CC0_PolyHaven/Models";
        private const string AudioDir = "Assets/Audio/WitchCourier";
        private const string VolumeProfilePath = "Assets/Settings/WitchAcropolisVolumeProfile.asset";
        private const string AnimatorControllerPath = "Assets/Art/WitchCourier/AC_WitchCourier_Humanoid.controller";

        [Serializable]
        private class VroidMatEntry
        {
            public string name;
            public string alphaMode;
            public float alphaCutoff;
            public bool doubleSided;
            public float[] baseColorFactor;
            public string textureFile;
            public float[] vrmColor;
            public float[] vrmShadeColor;
            public float vrmOutlineWidth;
            public int vrmRenderQueue;
            public float vrmBlendMode;
        }

        [Serializable]
        private class VroidMatManifestWrapper
        {
            public VroidMatEntry[] items;
        }

        [MenuItem("Tools/Witch Courier/Build Acropolis Open-Town Scene")]
        public static void BuildAcropolisScene()
        {
            EnsureFolder("Assets/Art/WitchCourier");
            EnsureFolder(WitchMatDir);
            EnsureFolder("Assets/Prefabs/WitchCourier");
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Settings");

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 1. Setup VRoid Hero Materials, Humanoid Rig, Baroque Broom & CLEAN Split Animations (Locomotion + Custom Actions)!
            var witchMaterials = CreateWitchHeroAndPropMaterials();
            var witchModelPrefab = ConfigureVRoidHeroModel(witchMaterials);
            var broomModelPrefab = ConfigureMagicBroomModel(witchMaterials);
            var animClips = ConfigureSplitHumanoidClips();
            var animatorController = BuildWitchHumanoidAnimatorController(animClips);

            // 2. Load 100% Original 2K PBR Dieselpunk Material Library & Remap Unified Bridges/Riverboat!
            var dpMats = LoadOriginalDieselpunkMaterials();
            var expModels = ConfigureUnifiedBridgeAndBoatModels(dpMats);

            // 3. Setup Twilight Skybox, AAA Normal-Mapped River Water, Sloped Hillside Terrain & Post-Processing!
            var skyboxMat = CreateTwilightSkyboxMaterial();
            var riverWaterMat = CreateNormalMappedRiverWaterMaterial();
            var terrainMat = CreateHillsideTerrainMaterial(dpMats);
            var windMat = CreateArcaneWindMaterial();
            var beaconMat = CreateBeaconGlowMaterial();
            var volumeProfile = CreateOrUpdateVolumeProfile();

            if (dpMats.TryGetValue("MAT_DP_WarmGaslight", out var warmMat) && warmMat != null)
            {
                if (warmMat.HasProperty("_BaseColor")) warmMat.SetColor("_BaseColor", ParseHex("#FFA838"));
                if (warmMat.HasProperty("_EmissionColor")) warmMat.SetColor("_EmissionColor", ParseHex("#FF8A18"));
                if (warmMat.HasProperty("_EmissionStrength")) warmMat.SetFloat("_EmissionStrength", 2.35f);
                EditorUtility.SetDirty(warmMat);
            }

            // 4. Create Brand New Unified Hillside & Grand River Metropolis Scene!
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ParseHex("#4A6092");
            RenderSettings.ambientEquatorColor = ParseHex("#664E60");
            RenderSettings.ambientGroundColor = ParseHex("#24202A");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ParseHex("#24283D");
            RenderSettings.fogDensity = 0.0026f;

            var sunGo = new GameObject("Twilight Key Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = ParseHex("#FFD8A8");
            sun.intensity = 1.48f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sunGo.transform.rotation = Quaternion.Euler(30f, -38f, 0f);

            var moonGo = new GameObject("Moonlight Rim Fill");
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = ParseHex("#7AA2F5");
            moon.intensity = 0.48f;
            moon.shadows = LightShadows.None;
            moonGo.transform.rotation = Quaternion.Euler(48f, 145f, 0f);

            var volGo = new GameObject("Global PostProcess Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = volumeProfile;

            // =========================================================================
            // 5. SCULPTED ROLLING HILLSIDE VALLEY + 3-TIER TERRACED GOTHIC METROPOLIS!
            //    Tier 0: Y = 0.0m  (South Boulevard, Fountain Plaza, Quays, Bridges)
            //    Tier 1: Y = +4.0m (West Clocktower Hill, North Mid-Hill Terrace, East Boiler Ridge)
            //    Tier 2: Y = +8.0m (North Upper Acropolis Twin-Clocktower Citadel Hilltop!)
            // =========================================================================
            var townRoot = new GameObject("Acropolis Tiered Hillside Metropolis").transform;
            var terrainRoot = new GameObject("00_SculptedHills_River_And_Bridges").transform;
            terrainRoot.SetParent(townRoot, false);

            // A) High-Resolution Sculpted 400x400m Valley & Rolling Hills Mesh (with exact MeshCollider!)
            BuildSculptedHillsideTerrain(terrainRoot, terrainMat);

            // Clean Cobblestone Flat Walkable Decks on Tier 0 / Tier 1 (+4m) / Tier 2 (+8m) so stairs & doorways snap with 0.00m precision!
            var cobbleMat = dpMats["MAT_DP_Cobblestone"];
            var stoneMat = dpMats["MAT_DP_DirtyBeigeStone"];

            // Full-Depth Vertical 2K-PBR Stone River & Canal Embankment Quay Walls (Y = +0.20m -> -7.0m, ZERO sloped gaps!)
            var ironMat = dpMats["MAT_DP_CharcoalIron"];
            // South Bank of Grand River (Z = 53.6, split cleanly around the East Canal opening X = 42..58!)
            CreateQuayBorder(terrainRoot, "QuayWall_RiverSouthW", new Vector3(-29f, -3.40f, 53.5f), new Vector3(142f, 7.20f, 1.4f), stoneMat);
            CreateQuayBorder(terrainRoot, "QuayWall_RiverSouthE", new Vector3(92f, -3.40f, 53.5f), new Vector3(68f, 7.20f, 1.4f), stoneMat);
            // North Bank of Grand River (Z = 82.5)
            CreateQuayBorder(terrainRoot, "QuayWall_RiverNorth", new Vector3(0f, -3.40f, 82.5f), new Vector3(240f, 7.20f, 1.4f), stoneMat);
            // West & East Vertical Masonry Walls lining the ENTIRE East Canal (X = 41.5 & X = 58.5, Z = -60..+53.5)!
            CreateQuayBorder(terrainRoot, "QuayWall_EastCanalW", new Vector3(41.5f, -3.40f, -3.0f), new Vector3(1.4f, 7.20f, 114.0f), stoneMat);
            CreateQuayBorder(terrainRoot, "QuayWall_EastCanalE", new Vector3(58.5f, -3.40f, -3.0f), new Vector3(1.4f, 7.20f, 114.0f), stoneMat);
            // Top coping stone rims along every embankment — SPLIT cleanly around the Grand River Bridge roadway (X = -5.8..+5.8) so tram rails NEVER break!
            CreateQuayBorder(terrainRoot, "QuayCoping_RiverSouthWL", new Vector3(-52.9f, 0.14f, 53.5f), new Vector3(94.2f, 0.24f, 1.8f), cobbleMat);
            CreateQuayBorder(terrainRoot, "QuayCoping_RiverSouthWR", new Vector3(23.7f, 0.14f, 53.5f), new Vector3(35.8f, 0.24f, 1.8f), cobbleMat);
            CreateQuayBorder(terrainRoot, "QuayCoping_RiverSouthE", new Vector3(92f, 0.14f, 53.5f), new Vector3(68f, 0.24f, 1.8f), cobbleMat);
            CreateQuayBorder(terrainRoot, "QuayCoping_RiverNorthL", new Vector3(-62.9f, 0.14f, 82.5f), new Vector3(114.2f, 0.24f, 1.8f), cobbleMat);
            CreateQuayBorder(terrainRoot, "QuayCoping_RiverNorthR", new Vector3(62.9f, 0.14f, 82.5f), new Vector3(114.2f, 0.24f, 1.8f), cobbleMat);
            CreateQuayBorder(terrainRoot, "QuayCoping_CanalW", new Vector3(41.5f, 0.14f, -3.0f), new Vector3(1.8f, 0.24f, 114.0f), cobbleMat);
            CreateQuayBorder(terrainRoot, "QuayCoping_CanalE", new Vector3(58.5f, 0.14f, -3.0f), new Vector3(1.8f, 0.24f, 114.0f), cobbleMat);

            // Glossy Normal-Mapped Twilight Grand River Water & East Canal Water (exact seamless height & flush T-junction!)
            CreateWaterPlane(terrainRoot, "Water_GrandAcropolisRiver", new Vector3(0f, -3.25f, 68f), new Vector3(380f, 1f, 32f), riverWaterMat);
            CreateWaterPlane(terrainRoot, "Water_EastCanal", new Vector3(50f, -3.25f, -27.5f), new Vector3(20f, 1f, 159f), riverWaterMat);

            // 5 Unified 2K-PBR Walkable & Fly-Under Bridges Crossing the River & East Canal!
            PlaceExpansionModel(expModels, "SM_DP_GrandRiverBridge_32m", terrainRoot, new Vector3(0f, 0.0f, 68f), 0f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_IronFootbridge_24m", terrainRoot, new Vector3(-28f, 0.0f, 68f), 0f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_IronFootbridge_24m", terrainRoot, new Vector3(28f, 0.0f, 68f), 0f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_CanalBridge_18m", terrainRoot, new Vector3(50f, 0.0f, 14f), 0f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_CanalBridge_18m", terrainRoot, new Vector3(50f, 0.0f, -22f), 0f, addMeshCollider: true);

            // Bridge Warm Point Lights (casts shimmering golden reflections directly onto the new normal-mapped water!)
            AddWarmPointLight(terrainRoot, "BridgeWaterRefl_Center", new Vector3(0f, 3.8f, 68f), ParseHex("#FFC060"), 14f, 32f);
            AddWarmPointLight(terrainRoot, "BridgeWaterRefl_West", new Vector3(-28f, 3.6f, 68f), ParseHex("#FFC060"), 12f, 28f);
            AddWarmPointLight(terrainRoot, "BridgeWaterRefl_East", new Vector3(28f, 3.6f, 68f), ParseHex("#FFC060"), 12f, 28f);
            AddWarmPointLight(terrainRoot, "CanalWaterRefl", new Vector3(50f, 3.6f, 14f), ParseHex("#FFC060"), 12f, 26f);

            // 4 Unified Dieselpunk-Burgundy/Timber Lantern Steamboats cruising the River & Canal!
            SpawnRiverBoat(expModels, terrainRoot, "RiverBoat_GrandEast", new Vector3(-78f, -3.18f, 63f), new Vector3(88f, -3.18f, 63f), 3.0f);
            SpawnRiverBoat(expModels, terrainRoot, "RiverBoat_GrandWest", new Vector3(82f, -3.18f, 73f), new Vector3(-84f, -3.18f, 73f), 2.6f);
            SpawnRiverBoat(expModels, terrainRoot, "RiverBoat_CanalNorth", new Vector3(50f, -3.20f, -68f), new Vector3(50f, -3.20f, 44f), 2.2f);
            SpawnRiverBoat(expModels, terrainRoot, "RiverBoat_WestReach", new Vector3(-14f, -3.18f, 68f), new Vector3(-96f, -3.18f, 68f), 2.1f);

            // =========================================================================
            // B) DISTRICT 01 (TIER 0, Y = 0.0m): South Main Boulevard, Fountain Plaza & Waterfront Quays!
            // =========================================================================
            var tier0Root = new GameObject("01_Tier0_LowerBoulevard_And_FountainPlaza").transform;
            tier0Root.SetParent(townRoot, false);

            for (int z = -44; z <= 48; z += 8)
                PlaceDpPrefab("Civil/PF_DP_CobbleRoad_8m", tier0Root, new Vector3(0f, 0f, z), 0f);
            for (int z = 84; z <= 92; z += 8)
                PlaceDpPrefab("Civil/PF_DP_CobbleRoad_8m", tier0Root, new Vector3(0f, 0f, z), 0f);
            // 100% Continuous, ZERO-GAP Ground Tram Railway running from South Boulevard across the Grand River Bridge to North Staircase!
            for (float z = -44f; z <= 92f; z += 9.90f)
                StripAllColliders(PlaceDpPrefab("Railway/PF_DP_RailwayTrack_10m", tier0Root, new Vector3(0f, 0.04f, z), 0f));

            // Purposeful, non-overlapping centerpiece fountain medallion cleanly raised +0.10m (ZERO rail overlap & ZERO building overlap!)
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", tier0Root, new Vector3(-19.0f, 0.10f, 4.8f), 0f);

            PlaceDpPrefab("Props/PF_DP_SteamPipe_OverheadArch", tier0Root, new Vector3(0f, 0f, -6f), 0f);
            PlaceDpPrefab("Buildings/PF_DP_TownArchGate", tier0Root, new Vector3(0f, 0f, 18f), 0f, addClimbCollider: true);
            PlaceDpPrefab("Props/PF_DP_SteamPipe_OverheadArch", tier0Root, new Vector3(0f, 0f, 46f), 0f);

            // 100% Unified 2K PBR Victorian Gothic Houses lining Main Boulevard (West & East)!
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", tier0Root, new Vector3(-9.8f, 0f, -34f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", tier0Root, new Vector3(-10.4f, 0f, -24.5f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", tier0Root, new Vector3(-9.6f, 0f, -15f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", tier0Root, new Vector3(-9.8f, 0f, -6.2f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", tier0Root, new Vector3(-10.4f, 0f, 17.5f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", tier0Root, new Vector3(-9.6f, 0f, 25.4f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", tier0Root, new Vector3(-9.6f, 0f, 43.2f), 90f, addClimbCollider: true);

            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", tier0Root, new Vector3(9.6f, 0f, -34f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", tier0Root, new Vector3(9.6f, 0f, -24.5f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", tier0Root, new Vector3(9.8f, 0f, -15.5f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", tier0Root, new Vector3(9.6f, 0f, -6.2f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", tier0Root, new Vector3(9.6f, 0f, 2.2f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", tier0Root, new Vector3(10.6f, 0f, 11.0f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", tier0Root, new Vector3(9.8f, 0f, 22.8f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", tier0Root, new Vector3(10.6f, 0f, 43.5f), -90f, addClimbCollider: true);

            // East Canal West-Bank Victorian Row (Tier 0, Y = 0.0m!)
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", tier0Root, new Vector3(33.5f, 0f, -30f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", tier0Root, new Vector3(33.5f, 0f, -12f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", tier0Root, new Vector3(33.5f, 0f, 2.5f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_WitchWorkshop_E", tier0Root, new Vector3(31.5f, 0f, 42.5f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", tier0Root, new Vector3(20.5f, 0f, 43.5f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", tier0Root, new Vector3(-20.5f, 0f, 43.5f), 180f, addClimbCollider: true);

            // Fountain Square Centerpiece (seated cleanly atop the +0.10m centerpiece medallion!)
            var fountain = PlaceDpPrefab("Props/PF_DP_PlazaFountain", tier0Root, new Vector3(-19.0f, 0.22f, 4.8f), 0f, addClimbCollider: true);
            if (fountain != null)
            {
                AddParticleEffect(fountain.transform, "FountainWaterSpray", new Vector3(0f, 3.85f, 0f),
                    ParseHex("#8BEBFF"), ParseHex("#FFFFFF"), 0.14f, 2.2f, 36f, 0.35f, 1.3f, gravity: 0.45f);
                AddWarmPointLight(fountain.transform, "FountainGlow", new Vector3(0f, 4.4f, 0f), ParseHex("#8AEBFF"), 4.5f, 14f);
            }

            // =========================================================================
            // C) DISTRICT 02 (TIER 1, Y = +4.0m): WEST CLOCKTOWER & WITCH ATELIER HILLSIDE TERRACE!
            //    Full Boxed Stone Bastion Retaining Walls (East Front + North Riverfront + South Return) -> ZERO exposed cliffs!
            // =========================================================================
            var westHillRoot = new GameObject("02_Tier1_WestClocktowerHill_4m").transform;
            westHillRoot.SetParent(townRoot, false);

            // East Front Wall (X = -32, yaw=90 facing East — mod-8 aligned & distance-checked so EVERY staircase is 100% open!)
            for (int z = -40; z <= 40; z += 8)
            {
                if (Mathf.Abs(z - 8f) < 4.5f || Mathf.Abs(z + 16f) < 4.5f) continue; // Openings for 2 Grand Walkable Stone Staircases!
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", westHillRoot, new Vector3(-32.0f, 0f, z), 90f);
            }
            CreateQuayBorder(westHillRoot, "WestHill_NorthCornerPlug", new Vector3(-32.0f, 2.05f, 45.5f), new Vector3(2.8f, 4.2f, 4.2f), stoneMat);
            // North Riverfront Return Wall (Z = 48, yaw=0 facing North over the Grand River!)
            for (int x = -36; x >= -84; x -= 8)
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", westHillRoot, new Vector3(x, 0f, 48.0f), 0f);
            // South Return Wall (Z = -44, yaw=180 facing South!)
            for (int x = -36; x >= -84; x -= 8)
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", westHillRoot, new Vector3(x, 0f, -44.0f), 180f);

            // 2 Walkable Grand Stone Staircases climbing West (-X) from Y=0 -> Y=+4.00m (exact 4.0m tread match + flush landing!)
            PlaceStaircaseWithJambs(westHillRoot, "WestStair_N", 90f, new Vector3(-32.0f, 0f, 8.0f), Vector3.left, false, stoneMat, cobbleMat);
            PlaceStaircaseWithJambs(westHillRoot, "WestStair_S", 90f, new Vector3(-32.0f, 0f, -16.0f), Vector3.left, false, stoneMat, cobbleMat);

            // Clean Continuous 2K PBR Cobblestone Terrain Deck (ZERO overlapping Plaza Z-fighting!) + Gothic Buildings cleanly inset!
            var workshop = PlaceDpPrefab("Buildings/PF_DP_House_WitchWorkshop_E", westHillRoot, new Vector3(-48f, 4.0f, 6.0f), 90f, addClimbCollider: true);
            var westClock = PlaceDpPrefab("Buildings/PF_DP_ClockTower_Gothic", westHillRoot, new Vector3(-41f, 4.0f, 20.0f), 32f, addClimbCollider: true);
            if (westClock != null)
            {
                AddWarmPointLight(westClock.transform, "ClockFaceLight", new Vector3(0f, 19.8f, 4.5f), ParseHex("#FFCC72"), 12f, 28f);
                var cwGear = PlaceDpPrefab("Props/PF_DP_GearCluster_Wall", westClock.transform, new Vector3(0f, 13.8f, 3.25f), 0f);
                if (cwGear != null) cwGear.AddComponent<RotatingClockworkGear>().DegreesPerSecond = 24f;
            }
            if (workshop != null)
            {
                var wsGear = PlaceDpPrefab("Props/PF_DP_GearCluster_Wall", workshop.transform, new Vector3(4.3f, 5.8f, 2.2f), 90f);
                if (wsGear != null) wsGear.AddComponent<RotatingClockworkGear>().DegreesPerSecond = -34f;
            }
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", westHillRoot, new Vector3(-48f, 4.0f, -8f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", westHillRoot, new Vector3(-48f, 4.0f, -22f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", westHillRoot, new Vector3(-44f, 4.0f, 35f), 145f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", westHillRoot, new Vector3(-56f, 4.0f, 36f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", westHillRoot, new Vector3(-66f, 4.0f, 24f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", westHillRoot, new Vector3(-66f, 4.0f, 8f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", westHillRoot, new Vector3(-66f, 4.0f, -12f), 90f, addClimbCollider: true);
            // West Hilltop Terrace Streetlamps (cleanly inset >= 3m inside the retaining wall!)
            for (int z = -28; z <= 32; z += 16)
            {
                var wl = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", westHillRoot, new Vector3(-35.2f, 4.0f, z), 90f, addSolidBox: true);
                if (wl != null) AddWarmPointLight(wl.transform, "HillLamp", new Vector3(0f, 4.1f, 0f), ParseHex("#FFB95E"), 6.5f, 16f);
            }

            // =========================================================================
            // D) DISTRICT 03 (TIER 1, Y = +4.0m): NORTH MID-HILL RIVERVIEW TERRACE!
            //    Full 3-Sided Stone Bastion Walls (South Front + West Side + East Side) -> ZERO exposed terrace cliffs!
            // =========================================================================
            var northTier1 = new GameObject("03_Tier1_NorthMidHillTerrace_4m").transform;
            northTier1.SetParent(townRoot, false);

            // South Front Wall (Z = 100, yaw=180 facing South over the river — mod-8 aligned so ALL 3 staircases are 100% open!)
            for (int x = -64; x <= 64; x += 8)
            {
                if (Mathf.Abs(x) < 4.5f || Mathf.Abs(x + 24f) < 4.5f || Mathf.Abs(x - 24f) < 4.5f) continue; // Openings for 3 Grand Walkable Staircases!
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", northTier1, new Vector3(x, 0f, 100.0f), 180f);
            }
            CreateQuayBorder(northTier1, "NorthT1_WestCornerPlug", new Vector3(-69.5f, 2.05f, 100.0f), new Vector3(4.2f, 4.2f, 2.8f), stoneMat);
            CreateQuayBorder(northTier1, "NorthT1_EastCornerPlug", new Vector3(69.5f, 2.05f, 100.0f), new Vector3(4.2f, 4.2f, 2.8f), stoneMat);
            // West & East Side Return Bastion Walls (X = -72 facing West -90, X = +72 facing East +90) -> ELIMINATES Screenshot 2 cliff!
            for (int z = 104; z <= 168; z += 8)
            {
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", northTier1, new Vector3(-72.0f, 0f, z), -90f);
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", northTier1, new Vector3(72.0f, 0f, z), 90f);
            }
            // 3 Grand Walkable Stone Staircases climbing North (+Z) from Riverfront (Y=0) -> Mid-Hill Terrace (Y=+4.00m) with exact 4.0m height & flush landing!
            PlaceStaircaseWithJambs(northTier1, "NorthT1Stair_C", 180f, new Vector3(0f, 0f, 100.0f), Vector3.forward, true, stoneMat, cobbleMat);
            PlaceStaircaseWithJambs(northTier1, "NorthT1Stair_W", 180f, new Vector3(-24f, 0f, 100.0f), Vector3.forward, true, stoneMat, cobbleMat);
            PlaceStaircaseWithJambs(northTier1, "NorthT1Stair_E", 180f, new Vector3(24f, 0f, 100.0f), Vector3.forward, true, stoneMat, cobbleMat);

            // Grand Arch Gate welcoming the Witch at the top of the Central North Staircase!
            PlaceDpPrefab("Buildings/PF_DP_TownArchGate", northTier1, new Vector3(0f, 4.0f, 106.5f), 0f, addClimbCollider: true);

            // Rich Unified 2K PBR Victorian Gothic Street Fronts cleanly inset >= 9m from ALL side walls (ZERO overhang!)
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", northTier1, new Vector3(-14f, 4.0f, 111f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", northTier1, new Vector3(-38f, 4.0f, 111f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_WitchWorkshop_E", northTier1, new Vector3(-51f, 4.0f, 112f), 170f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", northTier1, new Vector3(-61f, 4.0f, 115f), 155f, addClimbCollider: true);

            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", northTier1, new Vector3(14f, 4.0f, 111f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", northTier1, new Vector3(38f, 4.0f, 111f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", northTier1, new Vector3(50f, 4.0f, 111f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", northTier1, new Vector3(61f, 4.0f, 115f), -155f, addClimbCollider: true);

            // Terrace edge gas lamps cleanly spaced >= 3m inside the retaining wall (keep Central Staircase x=0 wide open!)
            for (int x = -54; x <= 54; x += 18)
            {
                if (Mathf.Abs(x) < 5) continue;
                var nl = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", northTier1, new Vector3(x, 4.0f, 103.0f), 180f, addSolidBox: true);
                if (nl != null) AddWarmPointLight(nl.transform, "NorthTerraceLamp", new Vector3(0f, 4.1f, 0f), ParseHex("#FFB95E"), 7.0f, 18f);
            }
            // Twin welcoming gas lamps cleanly flanking the top of the Central North Staircase!
            foreach (float fx in new[] { -5.2f, 5.2f })
            {
                var fl = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", northTier1, new Vector3(fx, 4.0f, 103.0f), 180f, addSolidBox: true);
                if (fl != null) AddWarmPointLight(fl.transform, "NorthStairFlankLamp", new Vector3(0f, 4.1f, 0f), ParseHex("#FFB95E"), 7.0f, 18f);
            }
            // Trees placed strictly with >= 4.5m clearance from retaining walls AND buildings!
            PlaceDpPrefab("Props/PF_DP_StreetTree_Autumn", northTier1, new Vector3(-31f, 4.0f, 105.5f), 25f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_StreetTree_Pine", northTier1, new Vector3(31f, 4.0f, 105.5f), 140f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_StreetTree_Autumn", northTier1, new Vector3(-60f, 4.0f, 127f), 70f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_StreetTree_Pine", northTier1, new Vector3(60f, 4.0f, 127f), 210f, addSolidBox: true);

            // =========================================================================
            // E) DISTRICT 04 (TIER 2, Y = +8.0m): UPPER ACROPOLIS TWIN-CLOCKTOWER GOTHIC CITADEL!
            //    Full 4-Sided Boxed Stone Bastion Walls (South + West + East + North) -> ZERO exposed cliffs!
            // =========================================================================
            var northTier2 = new GameObject("04_Tier2_UpperAcropolisCitadel_8m").transform;
            northTier2.SetParent(townRoot, false);

            // South Front Wall (Z = 128, yaw=180 facing South — mod-8 aligned so Twin Citadel Staircases at x=±8 are 100% open!)
            for (int x = -40; x <= 40; x += 8)
            {
                if (Mathf.Abs(x + 8f) < 4.5f || Mathf.Abs(x - 8f) < 4.5f) continue; // Twin Grand Staircases ascending from +4m -> +8m!
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", northTier2, new Vector3(x, 4.0f, 128.0f), 180f);
            }
            CreateQuayBorder(northTier2, "NorthT2_SWCornerPlug", new Vector3(-45.5f, 6.05f, 128.0f), new Vector3(4.2f, 4.2f, 2.8f), stoneMat);
            CreateQuayBorder(northTier2, "NorthT2_SECornerPlug", new Vector3(45.5f, 6.05f, 128.0f), new Vector3(4.2f, 4.2f, 2.8f), stoneMat);
            // West & East Side Bastion Walls (X = -48 facing West -90, X = +48 facing East +90)
            for (int z = 132; z <= 168; z += 8)
            {
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", northTier2, new Vector3(-48.0f, 4.0f, z), -90f);
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", northTier2, new Vector3(48.0f, 4.0f, z), 90f);
            }
            // North Back Bastion Wall (Z = 172, yaw=0 facing North into forested hill!)
            for (int x = -40; x <= 40; x += 8)
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", northTier2, new Vector3(x, 4.0f, 172.0f), 0f);
            CreateQuayBorder(northTier2, "NorthT2_NWCornerPlug", new Vector3(-45.5f, 6.05f, 172.0f), new Vector3(4.2f, 4.2f, 2.8f), stoneMat);
            CreateQuayBorder(northTier2, "NorthT2_NECornerPlug", new Vector3(45.5f, 6.05f, 172.0f), new Vector3(4.2f, 4.2f, 2.8f), stoneMat);

            PlaceStaircaseWithJambs(northTier2, "NorthT2Stair_L", 180f, new Vector3(-8f, 4.0f, 128.0f), Vector3.forward, true, stoneMat, cobbleMat);
            PlaceStaircaseWithJambs(northTier2, "NorthT2Stair_R", 180f, new Vector3(8f, 4.0f, 128.0f), Vector3.forward, true, stoneMat, cobbleMat);

            // Single Purposeful Centerpiece Plaza Medallion cleanly raised +0.10m under the Hilltop Fountain (ZERO Z-fighting!)
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", northTier2, new Vector3(0f, 8.10f, 141f), 0f);

            // Hilltop Grand Fountain centerpiece seated flush atop the +8.10m medallion!
            var hillFountain = PlaceDpPrefab("Props/PF_DP_PlazaFountain", northTier2, new Vector3(0f, 8.22f, 141f), 0f, addClimbCollider: true);
            if (hillFountain != null)
            {
                AddParticleEffect(hillFountain.transform, "CitadelFountainSpray", new Vector3(0f, 3.85f, 0f),
                    ParseHex("#8BEBFF"), ParseHex("#FFFFFF"), 0.16f, 2.5f, 40f, 0.35f, 1.35f, gravity: 0.45f);
                AddWarmPointLight(hillFountain.transform, "CitadelFountainGlow", new Vector3(0f, 4.6f, 0f), ParseHex("#8AEBFF"), 6.5f, 18f);
            }

            // 100% UNIFIED 2K PBR GRAND GOTHIC CITADEL (Kitbashed cleanly from our high-detail Dieselpunk landmarks!)
            var citadelHall = PlaceDpPrefab("Buildings/PF_DP_BoilerFactory_Hall", northTier2, new Vector3(0f, 8.0f, 159f), 0f, addClimbCollider: true);
            if (citadelHall != null) citadelHall.transform.localScale = new Vector3(1.22f, 1.28f, 1.18f);
            PlaceDpPrefab("Buildings/PF_DP_TownArchGate", northTier2, new Vector3(0f, 8.0f, 151.0f), 0f, addClimbCollider: true);

            // Twin 32m Gothic Clocktowers flanking the Hilltop Citadel (rising 41m above the River Valley!!)
            var ctLeft = PlaceDpPrefab("Buildings/PF_DP_ClockTower_Gothic", northTier2, new Vector3(-14.5f, 8.0f, 155f), 180f, addClimbCollider: true);
            var ctRight = PlaceDpPrefab("Buildings/PF_DP_ClockTower_Gothic", northTier2, new Vector3(14.5f, 8.0f, 155f), 180f, addClimbCollider: true);
            foreach (var ct in new[] { ctLeft, ctRight })
            {
                if (ct == null) continue;
                AddWarmPointLight(ct.transform, "CitadelClockGlow", new Vector3(0f, 20.5f, 4.8f), ParseHex("#FFD078"), 15f, 34f);
                var g = PlaceDpPrefab("Props/PF_DP_GearCluster_Wall", ct.transform, new Vector3(0f, 13.8f, 3.25f), 0f);
                if (g != null) g.AddComponent<RotatingClockworkGear>().DegreesPerSecond = (ct == ctLeft) ? 22f : -22f;
            }
            // Flanking Guild Turrets & Workshops cleanly inset >= 8m inside ALL bastion walls!
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", northTier2, new Vector3(-26f, 8.0f, 148f), 150f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", northTier2, new Vector3(26f, 8.0f, 148f), -150f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_WitchWorkshop_E", northTier2, new Vector3(-37f, 8.0f, 143f), 135f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_WitchWorkshop_E", northTier2, new Vector3(37f, 8.0f, 143f), -135f, addClimbCollider: true);

            // =========================================================================
            // F) DISTRICT 05 (TIER 1, Y = +4.0m): EAST BOILER WORKS HILLSIDE RIDGE (Across East Canal)!
            //    Full 3-Sided Stone Bastion Walls (West Front + North Riverfront + South Return)!
            // =========================================================================
            var eastHill = new GameObject("05_Tier1_EastBoilerRidge_4m").transform;
            eastHill.SetParent(townRoot, false);

            // West Front Wall (X = 68, yaw=-90 facing West — mod-8 aligned so BOTH East Ridge Staircases at z=±16 are 100% open!)
            for (int z = -40; z <= 40; z += 8)
            {
                if (Mathf.Abs(z - 16f) < 4.5f || Mathf.Abs(z + 16f) < 4.5f) continue; // Openings for 2 Walkable East Ridge Staircases!
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", eastHill, new Vector3(68.0f, 0f, z), -90f);
            }
            CreateQuayBorder(eastHill, "EastHill_NorthCornerPlug", new Vector3(68.0f, 2.05f, 45.5f), new Vector3(2.8f, 4.2f, 4.2f), stoneMat);
            for (int x = 72; x <= 104; x += 8)
            {
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", eastHill, new Vector3(x, 0f, 48.0f), 0f);
                PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", eastHill, new Vector3(x, 0f, -44.0f), 180f);
            }
            PlaceStaircaseWithJambs(eastHill, "EastStair_N", -90f, new Vector3(68.0f, 0f, 16.0f), Vector3.right, false, stoneMat, cobbleMat);
            PlaceStaircaseWithJambs(eastHill, "EastStair_S", -90f, new Vector3(68.0f, 0f, -16.0f), Vector3.right, false, stoneMat, cobbleMat);

            var factory = PlaceDpPrefab("Buildings/PF_DP_BoilerFactory_Hall", eastHill, new Vector3(84f, 4.0f, 14f), 90f, addClimbCollider: true);
            if (factory != null)
            {
                AddParticleEffect(factory.transform, "FactorySmokestackPlume", new Vector3(4.8f, 19.2f, 3.4f),
                    new Color(0.75f, 0.72f, 0.78f, 0.38f), new Color(0.35f, 0.36f, 0.42f, 0f), 1.4f, 4.2f, 16f, 0.9f, 5.5f, gravity: -0.08f);
            }
            PlaceDpPrefab("Buildings/PF_DP_ClockTower_Gothic", eastHill, new Vector3(83f, 4.0f, -14f), -55f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", eastHill, new Vector3(79f, 4.0f, 36f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", eastHill, new Vector3(90f, 4.0f, 36f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", eastHill, new Vector3(79f, 4.0f, -28f), 90f, addClimbCollider: true);

            // =========================================================================
            // G) DISTRICT 06: 240m Elevated Cross-Town 999 Viaduct + Deep Canal Pier Foundations + Moving Trains!
            // =========================================================================
            var railRoot = new GameObject("06_ElevatedViaduct_And_MovingTrains").transform;
            railRoot.SetParent(townRoot, false);
            for (int x = -112; x <= 112; x += 16)
                PlaceDpPrefab("Railway/PF_DP_Viaduct_Arch_16m", railRoot, new Vector3(x, 0f, 32f), 90f);
            // 100% Continuous, ZERO-GAP Elevated 999 Express Railway Tracks along the entire 240m Viaduct!
            for (float x = -115f; x <= 115f; x += 9.90f)
                StripAllColliders(PlaceDpPrefab("Railway/PF_DP_RailwayTrack_10m", railRoot, new Vector3(x, 8.42f, 32f), 90f));
            // Automatically ground EVERY viaduct pier joint (px = -104, -88, ..., 40, 56, ...) straight into the canal bed (-7.2m)
            // so ZERO viaduct piers EVER float in mid-air over the East Canal!
            for (int px = -104; px <= 104; px += 16)
            {
                float groundY = Mathf.Min(
                    EvaluateTerrainHeight(px, 32f),
                    Mathf.Min(EvaluateTerrainHeight(px - 2.6f, 32f), EvaluateTerrainHeight(px + 2.6f, 32f))
                );
                if (groundY < -0.15f)
                {
                    // Main massive masonry pier shaft extending seamlessly from viaduct base (Y=+0.25) straight down to Y=-7.2m!
                    CreateQuayBorder(railRoot, $"ViaductCanalPier_{px}", new Vector3(px, -3.48f, 32f), new Vector3(5.55f, 7.45f, 6.20f), stoneMat);
                    // Stepped cutwater footing collar right at waterline!
                    CreateQuayBorder(railRoot, $"ViaductCanalFooting_{px}", new Vector3(px, -5.30f, 32f), new Vector3(6.35f, 3.80f, 7.20f), stoneMat);
                    CreateQuayBorder(railRoot, $"ViaductCanalCollar_{px}", new Vector3(px, -0.05f, 32f), new Vector3(5.85f, 0.36f, 6.45f), ironMat);
                }
            }
            var station = PlaceDpPrefab("Railway/PF_DP_Station_Canopy_16m", railRoot, new Vector3(-16f, 7.65f, 26.2f), 90f);
            if (station != null)
                AddWarmPointLight(station.transform, "StationWarmLight", new Vector3(0f, 4.2f, 0f), ParseHex("#FFC870"), 9f, 22f);

            var trainRoot = new GameObject("Moving_GalaxyExpress999_Train");
            trainRoot.transform.SetParent(railRoot, false);
            trainRoot.transform.position = new Vector3(-6f, 8.95f, 32f);
            var loco = PlaceDpPrefab("Vehicles/PF_DP_SteamLocomotive_999", trainRoot.transform, Vector3.zero, 90f);
            var tender = PlaceDpPrefab("Vehicles/PF_DP_SteamTender", trainRoot.transform, new Vector3(-9.6f, 0f, 0f), 90f);
            var coach1 = PlaceDpPrefab("Vehicles/PF_DP_VintageCoach", trainRoot.transform, new Vector3(-19.2f, 0f, 0f), 90f);
            var coach2 = PlaceDpPrefab("Vehicles/PF_DP_VintageCoach", trainRoot.transform, new Vector3(-31.2f, 0f, 0f), 90f);
            StripAllColliders(loco); StripAllColliders(tender); StripAllColliders(coach1); StripAllColliders(coach2);
            AddKinematicBoxCollider(trainRoot, new Vector3(-15f, 2.0f, 0f), new Vector3(44f, 4.0f, 3.2f));
            if (loco != null)
            {
                AddWarmPointLight(loco.transform, "LocoHeadlamp", new Vector3(0f, 3.7f, 6.4f), ParseHex("#FFE094"), 14f, 26f);
                AddParticleEffect(loco.transform, "LocoSteamPlume", new Vector3(0f, 4.45f, 4.78f),
                    new Color(0.95f, 0.94f, 0.96f, 0.55f), new Color(0.75f, 0.78f, 0.85f, 0f), 0.75f, 3.4f, 28f, 0.45f, 3.2f, gravity: -0.15f);
            }
            var trainMover = trainRoot.AddComponent<MovingSteamTrain>();
            trainMover.StartPoint = new Vector3(-108f, 8.95f, 32f);
            trainMover.EndPoint = new Vector3(118f, 8.95f, 32f);
            trainMover.Speed = 13.5f;
            var whistleSrc = trainRoot.AddComponent<AudioSource>();
            whistleSrc.spatialBlend = 0.75f; whistleSrc.maxDistance = 95f;
            trainMover.WhistleSource = whistleSrc;
            trainMover.WhistleClip = LoadAudio("SFX_Witch_TrainWhistle.ogg");

            // Old Tram cruising smoothly from South Boulevard across the Grand River Bridge to North Plaza!
            var tramGo = PlaceDpPrefab("Vehicles/PF_DP_OldTram_Chibitic", railRoot, new Vector3(0f, 0.56f, 5f), 0f);
            if (tramGo != null)
            {
                StripAllColliders(tramGo);
                AddKinematicBoxCollider(tramGo, new Vector3(0f, 1.55f, 0f), new Vector3(2.4f, 3.1f, 8.2f));
                AddWarmPointLight(tramGo.transform, "TramHeadlightFront", new Vector3(0f, 1.6f, 4.8f), ParseHex("#FFD480"), 9f, 18f);
                var tramMover = tramGo.AddComponent<MovingOldTram>();
                tramMover.PointA = new Vector3(0f, 0.56f, -34f);
                tramMover.PointB = new Vector3(0f, 0.56f, 88f);
                tramMover.Speed = 7.0f;
                var bellSrc = tramGo.AddComponent<AudioSource>();
                bellSrc.spatialBlend = 0.75f; bellSrc.maxDistance = 60f;
                tramMover.BellSource = bellSrc;
                tramMover.BellClip = LoadAudio("SFX_Witch_TramBell.ogg");
            }

            // =========================================================================
            // H) STREET DRESSING, RIVERSIDE LAMPS, HILLSIDE GROVES & POLY HAVEN CC0 PROPS!
            // =========================================================================
            var propsRoot = new GameObject("07_StreetDressing_HillsideForest_And_CC0_Props").transform;
            propsRoot.SetParent(townRoot, false);

            for (int z = -34; z <= 46; z += 14)
            {
                var lLamp = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", propsRoot, new Vector3(-4.3f, 0.16f, z), 90f, addSolidBox: true);
                var rLamp = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", propsRoot, new Vector3(4.3f, 0.16f, z), 90f, addSolidBox: true);
                if (lLamp != null) AddWarmPointLight(lLamp.transform, "GasGlow", new Vector3(0f, 4.15f, 0f), ParseHex("#FFB95E"), 6.0f, 15f);
                if (rLamp != null) AddWarmPointLight(rLamp.transform, "GasGlow", new Vector3(0f, 4.15f, 0f), ParseHex("#FFB95E"), 6.0f, 15f);
            }
            // Waterfront Quay Gas Lamps & Trees reflecting right onto the river water!
            for (int x = -76; x <= 84; x += 16)
            {
                if (Mathf.Abs(x) < 8 || Mathf.Abs(x + 28) < 5 || Mathf.Abs(x - 28) < 5 || (x > 40 && x < 60)) continue;
                var sl = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", propsRoot, new Vector3(x, 0.05f, 52.6f), 0f, addSolidBox: true);
                var nl = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", propsRoot, new Vector3(x, 0.05f, 83.4f), 180f, addSolidBox: true);
                if (Mathf.Abs(x) <= 64)
                {
                    if (sl != null) AddWarmPointLight(sl.transform, "RiverBankGlow", new Vector3(0f, 4.1f, 0f), ParseHex("#FFB95E"), 6.5f, 18f);
                    if (nl != null) AddWarmPointLight(nl.transform, "RiverBankGlow", new Vector3(0f, 4.1f, 0f), ParseHex("#FFB95E"), 6.5f, 18f);
                }
                string tf = (Mathf.Abs(x) % 32 == 0) ? "Props/PF_DP_StreetTree_Autumn" : "Props/PF_DP_StreetTree_Pine";
                PlaceDpPrefab(tf, propsRoot, new Vector3(x + 6f, 0f, 51.2f), x * 13f, addSolidBox: true);
                PlaceDpPrefab(tf, propsRoot, new Vector3(x + 5f, 0f, 85.0f), x * 19f, addSolidBox: true);
            }

            // Natural Organic Rolling Hillside Pine & Autumn Forests + Hilltop Houses framing the entire horizon!
            var rng = new System.Random(2026);
            string[] housePool = {
                "Buildings/PF_DP_House_Mansard_Shop_A",
                "Buildings/PF_DP_House_GothicGable_B",
                "Buildings/PF_DP_House_CornerTurret_C",
                "Buildings/PF_DP_House_TallBrick_D"
            };
            // Sprinkle natural hillside cottages along outer slopes with solid 2K PBR stone basement plinths (ZERO hovering corners!)
            Vector2[] hillHouseCoords = {
                new Vector2(-88, 106), new Vector2(-98, 124), new Vector2(-86, 144), new Vector2(-66, 184),
                new Vector2(88, 106), new Vector2(98, 124), new Vector2(86, 144), new Vector2(66, 184),
                new Vector2(-92, 24), new Vector2(-96, -6), new Vector2(-88, -32),
                new Vector2(114, 24), new Vector2(116, -4), new Vector2(106, -34),
                new Vector2(-30, -56), new Vector2(26, -58), new Vector2(0, 186)
            };
            for (int i = 0; i < hillHouseCoords.Length; i++)
            {
                float hx = hillHouseCoords[i].x;
                float hz = hillHouseCoords[i].y;
                float hy = EvaluateTerrainHeight(hx, hz) - 0.15f;
                float yawH = (i * 53f) % 360f;
                PlaceDpPrefab(housePool[i % housePool.Length], propsRoot, new Vector3(hx, hy, hz), yawH, addClimbCollider: true);
                // Solid stone masonry basement plinth reaching 5.5m down into the hillside slope so corners NEVER float!
                var plinth = CreateQuayBorder(propsRoot, $"HillCottagePlinth_{i}", new Vector3(hx, hy - 2.65f, hz), new Vector3(9.4f, 5.5f, 9.4f), stoneMat);
                if (plinth != null) plinth.transform.rotation = Quaternion.Euler(0f, yawH, 0f);
            }
            // Lush Twilight Pine & Autumn Forest Trees blanketing the surrounding rolling hills (strictly clear of walls & roads!)
            for (int i = 0; i < 140; i++)
            {
                float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                float radius = 88f + (float)(rng.NextDouble() * 102f);
                float tx = Mathf.Cos(angle) * radius;
                float tz = 56f + Mathf.Sin(angle) * radius;
                if (tz > 42f && tz < 92f) continue; // Keep wide river valley & banks clear!
                if (tx > 35f && tx < 65f && tz < 56f) continue; // Keep east canal clear!
                if (Mathf.Abs(tx) < 77f && tz > 95f && tz < 177f) continue; // Keep North Tier 1 & Tier 2 bastion walls clear!
                float ty = EvaluateTerrainHeight(tx, tz) - 0.30f;
                string treePf = (i % 3 == 0) ? "Props/PF_DP_StreetTree_Autumn" : "Props/PF_DP_StreetTree_Pine";
                var treeGo = PlaceDpPrefab(treePf, propsRoot, new Vector3(tx, ty, tz), (float)(rng.NextDouble() * 360.0), addSolidBox: false);
                if (treeGo != null)
                {
                    float sc = 1.15f + (float)(rng.NextDouble() * 0.85f);
                    treeGo.transform.localScale = Vector3.one * sc;
                }
            }

            // Street life storytelling props & Poly Haven CC0 studio scans
            PlaceDpPrefab("Props/PF_DP_MarketStall_Awning", propsRoot, new Vector3(-11.2f, 0f, 6.2f), 90f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_MarketStall_Awning", propsRoot, new Vector3(-11.2f, 0f, 10.6f), 90f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_MarketStall_Awning", propsRoot, new Vector3(-16f, 4.0f, 118f), 90f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_MarketStall_Awning", propsRoot, new Vector3(16f, 4.0f, 118f), -90f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_ParkBench_Victorian", propsRoot, new Vector3(-17.5f, 0f, 1.2f), 0f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_ParkBench_Victorian", propsRoot, new Vector3(-17.5f, 0f, 10.8f), 180f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_WoodenHandcart", propsRoot, new Vector3(4.9f, 0.16f, -2.5f), -24f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_PostBox_Victorian", propsRoot, new Vector3(4.8f, 0.16f, 6.2f), -90f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_MagicBroom_Rack", propsRoot, new Vector3(-5.0f, 0.16f, -9.2f), 90f, addSolidBox: true);

            PlacePolyHavenModel("CoffeeCart_01", propsRoot, new Vector3(-12.2f, 0f, 13.8f), 135f, 1.0f);
            PlacePolyHavenModel("wooden_crate_01", propsRoot, new Vector3(5.3f, 0.16f, 9.4f), 18f, 1.0f);
            PlacePolyHavenModel("wine_barrel_01", propsRoot, new Vector3(5.6f, 0.16f, 10.8f), 0f, 1.0f);
            PlacePolyHavenModel("painted_wooden_bench", propsRoot, new Vector3(-13.0f, 0f, 2.2f), 45f, 1.0f);
            PlacePolyHavenModel("concrete_cat_statue", propsRoot, new Vector3(-6.2f, 0.16f, -9.0f), 120f, 1.6f);
            PlacePolyHavenModel("fire_hydrant", propsRoot, new Vector3(4.6f, 0.16f, 18.8f), 0f, 1.0f);
            PlacePolyHavenModel("vintage_suitcase", propsRoot, new Vector3(-14.2f, 8.80f, 27.0f), 30f, 1.2f);
            PlacePolyHavenModel("Barrel_01", propsRoot, new Vector3(62f, 0f, 10f), 0f, 1.0f);
            PlacePolyHavenModel("tool_cart", propsRoot, new Vector3(-37f, 4.0f, 6.5f), 75f, 1.0f);

            // I) Wind Current Pillars REMOVED cleanly per user request (unobstructed twilight skyline!)
            // J) 10 Scenic Golden Quest Delivery Parcels across All 3 Elevation Tiers!
            var questRoot = new GameObject("09_DeliveryQuestWaypoints");
            questRoot.transform.SetParent(townRoot, false);
            var questMgr = questRoot.AddComponent<DeliveryQuestManager>();

            var parcels = new List<DeliveryParcel>
            {
                CreateDeliveryParcel(questRoot.transform, "Parcel_01_MainBoulevardGate", "중앙 대로 아크로폴리스 게이트", new Vector3(0f, 0.8f, 13.5f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_02_FountainPlaza", "하부 2단 분수대 광장", new Vector3(-19.0f, 1.0f, 0.8f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_03_WestHillWorkshop", "서쪽 언덕 마녀 공방 테라스 (+4m)", new Vector3(-40f, 4.8f, 6.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_04_ElevatedStation", "고가 석조 철교 999 역 플랫폼", new Vector3(-15.5f, 9.2f, 26.2f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_05_GrandRiverBridge", "아크로폴리스 3연 아치 대교", new Vector3(0f, 1.2f, 68.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_06_IronFootbridge", "서쪽 빅토리아 철제 아치교", new Vector3(-28f, 2.4f, 68.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_07_NorthMidTerrace", "북쪽 언덕 계단 위 전망 테라스 (+4m)", new Vector3(0f, 4.8f, 112.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_08_EastBoilerRidge", "동쪽 운하 언덕 보일러 지구 (+4m)", new Vector3(74f, 4.8f, 14.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_09_UpperCitadelPlaza", "상부 아크로폴리스 성채 분수 광장 (+8m)", new Vector3(0f, 8.8f, 136.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_10_TwinClocktowerBelfry", "성채 쌍둥이 시계탑 전망대", new Vector3(-14.5f, 26.0f, 149.0f), beaconMat),
            };
            questMgr.Parcels = parcels.ToArray();

            // Clean final delivery goal marker right above Upper Citadel Fountain (ZERO giant vertical tube!)
            var goalGo = new GameObject("FinalDeliveryGoalBeacon");
            goalGo.transform.SetParent(questRoot.transform, false);
            goalGo.transform.position = new Vector3(0f, 12.6f, 141f);
            AddWarmPointLight(goalGo.transform, "GoalCrystalGlow", Vector3.zero, ParseHex("#78F0FF"), 7.0f, 18f);
            AddParticleEffect(goalGo.transform, "GoalStarlightMotes", Vector3.zero,
                ParseHex("#FFE480"), ParseHex("#6CE0FF"), 0.20f, 0.8f, 18f, 0.9f, 2.2f, gravity: -0.05f);
            questMgr.FinalGoalBeacon = goalGo.transform;

            AddParticleEffect(townRoot, "Acropolis_TwilightMagicMotes", new Vector3(0f, 9.0f, 50f),
                ParseHex("#FFE4A0"), ParseHex("#6CE0FF"), 0.14f, 0.35f, 55f, 70f, 6.5f, gravity: -0.02f);

            // =========================================================================
            // 6. SPAWN PLAYABLE VROID ANIME WITCH-COURIER + BROOM HAND IK + 360 CAMERA + HUD!
            // =========================================================================
            var playerRoot = new GameObject("WitchCourier_Player");
            playerRoot.layer = 2;
            playerRoot.transform.position = new Vector3(-1.8f, 0.02f, -14.5f);
            playerRoot.transform.rotation = Quaternion.Euler(0f, 4f, 0f);

            var cc = playerRoot.AddComponent<CharacterController>();
            cc.height = 1.66f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.83f, 0f);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 54f;
            cc.skinWidth = 0.02f;

            var controller = playerRoot.AddComponent<WitchCourierController>();

            GameObject visualGo = null;
            Animator heroAnimator = null;
            WitchBroomHandIK handIK = null;
            if (witchModelPrefab != null)
            {
                visualGo = (GameObject)PrefabUtility.InstantiatePrefab(witchModelPrefab);
                visualGo.name = "WitchVisualRig";
                visualGo.transform.SetParent(playerRoot.transform, false);
                visualGo.transform.localPosition = Vector3.zero;
                visualGo.transform.localRotation = Quaternion.identity;
                visualGo.transform.localScale = Vector3.one;
                foreach (var tr in visualGo.GetComponentsInChildren<Transform>(true))
                    tr.gameObject.layer = 2;

                heroAnimator = visualGo.GetComponent<Animator>();
                if (heroAnimator == null) heroAnimator = visualGo.AddComponent<Animator>();
                heroAnimator.runtimeAnimatorController = animatorController;
                heroAnimator.applyRootMotion = false;
                heroAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                handIK = visualGo.AddComponent<WitchBroomHandIK>();
                controller.VisualRoot = visualGo.transform;
            }

            Transform broomTransform = null;
            if (broomModelPrefab != null)
            {
                var broomPivot = new GameObject("MagicBroomPivot");
                broomPivot.layer = 2;
                broomPivot.transform.SetParent(playerRoot.transform, false);
                broomPivot.transform.localPosition = new Vector3(-0.04f, 0.92f, -0.25f);
                broomPivot.transform.localRotation = Quaternion.Euler(34f, -118f, 0f);
                broomPivot.transform.localScale = Vector3.one;

                var broomGo = (GameObject)PrefabUtility.InstantiatePrefab(broomModelPrefab);
                broomGo.name = "MagicBroomVisual";
                broomGo.transform.SetParent(broomPivot.transform, false);
                broomGo.transform.localPosition = Vector3.zero;
                broomGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                broomGo.transform.localScale = Vector3.one;
                foreach (var tr in broomGo.GetComponentsInChildren<Transform>(true))
                    tr.gameObject.layer = 2;

                // Pure Side-Saddle Front & Rear Grips (RightHand grips front shaft ahead of hips, LeftHand grips rear shaft behind hips!)
                var gripFront = new GameObject("BroomGripFront").transform;
                gripFront.SetParent(broomPivot.transform, false);
                gripFront.localPosition = new Vector3(0.01f, 0.03f, 0.18f);
                gripFront.localRotation = Quaternion.Euler(18f, -82f, 12f);

                var gripRear = new GameObject("BroomGripRear").transform;
                gripRear.SetParent(broomPivot.transform, false);
                gripRear.localPosition = new Vector3(-0.01f, 0.015f, -0.27f);
                gripRear.localRotation = Quaternion.Euler(14f, -96f, -10f);

                var lookAhead = new GameObject("BroomLookTarget").transform;
                lookAhead.SetParent(broomPivot.transform, false);
                lookAhead.localPosition = new Vector3(0f, 0.56f, 4.5f);

                if (handIK != null)
                {
                    handIK.BroomGripFront = gripFront;
                    handIK.BroomGripRear = gripRear;
                    handIK.LookTarget = lookAhead;
                }

                AddWarmPointLight(broomPivot.transform, "WitchLanternGlow", new Vector3(0f, -0.05f, 0.88f), ParseHex("#C2F4FF"), 1.35f, 7.5f);
                broomTransform = broomPivot.transform;
            }

            var broomVfx = AddParticleEffect(playerRoot.transform, "VFX_BroomMagicSparkles", new Vector3(0f, 0.72f, -0.55f),
                ParseHex("#6CE0FF"), ParseHex("#FFE490"), 0.16f, 1.4f, 48f, 0.25f, 0.85f, gravity: 0.02f, startOnAwake: true);
            var dashVfx = AddParticleEffect(playerRoot.transform, "VFX_ArcaneDashBurst", new Vector3(0f, 0.92f, -0.15f),
                ParseHex("#78ECFF"), ParseHex("#FFFFFF"), 0.26f, 5.2f, 0f, 0.35f, 0.42f, gravity: 0f, startOnAwake: false, burstCount: 34);
            var galeVfx = AddParticleEffect(playerRoot.transform, "VFX_ArcaneGaleRing", new Vector3(0f, 0.30f, 0f),
                ParseHex("#80F4FF"), ParseHex("#FFD478"), 0.28f, 5.8f, 0f, 0.80f, 0.62f, gravity: -0.22f, startOnAwake: false, burstCount: 40);

            var driver = playerRoot.AddComponent<WitchAnimatorDriver>();
            driver.Controller = controller;
            driver.ArmatureRoot = visualGo != null ? visualGo.transform : playerRoot.transform;
            driver.HumanoidAnimator = heroAnimator;
            driver.BroomHandIK = handIK;
            driver.MagicBroomTransform = broomTransform;
            driver.BroomSparkleVFX = broomVfx;
            driver.DashBurstVFX = dashVfx;
            driver.GaleBurstVFX = galeVfx;

            PrefabUtility.SaveAsPrefabAsset(playerRoot, $"{WitchPrefDir}/PF_WitchCourier_Player.prefab");

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.10f;
            cam.farClipPlane = 600f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var tpc = camGo.AddComponent<WitchThirdPersonCamera>();
            tpc.Target = controller;
            tpc.Distance = 4.3f;
            tpc.PivotOffset = new Vector3(0f, 1.42f, 0f);
            controller.CameraTransform = camGo.transform;
            tpc.SetLook(4f, 13f, 4.3f);

            questMgr.Player = controller;

            ConfigureWitchAudioImportSettings();

            var sysGo = new GameObject("WitchCourier_Systems");
            var audioDir = sysGo.AddComponent<WitchAudioDirector>();
            audioDir.Player = controller;
            audioDir.QuestManager = questMgr;
            audioDir.BgmTracks = new[]
            {
                LoadAudio("BGM_WitchTown_MinstrelTwilight.mp3"),
                LoadAudio("BGM_WitchFlight_WhistlingWinds.ogg"),
                LoadAudio("BGM_WitchPlaza_VillageFete.ogg"),
                LoadAudio("BGM_WitchRiver_TwilightFlow.ogg"),
            };
            audioDir.BgmTrackNames = new[]
            {
                "Minstrel Twilight Waltz (PeriTune)",
                "Whistling Winds Flight (PeriTune)",
                "Village Fete Folk (PeriTune)",
                "Twilight River Flow (PeriTune)",
            };
            audioDir.RainAmbienceLoop = LoadAudio("AMB_Witch_TwilightRiverBreeze.ogg");
            audioDir.FootstepCobbleClips = new[]
            {
                LoadAudio("SFX_Witch_Step_01.ogg"),
                LoadAudio("SFX_Witch_Step_02.ogg"),
                LoadAudio("SFX_Witch_Step_03.ogg"),
            };
            audioDir.JumpMagicClip = LoadAudio("SFX_Witch_JumpHop.ogg");
            audioDir.LandImpactClip = LoadAudio("SFX_Witch_LandSoft.ogg");
            audioDir.SlideSteamClip = LoadAudio("SFX_Witch_Slide.ogg");
            audioDir.WallRunLatchClip = LoadAudio("SFX_Witch_Step_02.ogg");
            audioDir.DashWhooshClip = LoadAudio("SFX_Witch_ArcaneDash.ogg");
            audioDir.BroomMountClip = LoadAudio("SFX_Witch_BroomMount.ogg");
            audioDir.GaleBoostClip = LoadAudio("SFX_Witch_BroomMount.ogg");
            audioDir.ParcelHarpClip = LoadAudio("SFX_Witch_ParcelCollect.ogg");
            audioDir.BigBenCheckpointClip = LoadAudio("SFX_Witch_ParcelCollect.ogg");
            audioDir.GoalFanfareClip = LoadAudio("SFX_Witch_QuestComplete.ogg");

            var hud = sysGo.AddComponent<WitchGenshinHUD>();
            hud.Player = controller;
            hud.QuestManager = questMgr;
            hud.AudioDirector = audioDir;
            sysGo.AddComponent<WitchPauseMenu>();

            AuditSceneGeometry(townRoot);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[WitchAcropolisSceneBuilder] Built v5 Commercial-Polish Unified 2K-PBR Hillside & River Metropolis at {ScenePath}!");

            CaptureUnifiedHillsideShowcase(cam, playerRoot.transform, heroAnimator, animClips);
        }

        private static void AuditSceneGeometry(Transform townRoot)
        {
            int buildingCount = 0;
            int floatingBuildings = 0;
            int plazaBuildingOverlaps = 0;
            var buildingRects = new List<(string name, Bounds b)>();
            var plazaRects = new List<(string name, Bounds b)>();

            foreach (Transform t in townRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.StartsWith("PF_DP_House_") || n.StartsWith("PF_DP_ClockTower_") || n.StartsWith("PF_DP_BoilerFactory_"))
                {
                    var rends = t.GetComponentsInChildren<Renderer>(true);
                    if (rends.Length == 0) continue;
                    Bounds wb = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) wb.Encapsulate(rends[i].bounds);
                    buildingCount++;
                    buildingRects.Add((n, wb));
                    float groundAtCenter = EvaluateTerrainHeight(t.position.x, t.position.z);
                    if (wb.min.y > groundAtCenter + 0.55f)
                    {
                        floatingBuildings++;
                        Debug.LogWarning($"[GeometryAudit] Floating building detected: {n} at {t.position}, minY={wb.min.y:F2}, terrainY={groundAtCenter:F2}");
                    }
                }
                else if (n.StartsWith("PF_DP_CobblePlaza_"))
                {
                    var rends = t.GetComponentsInChildren<Renderer>(true);
                    if (rends.Length == 0) continue;
                    Bounds pb = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) pb.Encapsulate(rends[i].bounds);
                    plazaRects.Add((n, pb));
                }
            }

            foreach (var p in plazaRects)
            {
                foreach (var b in buildingRects)
                {
                    if (Mathf.Abs(p.b.center.y - b.b.min.y) > 2.0f) continue;
                    bool xOverlap = p.b.min.x + 0.25f < b.b.max.x && p.b.max.x - 0.25f > b.b.min.x;
                    bool zOverlap = p.b.min.z + 0.25f < b.b.max.z && p.b.max.z - 0.25f > b.b.min.z;
                    if (xOverlap && zOverlap)
                    {
                        plazaBuildingOverlaps++;
                        Debug.LogWarning($"[GeometryAudit] Plaza-Building overlap: {p.name} at {p.b.center} intersects {b.name} at {b.b.center}");
                    }
                }
            }
            // Verify ALL 9 Grand Stone Staircases are 100% open & unobstructed from bottom to top!
            Physics.SyncTransforms();
            int blockedStaircases = 0;
            var stairChecks = new (string label, Vector3 foot, Vector3 top, Vector3 lateral)[]
            {
                ("WestStair_N",     new Vector3(-26.0f, 1.3f,  8.0f), new Vector3(-34.2f, 5.3f,  8.0f), Vector3.forward),
                ("WestStair_S",     new Vector3(-26.0f, 1.3f,-16.0f), new Vector3(-34.2f, 5.3f,-16.0f), Vector3.forward),
                ("NorthT1Stair_C",  new Vector3(  0.0f, 1.3f, 94.0f), new Vector3(  0.0f, 5.3f,102.2f), Vector3.right),
                ("NorthT1Stair_W",  new Vector3(-24.0f, 1.3f, 94.0f), new Vector3(-24.0f, 5.3f,102.2f), Vector3.right),
                ("NorthT1Stair_E",  new Vector3( 24.0f, 1.3f, 94.0f), new Vector3( 24.0f, 5.3f,102.2f), Vector3.right),
                ("NorthT2Stair_L",  new Vector3( -8.0f, 5.3f,122.0f), new Vector3( -8.0f, 9.3f,130.2f), Vector3.right),
                ("NorthT2Stair_R",  new Vector3(  8.0f, 5.3f,122.0f), new Vector3(  8.0f, 9.3f,130.2f), Vector3.right),
                ("EastStair_N",     new Vector3( 62.0f, 1.3f, 16.0f), new Vector3( 70.2f, 5.3f, 16.0f), Vector3.forward),
                ("EastStair_S",     new Vector3( 62.0f, 1.3f,-16.0f), new Vector3( 70.2f, 5.3f,-16.0f), Vector3.forward),
            };
            foreach (var sc in stairChecks)
            {
                bool blocked = false;
                foreach (float lat in new[] { -1.6f, 0f, 1.6f })
                {
                    Vector3 a = sc.foot + sc.lateral * lat;
                    Vector3 b = sc.top + sc.lateral * lat;
                    Vector3 dir = b - a;
                    float dist = dir.magnitude;
                    if (Physics.Raycast(a, dir / dist, out var hit, dist))
                    {
                        blocked = true;
                        Debug.LogWarning($"[GeometryAudit] Blocked staircase {sc.label} (lat={lat:F1}): hit '{hit.collider.name}' at {hit.point}");
                        break;
                    }
                }
                if (blocked) blockedStaircases++;
            }

            Debug.Log($"[GeometryAudit] Checked {buildingCount} buildings, {plazaRects.Count} plaza medallions & {stairChecks.Length} staircases: floatingBuildings={floatingBuildings}, plazaBuildingOverlaps={plazaBuildingOverlaps}, blockedStaircases={blockedStaircases}");
        }

        // =========================================================================
        // HIGH-RES SCULPTED 3-TIER HILLSIDE & RIVER VALLEY TERRAIN GENERATOR
        // =========================================================================
        private static float SmoothStep01(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static float EvaluateTerrainHeight(float x, float z)
        {
            // 1. Base City Elevation Tiers — transitions occur TIGHTLY INSIDE each 2.93m-thick Retaining Wall
            //    so the flat terrace deck sits flush with the top stone cap (ZERO ditches behind walls & ZERO exposed cliffs!)
            float h = 0f;

            // Tier 1 West Clocktower & Atelier Hilltop (Y = +4.0m tucked strictly behind stone walls X=-32, Z=48, Z=-44)
            float westMask = SmoothStep01(-32.0f, -33.4f, x)
                           * SmoothStep01(48.0f, 46.6f, z)
                           * SmoothStep01(-44.0f, -42.6f, z);
            h = Mathf.Max(h, 4.0f * westMask);

            // Tier 1 North Mid-Hill Riverview Terrace (Y = +4.0m tucked strictly behind walls Z=100, X=-72, X=+72)
            float northT1 = SmoothStep01(100.0f, 101.4f, z)
                          * SmoothStep01(-72.0f, -70.6f, x)
                          * SmoothStep01(72.0f, 70.6f, x);
            h = Mathf.Max(h, 4.0f * northT1);

            // Tier 2 Upper Acropolis Grand Citadel Hilltop (Y = +8.0m tucked strictly inside 4 walls Z=128..172, X=-48..+48)
            float northT2 = SmoothStep01(128.0f, 129.4f, z)
                          * SmoothStep01(-48.0f, -46.6f, x)
                          * SmoothStep01(48.0f, 46.6f, x)
                          * SmoothStep01(172.0f, 170.6f, z);
            h = Mathf.Max(h, 8.0f * northT2);

            // Tier 1 East Boiler Ridge (Y = +4.0m tucked strictly behind walls X=68, Z=48, Z=-44)
            float eastMask = SmoothStep01(68.0f, 69.4f, x)
                           * SmoothStep01(48.0f, 46.6f, z)
                           * SmoothStep01(-44.0f, -42.6f, z);
            h = Mathf.Max(h, 4.0f * eastMask);

            // 2. Natural Organic Rolling Twilight Hills framing the entire outer valley perimeter!
            //    Starts cleanly right outside the side retaining walls (|x| > 72, z > 172, z < -46) so hills hug the bastions!
            float outerX = Mathf.Max(0f, Mathf.Abs(x) - 73f);
            float outerN = Mathf.Max(0f, z - 172f);
            float outerS = Mathf.Max(0f, -46f - z);
            float outerDist = Mathf.Sqrt(outerX * outerX + outerN * outerN + outerS * outerS);
            if (outerDist > 0.01f)
            {
                float hillFactor = SmoothStep01(0f, 82f, outerDist);
                float undulation = 0.65f + 0.35f * Mathf.Sin(x * 0.042f + 0.7f) * Mathf.Cos(z * 0.038f - 0.5f)
                                 + 0.18f * Mathf.Sin((x + z) * 0.07f);
                // Smoothly open up the river valley pass (Z = 42..94) outside the city!
                float riverCorridor = SmoothStep01(34f, 54f, z) * SmoothStep01(104f, 82f, z);
                float valleyAtten = 1f - 0.92f * riverCorridor;
                // Smooth base elevation rising gently from 4m behind side walls up to +24m rolling hills
                h += hillFactor * 22.0f * undulation * valleyAtten;
            }

            // 3. Depress terrain gently (-0.28m) strictly beneath Main Boulevard CobbleRoad_8m (|x| < 5.0)
            //    so there is ZERO coplanar Road-vs-Terrain Z-fighting anywhere along the boulevard!
            bool onMainRoadZ = (z >= -48f && z <= 52f) || (z >= 83f && z <= 96f);
            if (onMainRoadZ && h < 0.25f)
            {
                float roadMask = 1f - SmoothStep01(4.7f, 5.6f, Mathf.Abs(x));
                h -= 0.28f * roadMask;
            }

            // 4. Carve Deep Shimmering Grand River Valley (Z = 54..82) & East Canal (X = 42..58, Z < 54)!
            float bankSpread = Mathf.Lerp(1.6f, 16.0f, SmoothStep01(78f, 118f, Mathf.Abs(x)));
            float riverDepth = SmoothStep01(54.0f - bankSpread * 0.5f, 54.0f + bankSpread * 0.5f, z)
                             * SmoothStep01(82.0f + bankSpread * 0.5f, 82.0f - bankSpread * 0.5f, z);
            float canalDepth = SmoothStep01(41.2f, 42.8f, x) * SmoothStep01(58.8f, 57.2f, x) * SmoothStep01(55.5f, 52.5f, z);
            float waterCarve = Mathf.Max(riverDepth, canalDepth);
            if (waterCarve > 0.001f)
                h = Mathf.Lerp(h, -5.8f, waterCarve);

            return h;
        }

        private static Mesh _terrainMainMeshAsset;

        private static void BuildSculptedHillsideTerrain(Transform parent, Material terrainMat)
        {
            // High-resolution 240x240 sculpted valley mesh (1.66m vertex precision!) for razor-tight retaining-wall fit!
            const int N = 240;
            const float minX = -200f, maxX = 200f;
            const float minZ = -130f, maxZ = 250f;

            var verts = new Vector3[(N + 1) * (N + 1)];
            var cols = new Color[(N + 1) * (N + 1)];
            var uvs = new Vector2[(N + 1) * (N + 1)];
            var tris = new int[N * N * 6];

            for (int iz = 0; iz <= N; iz++)
            {
                float vz = iz / (float)N;
                float z = Mathf.Lerp(minZ, maxZ, vz);
                for (int ix = 0; ix <= N; ix++)
                {
                    float vx = ix / (float)N;
                    float x = Mathf.Lerp(minX, maxX, vx);
                    float y = EvaluateTerrainHeight(x, z);
                    int idx = iz * (N + 1) + ix;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(vx, vz);

                    // Vertex Color R = City Cobblestone Mask (1 inside built districts, 0 on rolling outer mossy hills!)
                    float cityX = 1f - SmoothStep01(74f, 96f, Mathf.Abs(x));
                    float cityN = 1f - SmoothStep01(160f, 176f, z);
                    float cityS = 1f - SmoothStep01(-42f, -56f, z);
                    float cityMask = cityX * cityN * cityS;
                    float riverStone = y < -1.0f ? 1f : 0f;
                    cols[idx] = new Color(cityMask, riverStone, 0f, 1f);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < N; iz++)
            {
                for (int ix = 0; ix < N; ix++)
                {
                    int v00 = iz * (N + 1) + ix;
                    int v10 = v00 + 1;
                    int v01 = v00 + (N + 1);
                    int v11 = v01 + 1;
                    tris[ti++] = v00; tris[ti++] = v01; tris[ti++] = v11;
                    tris[ti++] = v00; tris[ti++] = v11; tris[ti++] = v10;
                }
            }

            var mesh = new Mesh { name = "MS_Acropolis_HillsideTerrain", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            string meshPath = $"{WitchArtDir}/MS_Acropolis_HillsideTerrain.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
                AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            _terrainMainMeshAsset = mesh;

            var go = new GameObject("Acropolis_SculptedHillsideTerrain");
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = terrainMat;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
        }

        private static void CaptureUnifiedHillsideShowcase(Camera cam, Transform player, Animator heroAnim, Dictionary<string, AnimationClip> clips)
        {
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "UnityShowcase");
            Directory.CreateDirectory(outDir);

            Vector3 origPlayerPos = player.position;
            Quaternion origPlayerRot = player.rotation;
            Vector3 origCamPos = cam.transform.position;
            Quaternion origCamRot = cam.transform.rotation;
            float origFov = cam.fieldOfView;

            if (heroAnim != null && clips != null)
            {
                if (clips.TryGetValue("Witch_RelaxedIdle_Loop", out var relaxedIdle) && relaxedIdle != null)
                    relaxedIdle.SampleAnimation(heroAnim.gameObject, 0.25f);
                else if (clips.TryGetValue("Idle_Loop", out var idleClip) && idleClip != null)
                    idleClip.SampleAnimation(heroAnim.gameObject, 0.25f);
            }

            RenderShot(cam, new Vector3(-1.6f, 2.25f, -19.2f), new Vector3(-0.4f, 2.4f, 6.0f), null);

            // Shot 1: Unified 2K PBR River Water + Triple-Arch Stone Bridge + Tiered Hillside Staircases + Twin-Clocktower Hilltop Citadel!
            cam.fieldOfView = 56f;
            RenderShot(cam, new Vector3(-40f, 13.5f, 45f), new Vector3(4f, 9.5f, 118f), Path.Combine(outDir, "v4_01_river_bridges_hilltop_citadel.png"));

            // Shot 2: Close-Up on Glossy Normal-Mapped Twilight River Water, Lantern Riverboat & Stone Bridge Reflections!
            cam.fieldOfView = 54f;
            RenderShot(cam, new Vector3(-24f, 4.2f, 54f), new Vector3(14f, -1.5f, 74f), Path.Combine(outDir, "v4_02_normal_water_reflections.png"));

            // Shot 3: West +4m Clocktower Hillside Terrace & Walkable Grand Stone Staircase rising from Fountain Plaza!
            cam.fieldOfView = 58f;
            RenderShot(cam, new Vector3(-16.0f, 4.4f, -3.5f), new Vector3(-40f, 8.2f, 12f), Path.Combine(outDir, "v4_03_west_hill_stairs_terrace.png"));

            // Shot 4: Wide Aerial Panorama of the Unified 3-Tier Gothic Hillside Metropolis & Rolling Twilight Hills!
            cam.fieldOfView = 60f;
            RenderShot(cam, new Vector3(76f, 54f, -16f), new Vector3(-6f, 7f, 82f), Path.Combine(outDir, "v4_04_unified_hillside_panorama.png"));

            // Shot 5 (Diagnostic — replicates User Screenshot 4): Low-Angle Under East Canal Viaduct verifying deep stone piers & masonry quay walls!
            cam.fieldOfView = 60f;
            RenderShot(cam, new Vector3(50f, -1.5f, 18f), new Vector3(50f, -0.5f, 48f), Path.Combine(outDir, "v5_05_under_viaduct_canal_piers.png"));

            // Shot 6 (Diagnostic — replicates User Screenshots 1-3): North Terrace Wall, Bastion Corner & Zero-Z-Fight Cobblestone Deck!
            cam.fieldOfView = 58f;
            RenderShot(cam, new Vector3(-84f, 14f, 108f), new Vector3(-42f, 5.0f, 114f), Path.Combine(outDir, "v5_06_terrace_sidewall_and_plaza.png"));

            // Shot 7 (v6 Diagnostic): Continuous Elevated 999 Viaduct Rails + Clean Unobstructed Canal Bridge Underside!
            cam.fieldOfView = 58f;
            RenderShot(cam, new Vector3(50f, -1.0f, 2.0f), new Vector3(50f, 0.4f, 22.0f), Path.Combine(outDir, "v6_01_clean_canal_bridge.png"));
            RenderShot(cam, new Vector3(-28f, 14.5f, 27.5f), new Vector3(18f, 8.8f, 32.0f), Path.Combine(outDir, "v6_02_continuous_viaduct_rails.png"));

            // Shot 8-10 (v7 Diagnostic): Direct front views up ALL formerly blocked staircase tiers verifying 100% open walkable steps!
            cam.fieldOfView = 58f;
            RenderShot(cam, new Vector3(0f, 3.1f, 87.0f), new Vector3(0f, 5.2f, 108.0f), Path.Combine(outDir, "v7_01_north_stairs_unblocked.png"));
            RenderShot(cam, new Vector3(0f, 7.6f, 114.5f), new Vector3(0f, 9.2f, 138.0f), Path.Combine(outDir, "v7_02_citadel_stairs_unblocked.png"));
            RenderShot(cam, new Vector3(57.2f, 3.2f, 16.0f), new Vector3(74.0f, 5.0f, 16.0f), Path.Combine(outDir, "v7_03_east_ridge_stairs_unblocked.png"));

            player.position = origPlayerPos;
            player.rotation = origPlayerRot;
            cam.transform.position = origCamPos;
            cam.transform.rotation = origCamRot;
            cam.fieldOfView = origFov;
            Debug.Log($"[WitchAcropolisSceneBuilder] Saved v7 Unified Hillside Metropolis & Unblocked Staircase URP screenshots to {outDir}");
        }

        private static void RenderShot(Camera cam, Vector3 camPos, Vector3 lookTarget, string pngPath)
        {
            const int W = 1600;
            const int H = 900;
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.LookRotation((lookTarget - camPos).normalized, Vector3.up);
            cam.allowHDR = true;

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();

            if (!string.IsNullOrEmpty(pngPath))
            {
                RenderTexture prev = RenderTexture.active;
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

        private static Dictionary<string, Material> LoadOriginalDieselpunkMaterials()
        {
            var d = new Dictionary<string, Material>();
            string[] names =
            {
                "MAT_DP_AntiqueBrass", "MAT_DP_ArcaneGlow", "MAT_DP_AutumnFoliage", "MAT_DP_CharcoalIron",
                "MAT_DP_Coal", "MAT_DP_Cobblestone", "MAT_DP_DarkGlass", "MAT_DP_DarkTimber",
                "MAT_DP_DeepBurgundy", "MAT_DP_DirtyBeigeStone", "MAT_DP_GunmetalSlate", "MAT_DP_PineFoliage",
                "MAT_DP_RustBrown", "MAT_DP_RustedSteel", "MAT_DP_SlateRoof", "MAT_DP_WarmGaslight"
            };
            foreach (var n in names)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/{n}.mat");
                if (m != null) d[n] = m;
            }
            return d;
        }

        private static Dictionary<string, GameObject> ConfigureUnifiedBridgeAndBoatModels(Dictionary<string, Material> dpMats)
        {
            var dict = new Dictionary<string, GameObject>();
            string[] names =
            {
                "SM_DP_GrandRiverBridge_32m",
                "SM_DP_IronFootbridge_24m",
                "SM_DP_CanalBridge_18m",
                "SM_DP_CanalBoat_Steamboat",
            };
            foreach (var n in names)
            {
                string fbxPath = $"{DpExpModelDir}/{n}.fbx";
                var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (imp != null)
                {
                    imp.animationType = ModelImporterAnimationType.None;
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    foreach (var kv in dpMats)
                    {
                        if (kv.Value != null)
                            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                    }
                    imp.SaveAndReimport();
                }
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (go != null) dict[n] = go;
            }
            return dict;
        }

        private static Material CreateHillsideTerrainMaterial(Dictionary<string, Material> dpMats)
        {
            string matPath = $"{WitchMatDir}/MAT_Acropolis_HillsideTerrain.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var sh = Shader.Find("WitchCourier/AcropolisHillsideTerrain_URP") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;

            if (dpMats.TryGetValue("MAT_DP_Cobblestone", out var cob) && cob != null)
            {
                if (cob.HasProperty("_BaseMap") && mat.HasProperty("_CobbleMap")) mat.SetTexture("_CobbleMap", cob.GetTexture("_BaseMap"));
                if (cob.HasProperty("_BumpMap") && mat.HasProperty("_CobbleBump")) mat.SetTexture("_CobbleBump", cob.GetTexture("_BumpMap"));
            }
            if (dpMats.TryGetValue("MAT_DP_DirtyBeigeStone", out var st) && st != null)
            {
                if (st.HasProperty("_BaseMap") && mat.HasProperty("_StoneMap")) mat.SetTexture("_StoneMap", st.GetTexture("_BaseMap"));
                if (st.HasProperty("_BumpMap") && mat.HasProperty("_StoneBump")) mat.SetTexture("_StoneBump", st.GetTexture("_BumpMap"));
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateNormalMappedRiverWaterMaterial()
        {
            string normPath = $"{WitchArtDir}/Textures/TX_Acropolis_WaterNormal_512.png";
            var nti = AssetImporter.GetAtPath(normPath) as TextureImporter;
            if (nti != null)
            {
                nti.textureType = TextureImporterType.NormalMap;
                nti.wrapMode = TextureWrapMode.Repeat;
                nti.filterMode = FilterMode.Trilinear;
                nti.anisoLevel = 8;
                nti.SaveAndReimport();
            }
            string foamPath = $"{WitchArtDir}/Textures/TX_Acropolis_WaterFoam_512.png";
            var fti = AssetImporter.GetAtPath(foamPath) as TextureImporter;
            if (fti != null)
            {
                fti.textureType = TextureImporterType.Default;
                fti.sRGBTexture = false;
                fti.wrapMode = TextureWrapMode.Repeat;
                fti.SaveAndReimport();
            }

            string matPath = $"{WitchMatDir}/MAT_Acropolis_RiverWater.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var sh = Shader.Find("WitchCourier/AcropolisRiverWater_URP") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;

            var normTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
            var foamTex = AssetDatabase.LoadAssetAtPath<Texture2D>(foamPath);
            if (normTex != null && mat.HasProperty("_NormalMap")) mat.SetTexture("_NormalMap", normTex);
            if (foamTex != null && mat.HasProperty("_FoamMap")) mat.SetTexture("_FoamMap", foamTex);
            if (mat.HasProperty("_NormalStrength")) mat.SetFloat("_NormalStrength", 0.26f);
            if (mat.HasProperty("_NormalScale1")) mat.SetFloat("_NormalScale1", 0.044f);
            if (mat.HasProperty("_NormalScale2")) mat.SetFloat("_NormalScale2", 0.115f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.95f);
            if (mat.HasProperty("_FresnelPower")) mat.SetFloat("_FresnelPower", 2.6f);
            if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", new Color(0.055f, 0.138f, 0.225f, 0.96f));
            if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", new Color(0.115f, 0.275f, 0.345f, 0.88f));
            if (mat.HasProperty("_SkyHorizonColor")) mat.SetColor("_SkyHorizonColor", new Color(0.58f, 0.36f, 0.36f, 1f));
            if (mat.HasProperty("_SkyMidColor")) mat.SetColor("_SkyMidColor", new Color(0.24f, 0.22f, 0.40f, 1f));
            if (mat.HasProperty("_SkyZenithColor")) mat.SetColor("_SkyZenithColor", new Color(0.09f, 0.15f, 0.28f, 1f));
            if (mat.HasProperty("_LampReflColor")) mat.SetColor("_LampReflColor", new Color(1.0f, 0.72f, 0.34f, 1f));
            if (mat.HasProperty("_FlowSpeed")) mat.SetVector("_FlowSpeed", new Vector4(0.032f, 0.006f, -0.016f, 0.022f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject PlaceExpansionModel(Dictionary<string, GameObject> models, string key, Transform parent,
            Vector3 localPos, float yawDeg, bool addMeshCollider)
        {
            if (!models.TryGetValue(key, out var pf) || pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            if (addMeshCollider)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
            return go;
        }

        private static void SpawnRiverBoat(Dictionary<string, GameObject> models, Transform parent, string name,
            Vector3 ptA, Vector3 ptB, float speed)
        {
            var boat = PlaceExpansionModel(models, "SM_DP_CanalBoat_Steamboat", parent, ptA, 0f, addMeshCollider: false);
            if (boat == null) return;
            boat.name = name;
            AddKinematicBoxCollider(boat, new Vector3(0f, 0.7f, 0f), new Vector3(2.8f, 1.8f, 9.2f));
            AddWarmPointLight(boat.transform, "BoatLantern", new Vector3(0f, 2.0f, 4.3f), ParseHex("#FFD480"), 9.0f, 18f);
            var mover = boat.AddComponent<FloatingRiverBoat>();
            mover.PointA = ptA;
            mover.PointB = ptB;
            mover.Speed = speed;
        }

        private static GameObject CreateQuayBorder(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            // Generate a persistent world-meter UV-mapped stone masonry box mesh (0.25 UV/m matching all 2K PBR Dieselpunk prefabs, ZERO stretched bricks!)
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            const float uvS = 0.25f;
            var verts = new Vector3[]
            {
                // +Z (North)
                new Vector3(-hx,-hy, hz), new Vector3( hx,-hy, hz), new Vector3( hx, hy, hz), new Vector3(-hx, hy, hz),
                // -Z (South)
                new Vector3( hx,-hy,-hz), new Vector3(-hx,-hy,-hz), new Vector3(-hx, hy,-hz), new Vector3( hx, hy,-hz),
                // +X (East)
                new Vector3( hx,-hy, hz), new Vector3( hx,-hy,-hz), new Vector3( hx, hy,-hz), new Vector3( hx, hy, hz),
                // -X (West)
                new Vector3(-hx,-hy,-hz), new Vector3(-hx,-hy, hz), new Vector3(-hx, hy, hz), new Vector3(-hx, hy,-hz),
                // +Y (Top)
                new Vector3(-hx, hy, hz), new Vector3( hx, hy, hz), new Vector3( hx, hy,-hz), new Vector3(-hx, hy,-hz),
                // -Y (Bottom)
                new Vector3(-hx,-hy,-hz), new Vector3( hx,-hy,-hz), new Vector3( hx,-hy, hz), new Vector3(-hx,-hy, hz),
            };
            var norms = new Vector3[]
            {
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.back,    Vector3.back,    Vector3.back,    Vector3.back,
                Vector3.right,   Vector3.right,   Vector3.right,   Vector3.right,
                Vector3.left,    Vector3.left,    Vector3.left,    Vector3.left,
                Vector3.up,      Vector3.up,      Vector3.up,      Vector3.up,
                Vector3.down,    Vector3.down,    Vector3.down,    Vector3.down,
            };
            var uvs = new Vector2[]
            {
                new Vector2(0,0), new Vector2(size.x*uvS,0), new Vector2(size.x*uvS,size.y*uvS), new Vector2(0,size.y*uvS),
                new Vector2(0,0), new Vector2(size.x*uvS,0), new Vector2(size.x*uvS,size.y*uvS), new Vector2(0,size.y*uvS),
                new Vector2(0,0), new Vector2(size.z*uvS,0), new Vector2(size.z*uvS,size.y*uvS), new Vector2(0,size.y*uvS),
                new Vector2(0,0), new Vector2(size.z*uvS,0), new Vector2(size.z*uvS,size.y*uvS), new Vector2(0,size.y*uvS),
                new Vector2(0,0), new Vector2(size.x*uvS,0), new Vector2(size.x*uvS,size.z*uvS), new Vector2(0,size.z*uvS),
                new Vector2(0,0), new Vector2(size.x*uvS,0), new Vector2(size.x*uvS,size.z*uvS), new Vector2(0,size.z*uvS),
            };
            var tris = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int vi = f * 4;
                int ti = f * 6;
                tris[ti] = vi; tris[ti + 1] = vi + 1; tris[ti + 2] = vi + 2;
                tris[ti + 3] = vi; tris[ti + 4] = vi + 2; tris[ti + 5] = vi + 3;
            }
            var mesh = new Mesh { name = $"MS_{name}" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (_terrainMainMeshAsset != null)
                AssetDatabase.AddObjectToAsset(mesh, _terrainMainMeshAsset);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            return go;
        }

        private static void CreateWaterPlane(Transform parent, string name, Vector3 pos, Vector3 scale, Material waterMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale.x * 0.1f, 1f, scale.z * 0.1f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (waterMat != null) go.GetComponent<Renderer>().sharedMaterial = waterMat;
        }

        private static Dictionary<string, Material> CreateWitchHeroAndPropMaterials()
        {
            var celShader = Shader.Find("WitchCourier/GenshinCelOutline_URP") ?? Shader.Find("Universal Render Pipeline/Lit");
            var overlayShader = Shader.Find("WitchCourier/GenshinAnimeOverlay_URP") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var d = new Dictionary<string, Material>();

            string manifestPath = Path.Combine(Directory.GetCurrentDirectory(), WitchVroidTexDir, "vroid_materials_manifest.json");
            if (File.Exists(manifestPath))
            {
                string rawJson = File.ReadAllText(manifestPath);
                var wrapper = JsonUtility.FromJson<VroidMatManifestWrapper>("{\"items\":" + rawJson + "}");
                if (wrapper != null && wrapper.items != null)
                {
                    foreach (var entry in wrapper.items)
                    {
                        Texture2D tex = null;
                        if (!string.IsNullOrEmpty(entry.textureFile))
                        {
                            string tPath = $"{WitchVroidTexDir}/{entry.textureFile}";
                            var ti = AssetImporter.GetAtPath(tPath) as TextureImporter;
                            if (ti != null && !ti.alphaIsTransparency)
                            {
                                ti.alphaIsTransparency = true; ti.sRGBTexture = true; ti.maxTextureSize = 2048;
                                ti.SaveAndReimport();
                            }
                            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tPath);
                        }

                        Color baseCol = ArrToColor(entry.vrmColor, Color.white);
                        Color shadeCol = ArrToColor(entry.vrmShadeColor, new Color(0.85f, 0.78f, 0.85f, 1f));
                        string matName = $"MAT_VRoid_{entry.name}";
                        string matAssetPath = $"{WitchMatDir}/{matName}.mat";

                        bool isTransparentOverlay = entry.alphaMode == "BLEND";
                        bool isAlphaMask = entry.alphaMode == "MASK";
                        bool isFaceOrEye = entry.name.Contains("Face") || entry.name.Contains("Eye");
                        bool isHair = entry.name.Contains("Hair");

                        Material m = AssetDatabase.LoadAssetAtPath<Material>(matAssetPath);
                        if (isTransparentOverlay)
                        {
                            if (m == null) { m = new Material(overlayShader); AssetDatabase.CreateAsset(m, matAssetPath); }
                            else m.shader = overlayShader;
                            if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
                            if (m.HasProperty("_Brightness")) m.SetFloat("_Brightness", entry.name.Contains("Highlight") ? 1.15f : 0.96f);
                            m.renderQueue = entry.name.Contains("Eyelash") ? 3050 : (entry.name.Contains("HairBack") ? 2950 : 3000);
                        }
                        else
                        {
                            if (m == null) { m = new Material(celShader); AssetDatabase.CreateAsset(m, matAssetPath); }
                            else m.shader = celShader;
                            if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", entry.name.Contains("Face_00_SKIN") ? new Color(0.95f, 0.94f, 0.94f, 1f) : baseCol);
                            if (m.HasProperty("_ShadeColor")) m.SetColor("_ShadeColor", shadeCol);
                            if (m.HasProperty("_FaceMode")) m.SetFloat("_FaceMode", isFaceOrEye ? 1.0f : 0.0f);
                            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", isAlphaMask ? 1.0f : 0.0f);
                            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", Mathf.Clamp(entry.alphaCutoff, 0.35f, 0.55f));
                            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", entry.doubleSided ? 0f : 2f);
                            if (m.HasProperty("_AmbientFill")) m.SetFloat("_AmbientFill", isFaceOrEye ? 0.84f : 0.74f);
                            if (m.HasProperty("_SpecStrength")) m.SetFloat("_SpecStrength", isHair ? 0.32f : (isFaceOrEye ? 0.0f : 0.18f));
                            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", isFaceOrEye ? 0.18f : 0.52f);
                            if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", ParseHex("#FFE4BA"));

                            float outlineW = 0f;
                            if (entry.name.Contains("Face_00_SKIN")) outlineW = 0.0010f;
                            else if (entry.name.Contains("Body_00_SKIN") || entry.name.Contains("Tops_") || entry.name.Contains("Shoes_")) outlineW = 0.0013f;
                            if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", outlineW);
                            if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", ParseHex("#4A2832"));
                            m.renderQueue = isAlphaMask ? 2450 : 2000;
                        }
                        EditorUtility.SetDirty(m);
                        d[entry.name] = m;
                    }
                }
            }

            d["MAT_WitchHat_Velvet"] = MakeCelMat(celShader, "MAT_WitchHat_Velvet", "#2D1E42", "#170E24", null, 0.25f, 0.62f, 0.0015f, Color.black, 0f, doubleSided: true);
            d["MAT_WitchHat_GoldTrim"] = MakeCelMat(celShader, "MAT_WitchHat_GoldTrim", "#F5CB62", "#9A742B", null, 1.10f, 0.85f, 0.0012f, Color.black, 0f, doubleSided: true);
            d["MAT_WitchHat_IvoryLining"] = MakeCelMat(celShader, "MAT_WitchHat_IvoryLining", "#FFF1DC", "#C8B2B8", null, 0.10f, 0.45f, 0.0010f, Color.black, 0f, doubleSided: true);
            d["MAT_WitchHat_RoseRibbon"] = MakeCelMat(celShader, "MAT_WitchHat_RoseRibbon", "#EC709B", "#8F3258", null, 0.35f, 0.65f, 0.0012f, Color.black, 0f, doubleSided: true);
            d["MAT_Witch_BroomWood"] = MakeCelMat(celShader, "MAT_Witch_BroomWood", "#4C2B1E", "#24130D", null, 0.35f, 0.55f, 0.0014f, Color.black, 0f);
            d["MAT_Witch_AntiqueBrass"] = MakeCelMat(celShader, "MAT_Witch_AntiqueBrass", "#F2C65E", "#8A6626", null, 1.15f, 0.90f, 0.0012f, Color.black, 0f);
            d["MAT_Witch_BroomStraw"] = MakeCelMat(celShader, "MAT_Witch_BroomStraw", "#E6C686", "#9A7D4D", null, 0.18f, 0.55f, 0.0012f, Color.black, 0f, doubleSided: true);
            d["MAT_Witch_BroomStrawDark"] = MakeCelMat(celShader, "MAT_Witch_BroomStrawDark", "#B89056", "#6D512C", null, 0.15f, 0.48f, 0.0010f, Color.black, 0f, doubleSided: true);
            d["MAT_Witch_BurgundyCape"] = MakeCelMat(celShader, "MAT_Witch_BurgundyCape", "#E6608B", "#7F284B", null, 0.30f, 0.65f, 0.0012f, Color.black, 0f, doubleSided: true);
            d["MAT_Witch_BroomLantern"] = MakeCelMat(celShader, "MAT_Witch_BroomLantern", "#C8FAFF", "#60C0E0", null, 0.60f, 0.90f, 0.0f, ParseHex("#72EEFF"), 3.6f);
            d["MAT_Witch_WaxSeal"] = MakeCelMat(celShader, "MAT_Witch_WaxSeal", "#C62834", "#5C1018", null, 0.55f, 0.55f, 0.0012f, Color.black, 0f);
            AssetDatabase.SaveAssets();
            return d;
        }

        private static Material MakeCelMat(Shader shader, string name, string baseHex, string shadeHex,
            Texture2D tex, float spec, float rim, float outlineW, Color emCol, float emStr, bool doubleSided = false)
        {
            string p = $"{WitchMatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
            else m.shader = shader;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", ParseHex(baseHex));
            if (m.HasProperty("_ShadeColor")) m.SetColor("_ShadeColor", ParseHex(shadeHex));
            if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_FaceMode")) m.SetFloat("_FaceMode", 0f);
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", doubleSided ? 0f : 2f);
            if (m.HasProperty("_AmbientFill")) m.SetFloat("_AmbientFill", 0.72f);
            if (m.HasProperty("_SpecStrength")) m.SetFloat("_SpecStrength", spec);
            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", rim);
            if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", ParseHex("#FFE4BA"));
            if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", outlineW);
            if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", ParseHex("#351C28"));
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emCol);
            if (m.HasProperty("_EmissionStrength")) m.SetFloat("_EmissionStrength", emStr);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject ConfigureVRoidHeroModel(Dictionary<string, Material> mats)
        {
            string fbxPath = $"{WitchArtDir}/Models/CH_WitchCourier_AnimeHero.fbx";
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importBlendShapes = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                foreach (var kv in mats)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        }

        private static GameObject ConfigureMagicBroomModel(Dictionary<string, Material> mats)
        {
            string fbxPath = $"{WitchArtDir}/Models/SM_Witch_MagicBroom.fbx";
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                foreach (var kv in mats)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        }

        private static Dictionary<string, AnimationClip> ConfigureSplitHumanoidClips()
        {
            var clips = new Dictionary<string, AnimationClip>();
            string[] animFiles =
            {
                $"{WitchArtDir}/Models/AN_WitchLocomotion_CC0.fbx",
                $"{WitchArtDir}/Models/AN_WitchCustomActions.fbx",
            };
            foreach (var animFbx in animFiles)
            {
                var importer = AssetImporter.GetAtPath(animFbx) as ModelImporter;
                if (importer != null)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.importAnimation = true;
                    importer.SaveAndReimport();

                    var defClips = importer.defaultClipAnimations;
                    if (defClips != null && defClips.Length > 0)
                    {
                        for (int i = 0; i < defClips.Length; i++)
                        {
                            var c = defClips[i];
                            bool isLoop = c.name.Contains("Loop") || c.name.Contains("Idle") || c.name.Contains("Walk")
                                       || c.name.Contains("Jog") || c.name.Contains("Sprint") || c.name.Contains("Crouch")
                                       || c.name.Contains("BroomRide");
                            c.loopTime = isLoop;
                            c.loopPose = isLoop;
                            c.lockRootRotation = true;
                            c.keepOriginalOrientation = true;
                            c.lockRootPositionXZ = true;
                            c.keepOriginalPositionXZ = true;
                            c.lockRootHeightY = true;
                            bool isBroomOrFall = c.name.Contains("BroomRide") || c.name.Contains("CuteFall");
                            c.keepOriginalPositionY = isBroomOrFall;
                            c.heightFromFeet = !isBroomOrFall;
                            defClips[i] = c;
                        }
                        importer.clipAnimations = defClips;
                        importer.SaveAndReimport();
                    }
                }
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(animFbx))
                {
                    if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                    {
                        string cleanName = ac.name.Contains("|") ? ac.name.Substring(ac.name.LastIndexOf('|') + 1) : ac.name;
                        clips[cleanName] = ac;
                        Debug.Log($"[WitchAcropolisSceneBuilder] Loaded Clean Humanoid Clip: '{cleanName}' from {Path.GetFileName(animFbx)} (len={ac.length:F2}s)");
                    }
                }
            }
            return clips;
        }

        private static AnimatorController BuildWitchHumanoidAnimatorController(Dictionary<string, AnimationClip> clips)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorControllerPath) != null)
                AssetDatabase.DeleteAsset(AnimatorControllerPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("VerticalVel", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("OnBroom", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Sliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Gale", AnimatorControllerParameterType.Trigger);

            var layers = ctrl.layers;
            layers[0].iKPass = true;
            ctrl.layers = layers;

            var sm = ctrl.layers[0].stateMachine;

            var locoState = sm.AddState("Locomotion", new Vector3(260, 40, 0));
            var tree = new BlendTree
            {
                name = "LocomotionTree",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            if (clips.TryGetValue("Witch_RelaxedIdle_Loop", out var cRelaxedIdle)) tree.AddChild(cRelaxedIdle, 0.0f);
            else if (clips.TryGetValue("Idle_Loop", out var cIdle)) tree.AddChild(cIdle, 0.0f);
            if (clips.TryGetValue("Walk_Loop", out var cWalk)) tree.AddChild(cWalk, 3.0f);
            if (clips.TryGetValue("Jog_Fwd_Loop", out var cJog)) tree.AddChild(cJog, 6.6f);
            if (clips.TryGetValue("Sprint_Loop", out var cSprint)) tree.AddChild(cSprint, 10.8f);
            locoState.motion = tree;
            sm.defaultState = locoState;

            var airState = sm.AddState("Airborne", new Vector3(540, 40, 0));
            if (clips.TryGetValue("Witch_CuteFall_Loop", out var cCuteFall)) airState.motion = cCuteFall;
            else if (clips.TryGetValue("Jump_Loop", out var cJumpLoop)) airState.motion = cJumpLoop;

            var broomState = sm.AddState("BroomRide", new Vector3(400, -100, 0));
            if (clips.TryGetValue("Witch_BroomRide_Loop", out var cBroom)) broomState.motion = cBroom;

            var slideState = sm.AddState("Slide", new Vector3(260, 180, 0));
            if (clips.TryGetValue("Crouch_Fwd_Loop", out var cSlide)) slideState.motion = cSlide;

            var dashState = sm.AddState("Dash", new Vector3(540, 180, 0));
            if (clips.TryGetValue("Witch_ArcaneDash_Lunge", out var cDashLunge)) dashState.motion = cDashLunge;
            dashState.speed = 1.85f;

            var galeState = sm.AddState("GaleCast", new Vector3(540, -180, 0));
            if (clips.TryGetValue("Spell_Simple_Shoot", out var cSpell)) galeState.motion = cSpell;
            galeState.speed = 1.35f;

            var toAir = locoState.AddTransition(airState);
            toAir.hasExitTime = false; toAir.duration = 0.10f;
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            var toGround = airState.AddTransition(locoState);
            toGround.hasExitTime = false; toGround.duration = 0.09f;
            toGround.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            toGround.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            var anyToBroom = sm.AddAnyStateTransition(broomState);
            anyToBroom.hasExitTime = false; anyToBroom.duration = 0.14f; anyToBroom.canTransitionToSelf = false;
            anyToBroom.AddCondition(AnimatorConditionMode.If, 0f, "OnBroom");

            var broomToLoco = broomState.AddTransition(locoState);
            broomToLoco.hasExitTime = false; broomToLoco.duration = 0.12f;
            broomToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");
            broomToLoco.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            var broomToAir = broomState.AddTransition(airState);
            broomToAir.hasExitTime = false; broomToAir.duration = 0.12f;
            broomToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");
            broomToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

            var locoToSlide = locoState.AddTransition(slideState);
            locoToSlide.hasExitTime = false; locoToSlide.duration = 0.09f;
            locoToSlide.AddCondition(AnimatorConditionMode.If, 0f, "Sliding");

            var slideToLoco = slideState.AddTransition(locoState);
            slideToLoco.hasExitTime = false; slideToLoco.duration = 0.10f;
            slideToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "Sliding");

            var anyToDash = sm.AddAnyStateTransition(dashState);
            anyToDash.hasExitTime = false; anyToDash.duration = 0.05f; anyToDash.canTransitionToSelf = false;
            anyToDash.AddCondition(AnimatorConditionMode.If, 0f, "Dash");
            anyToDash.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            var dashExit = dashState.AddTransition(locoState);
            dashExit.hasExitTime = true; dashExit.exitTime = 0.78f; dashExit.duration = 0.12f;

            var anyToGale = sm.AddAnyStateTransition(galeState);
            anyToGale.hasExitTime = false; anyToGale.duration = 0.07f; anyToGale.canTransitionToSelf = false;
            anyToGale.AddCondition(AnimatorConditionMode.If, 0f, "Gale");

            var galeExit = galeState.AddTransition(airState);
            galeExit.hasExitTime = true; galeExit.exitTime = 0.68f; galeExit.duration = 0.14f;

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static Material CreateTwilightSkyboxMaterial()
        {
            string texPath = $"{WitchArtDir}/Textures/TX_Twilight_MagicSky_2K.png";
            var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.maxTextureSize = 2048; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            var skyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            string matPath = $"{WitchMatDir}/MAT_Sky_AcropolisTwilight.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var sh = Shader.Find("Skybox/Panoramic") ?? Shader.Find("Skybox/Procedural");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;
            if (skyTex != null && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", skyTex);
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.18f);
            if (mat.HasProperty("_Rotation")) mat.SetFloat("_Rotation", 115f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateArcaneWindMaterial()
        {
            string matPath = $"{WitchMatDir}/MAT_VFX_ArcaneWindCurrent.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var sh = Shader.Find("WitchCourier/ArcaneWindCurrent_URP") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;
            if (mat.HasProperty("_MainColor")) mat.SetColor("_MainColor", ParseHex("#55D4FF"));
            if (mat.HasProperty("_SecondaryColor")) mat.SetColor("_SecondaryColor", ParseHex("#B8F2FF"));
            if (mat.HasProperty("_Opacity")) mat.SetFloat("_Opacity", 0.08f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateBeaconGlowMaterial()
        {
            string matPath = $"{WitchMatDir}/MAT_VFX_GoldenQuestBeacon.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var sh = Shader.Find("WitchCourier/ArcaneWindCurrent_URP") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;
            if (mat.HasProperty("_MainColor")) mat.SetColor("_MainColor", ParseHex("#FFCC55"));
            if (mat.HasProperty("_SecondaryColor")) mat.SetColor("_SecondaryColor", ParseHex("#FFE89C"));
            if (mat.HasProperty("_Opacity")) mat.SetFloat("_Opacity", 0.11f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            profile.components.Clear();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 0.94f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.62f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.65f;
            bloom.tint.overrideState = true; bloom.tint.value = ParseHex("#FFF2E2");

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true; tone.mode.value = TonemappingMode.ACES;

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.overrideState = true; colorAdj.postExposure.value = 0.16f;
            colorAdj.contrast.overrideState = true; colorAdj.contrast.value = 8f;
            colorAdj.saturation.overrideState = true; colorAdj.saturation.value = 12f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.18f;
            vig.smoothness.overrideState = true; vig.smoothness.value = 0.45f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static GameObject PlaceDpPrefab(string relPath, Transform parent, Vector3 pos, float yawDeg, bool addClimbCollider = false, bool addSolidBox = false)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{DpPrefDir}/{relPath}.prefab");
            if (pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            if (addClimbCollider && go.GetComponentInChildren<Collider>() == null)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
            else if (addSolidBox && go.GetComponentInChildren<Collider>() == null)
            {
                // Street trees & streetlamps use SLIM trunk/pole CapsuleColliders (NEVER giant 5m canopy boxes blocking sidewalks!)
                if (relPath.Contains("StreetTree"))
                {
                    var cap = go.AddComponent<CapsuleCollider>();
                    cap.radius = 0.52f;
                    cap.height = 3.8f;
                    cap.center = new Vector3(0f, 1.9f, 0f);
                }
                else if (relPath.Contains("VictorianLamp"))
                {
                    var cap = go.AddComponent<CapsuleCollider>();
                    cap.radius = 0.22f;
                    cap.height = 4.2f;
                    cap.center = new Vector3(0f, 2.1f, 0f);
                }
                else
                {
                    AddFittedBoxCollider(go);
                }
            }
            return go;
        }

        private static GameObject PlacePolyHavenModel(string slug, Transform parent, Vector3 pos, float yawDeg, float scale)
        {
            string folder = $"{PolyHavenDir}/{slug}";
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            var guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            if (guids.Length == 0) return null;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[0]));
            if (model == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = $"CC0_{slug}";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = Vector3.one * scale;
            AddFittedBoxCollider(go);
            return go;
        }

        private static void StripAllColliders(GameObject go)
        {
            if (go == null) return;
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
        }

        private static void AddKinematicBoxCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var bc = go.GetComponent<BoxCollider>();
            if (bc == null) bc = go.AddComponent<BoxCollider>();
            bc.center = center;
            bc.size = size;
        }

        private static void AddFittedBoxCollider(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds worldB = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) worldB.Encapsulate(renderers[i].bounds);

            var bc = go.AddComponent<BoxCollider>();
            bc.center = go.transform.InverseTransformPoint(worldB.center);
            Vector3 s = worldB.size;
            Vector3 ls = go.transform.lossyScale;
            bc.size = new Vector3(
                Mathf.Max(0.25f, s.x / Mathf.Max(0.01f, Mathf.Abs(ls.x))),
                Mathf.Max(0.25f, s.y / Mathf.Max(0.01f, Mathf.Abs(ls.y))),
                Mathf.Max(0.25f, s.z / Mathf.Max(0.01f, Mathf.Abs(ls.z)))
            );
        }

        private static void CreateWindCurrent(Transform parent, string name, Vector3 pos, float radius, float height, Material windMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var col = go.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.radius = radius;
            col.height = height;
            col.center = new Vector3(0f, height * 0.5f, 0f);
            go.AddComponent<ArcaneWindCurrent>().UpdraftStrength = 6.5f;

            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "WindSwirlMesh";
            cyl.transform.SetParent(go.transform, false);
            cyl.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            cyl.transform.localScale = new Vector3(radius * 0.85f, height * 0.5f, radius * 0.85f);
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
            cyl.GetComponent<Renderer>().sharedMaterial = windMat;

            AddParticleEffect(go.transform, "WindStreaks", new Vector3(0f, 0.5f, 0f),
                ParseHex("#6CE0FF"), ParseHex("#FFF0B0"), 0.16f, 8.5f, 22f, radius * 0.75f, 1.8f, gravity: -0.05f);
        }

        private static DeliveryParcel CreateDeliveryParcel(Transform parent, string name, string label, Vector3 pos, Material beaconMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 2.4f;

            var parcel = go.AddComponent<DeliveryParcel>();
            parcel.LandmarkName = label;

            var visRoot = new GameObject("FloatingGoldenLetter").transform;
            visRoot.SetParent(go.transform, false);
            visRoot.localPosition = new Vector3(0f, 1.15f, 0f);

            var env = GameObject.CreatePrimitive(PrimitiveType.Cube);
            env.transform.SetParent(visRoot, false);
            env.transform.localScale = new Vector3(0.75f, 0.50f, 0.10f);
            Object.DestroyImmediate(env.GetComponent<Collider>());
            var goldMat = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_WarmGaslight.mat");
            if (goldMat != null) env.GetComponent<Renderer>().sharedMaterial = goldMat;

            var seal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            seal.transform.SetParent(visRoot, false);
            seal.transform.localPosition = new Vector3(0f, 0f, -0.06f);
            seal.transform.localScale = Vector3.one * 0.18f;
            Object.DestroyImmediate(seal.GetComponent<Collider>());
            var waxMat = AssetDatabase.LoadAssetAtPath<Material>($"{WitchMatDir}/MAT_Witch_WaxSeal.mat");
            if (waxMat != null) seal.GetComponent<Renderer>().sharedMaterial = waxMat;

            // Subtle floating golden starlight motes instead of tall vertical light tube (clean skyline + HUD 3D waypoint!)
            AddParticleEffect(go.transform, "ParcelAmbientSparkles", new Vector3(0f, 1.15f, 0f),
                ParseHex("#FFE488"), ParseHex("#6CE0FF"), 0.14f, 0.55f, 10f, 0.55f, 1.4f, gravity: -0.04f);

            AddWarmPointLight(go.transform, "ParcelLight", new Vector3(0f, 1.4f, 0f), ParseHex("#FFD468"), 5.5f, 12f);
            var burst = AddParticleEffect(go.transform, "CollectBurst", new Vector3(0f, 1.2f, 0f),
                ParseHex("#FFE070"), ParseHex("#6CE0FF"), 0.24f, 5.5f, 0f, 0.4f, 0.75f, gravity: 0.1f, startOnAwake: false, burstCount: 36);

            parcel.VisualFloatingRoot = visRoot;
            parcel.PillarBeam = null;
            parcel.CollectBurst = burst;
            return parcel;
        }

        private static ParticleSystem AddParticleEffect(Transform parent, string name, Vector3 localPos,
            Color startCol, Color endCol, float size, float speed, float rate, float shapeRadius, float lifetime,
            float gravity = 0f, bool startOnAwake = true, int burstCount = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = startOnAwake;
            main.loop = burstCount == 0;
            main.duration = burstCount > 0 ? 1.0f : 5.0f;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = startCol;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 240;

            var em = ps.emission;
            em.rateOverTime = rate;
            if (burstCount > 0)
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = shapeRadius;

            var colOver = ps.colorOverLifetime;
            colOver.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startCol, 0f), new GradientColorKey(endCol, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(startCol.a, 0.15f), new GradientAlphaKey(0f, 1f) }
            );
            colOver.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            var pMat = AssetDatabase.LoadAssetAtPath<Material>($"{WitchMatDir}/MAT_VFX_SoftParticle.mat");
            var softTex = GetOrCreateSoftGlowTexture();
            if (pMat == null)
            {
                var pSh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                pMat = new Material(pSh);
                AssetDatabase.CreateAsset(pMat, $"{WitchMatDir}/MAT_VFX_SoftParticle.mat");
            }
            if (pMat.HasProperty("_Surface")) pMat.SetFloat("_Surface", 1f);
            if (pMat.HasProperty("_Blend")) pMat.SetFloat("_Blend", 2f);
            if (pMat.HasProperty("_BaseMap") && softTex != null) pMat.SetTexture("_BaseMap", softTex);
            if (pMat.HasProperty("_MainTex") && softTex != null) pMat.SetTexture("_MainTex", softTex);
            pMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            pMat.EnableKeyword("_BLENDMODE_ADD");
            pMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            pMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            pMat.SetInt("_ZWrite", 0);
            pMat.renderQueue = 3100;
            EditorUtility.SetDirty(pMat);
            rend.sharedMaterial = pMat;
            return ps;
        }

        private static Texture2D GetOrCreateSoftGlowTexture()
        {
            string texPath = $"{WitchArtDir}/Textures/TX_VFX_SoftGlowOrb.png";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), texPath);
            if (!File.Exists(fullPath))
            {
                const int N = 128;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
                float c = (N - 1) * 0.5f;
                for (int y = 0; y < N; y++)
                {
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x - c) / c;
                        float dy = (y - c) / c;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float orb = Mathf.Pow(Mathf.Clamp01(1f - r), 2.4f);
                        float star = Mathf.Exp(-Mathf.Abs(dx) * 9f) * Mathf.Clamp01(1f - Mathf.Abs(dy))
                                   + Mathf.Exp(-Mathf.Abs(dy) * 9f) * Mathf.Clamp01(1f - Mathf.Abs(dx));
                        float a = Mathf.Clamp01(orb + star * 0.45f * Mathf.Clamp01(1f - r));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
                var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (ti != null)
                {
                    ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        private static void AddWarmPointLight(Transform parent, string name, Vector3 localPos, Color col, float intensity, float range)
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

        private static void PlaceStaircaseWithJambs(Transform parent, string tag, float yawDeg,
            Vector3 wallCenterOnLine, Vector3 climbDir, bool wallRunsAlongX, Material stoneMat, Material cobbleMat)
        {
            // SM_DP_StoneStaircase_Wide has 16 treads rising to 3.20m (y=+2.80..+3.20).
            // Scaling Y by 1.25f makes the top tread meet our +4.00m hillside terrace to the EXACT millimeter (0.25m step rise),
            // and seating center 1.65m ahead of the wall line puts the top tread flush onto the +4.00m terrace deck!
            Vector3 stairPos = wallCenterOnLine - climbDir * 1.65f;
            var stairGo = PlaceDpPrefab("Civil/PF_DP_StoneStaircase_Wide", parent, stairPos, yawDeg);
            if (stairGo != null)
                stairGo.transform.localScale = new Vector3(1.0f, 1.25f, 1.0f);

            // Flush stone top landing apron starting EXACTLY at the 16th tread front edge (wall + 1.15m, top at baseY + 4.00m)
            // so it NEVER protrudes onto step #15 and joins seamlessly onto the flat +4.00m / +8.00m terrace deck!
            Vector3 landPos = wallCenterOnLine + climbDir * 1.80f + Vector3.up * 3.84f;
            Vector3 landSize = wallRunsAlongX ? new Vector3(5.20f, 0.32f, 1.30f) : new Vector3(1.30f, 0.32f, 5.20f);
            CreateQuayBorder(parent, $"{tag}_TopLanding", landPos, landSize, cobbleMat);

            // AAA invisible smooth ramp BoxCollider aligned directly along all 16 step noses (32.0 deg) for butter-smooth zero-jitter stair walking & sprinting!
            Vector3 pBot = wallCenterOnLine - climbDir * 5.25f;
            Vector3 pTop = wallCenterOnLine + climbDir * 1.15f + Vector3.up * 4.00f;
            Vector3 rampFwd = (pTop - pBot).normalized;
            Quaternion rampRot = Quaternion.LookRotation(rampFwd, Vector3.up);
            var rampGo = new GameObject($"{tag}_SmoothRampCollider");
            rampGo.transform.SetParent(parent, false);
            rampGo.transform.position = (pBot + pTop) * 0.5f - (rampRot * Vector3.up) * 0.12f;
            rampGo.transform.rotation = rampRot;
            var rampCol = rampGo.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(4.74f, 0.24f, Vector3.Distance(pBot, pTop));

            // Seal the 0.94m architectural gap between the 6.12m-wide staircase cheek walls (±3.06m) and the 8.0m retaining wall bay (±4.00m)
            // using flush 1:1-UV masonry jamb piers + stone coping caps, keeping the full 5.10m central stairway 100% WIDE OPEN!
            if (wallRunsAlongX)
            {
                CreateQuayBorder(parent, $"{tag}_JambL", new Vector3(wallCenterOnLine.x - 3.55f, wallCenterOnLine.y + 2.05f, wallCenterOnLine.z), new Vector3(1.15f, 4.10f, 2.75f), stoneMat);
                CreateQuayBorder(parent, $"{tag}_JambR", new Vector3(wallCenterOnLine.x + 3.55f, wallCenterOnLine.y + 2.05f, wallCenterOnLine.z), new Vector3(1.15f, 4.10f, 2.75f), stoneMat);
                CreateQuayBorder(parent, $"{tag}_CapL",  new Vector3(wallCenterOnLine.x - 3.55f, wallCenterOnLine.y + 4.20f, wallCenterOnLine.z), new Vector3(1.32f, 0.24f, 2.95f), cobbleMat);
                CreateQuayBorder(parent, $"{tag}_CapR",  new Vector3(wallCenterOnLine.x + 3.55f, wallCenterOnLine.y + 4.20f, wallCenterOnLine.z), new Vector3(1.32f, 0.24f, 2.95f), cobbleMat);
            }
            else
            {
                CreateQuayBorder(parent, $"{tag}_JambS", new Vector3(wallCenterOnLine.x, wallCenterOnLine.y + 2.05f, wallCenterOnLine.z - 3.55f), new Vector3(2.75f, 4.10f, 1.15f), stoneMat);
                CreateQuayBorder(parent, $"{tag}_JambN", new Vector3(wallCenterOnLine.x, wallCenterOnLine.y + 2.05f, wallCenterOnLine.z + 3.55f), new Vector3(2.75f, 4.10f, 1.15f), stoneMat);
                CreateQuayBorder(parent, $"{tag}_CapS",  new Vector3(wallCenterOnLine.x, wallCenterOnLine.y + 4.20f, wallCenterOnLine.z - 3.55f), new Vector3(2.95f, 0.24f, 1.32f), cobbleMat);
                CreateQuayBorder(parent, $"{tag}_CapN",  new Vector3(wallCenterOnLine.x, wallCenterOnLine.y + 4.20f, wallCenterOnLine.z + 3.55f), new Vector3(2.95f, 0.24f, 1.32f), cobbleMat);
            }
        }

        private static void ConfigureWitchAudioImportSettings()
        {
            if (!AssetDatabase.IsValidFolder(AudioDir)) return;
            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                bool isBgmOrAmb = Path.GetFileName(path).StartsWith("BGM_") || Path.GetFileName(path).StartsWith("AMB_");
                var settings = imp.defaultSampleSettings;
                settings.loadType = isBgmOrAmb ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = isBgmOrAmb ? 0.72f : 0.85f;
                imp.defaultSampleSettings = settings;
                imp.loadInBackground = isBgmOrAmb;
                imp.SaveAndReimport();
            }
        }

        private static AudioClip LoadAudio(string filename)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{filename}");
        }

        private static Color ArrToColor(float[] arr, Color fallback)
        {
            if (arr == null || arr.Length < 3) return fallback;
            return new Color(arr[0], arr[1], arr[2], arr.Length >= 4 ? arr[3] : 1f);
        }

        private static Color ParseHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int sceneIndex = list.FindIndex(s => s.path == scenePath);
            var scene = new EditorBuildSettingsScene(scenePath, true);
            if (sceneIndex >= 0)
                list[sceneIndex] = scene;
            else
                list.Add(scene);
            EditorBuildSettings.scenes = list.ToArray();
        }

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
