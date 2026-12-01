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
    /// One-click AA Open-Town Scene Builder for "Witch Courier: Acropolis" (300m Grand River Metropolis).
    /// Menu: Tools > Witch Courier > Build Acropolis Open-Town Scene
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
        private const string AudioDir = "Assets/Audio/Dieselpunk";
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

            // 1. Setup VRoid Hero Materials, Humanoid Rig, Baroque Broom, Custom Actions & Animator (with Hand IK!)
            var witchMaterials = CreateWitchHeroAndPropMaterials();
            var witchModelPrefab = ConfigureVRoidHeroModel(witchMaterials);
            var broomModelPrefab = ConfigureMagicBroomModel(witchMaterials);
            var animClips = ConfigureQuaterniusHumanoidClips();
            var animatorController = BuildWitchHumanoidAnimatorController(animClips);

            // 2. Setup Expansion Architectural Materials (PBR + Twilight Glow) & Configure All 11 New Landmarks/Bridges!
            var expMaterials = CreateExpansionCityMaterials();
            var expModels = ConfigureExpansionModels(expMaterials);

            // 3. Setup Stylized Twilight Skybox, Flowing River Water, Wind Currents & URP Post-Processing Profile!
            var skyboxMat = CreateTwilightSkyboxMaterial();
            var riverWaterMat = CreateRiverWaterMaterial();
            var windMat = CreateArcaneWindMaterial();
            var beaconMat = CreateBeaconGlowMaterial();
            var volumeProfile = CreateOrUpdateVolumeProfile();

            var warmMat = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_WarmGaslight.mat");
            if (warmMat != null)
            {
                if (warmMat.HasProperty("_BaseColor")) warmMat.SetColor("_BaseColor", ParseHex("#FFA838"));
                if (warmMat.HasProperty("_EmissionColor")) warmMat.SetColor("_EmissionColor", ParseHex("#FF8A18"));
                if (warmMat.HasProperty("_EmissionStrength")) warmMat.SetFloat("_EmissionStrength", 2.35f);
                EditorUtility.SetDirty(warmMat);
            }

            // 4. Create Brand New 300x300m Grand River Metropolis Scene!
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Twilight Lighting & Soft Atmospheric Perspective Fog (clear distant views across the river!)
            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ParseHex("#4A6092");
            RenderSettings.ambientEquatorColor = ParseHex("#685062");
            RenderSettings.ambientGroundColor = ParseHex("#26222C");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ParseHex("#262A40");
            RenderSettings.fogDensity = 0.0029f; // Crisp visibility across 300m river & cathedral skyline!

            var sunGo = new GameObject("Twilight Key Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = ParseHex("#FFD8A8");
            sun.intensity = 1.48f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sunGo.transform.rotation = Quaternion.Euler(32f, -38f, 0f);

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
            // 5. BUILD THE 300x300m GRAND RIVER & CANAL METROPOLIS ("ACROPOLIS")
            // =========================================================================
            var townRoot = new GameObject("Acropolis Grand River Metropolis").transform;
            var groundMat = CreateTiledCobbleGroundMaterial();
            var quayStoneMat = expMaterials["MAT_DP_WeatheredStone"];
            var brassMat = expMaterials["MAT_DP_AntiqueBrass"];

            // A) City Land Quays Flanking the Grand River (Z = 54..82) & East Canal (X = 42..58, Z < 54)!
            var terrainRoot = new GameObject("00_CityLandmasses_River_And_Bridges").transform;
            terrainRoot.SetParent(townRoot, false);

            // South-West Main City Plateau (X: -150..+42, Z: -110..+54, top Y = 0.00m, depth 6m down to riverbed!)
            CreateGroundSlab(terrainRoot, "Land_SouthWest_OldTown", new Vector3(-54f, -3.0f, -28f), new Vector3(192f, 6.0f, 164f), groundMat);
            // South-East Canal Docks Plateau (X: +58..+150, Z: -110..+54, top Y = 0.00m)
            CreateGroundSlab(terrainRoot, "Land_SouthEast_CanalDocks", new Vector3(104f, -3.0f, -28f), new Vector3(92f, 6.0f, 164f), groundMat);
            // North Bank Cathedral & Botanical Park Plateau (X: -150..+150, Z: +82..+190, top Y = 0.00m)
            CreateGroundSlab(terrainRoot, "Land_NorthBank_CathedralQuarter", new Vector3(0f, -3.0f, 136f), new Vector3(300f, 6.0f, 108f), groundMat);
            // Dark Riverbed Floor at Y = -6.0m (prevents any void beneath water!)
            CreateGroundSlab(terrainRoot, "Riverbed_StoneBase", new Vector3(0f, -6.5f, 40f), new Vector3(320f, 1.0f, 320f), quayStoneMat);

            // Crisp Stone Quay Coping Edges & Waterfront Gas Lamps along Grand River & East Canal!
            CreateQuayBorder(terrainRoot, "QuayEdge_GrandRiver_SouthW", new Vector3(-54f, -0.05f, 53.7f), new Vector3(192f, 0.35f, 0.7f), quayStoneMat);
            CreateQuayBorder(terrainRoot, "QuayEdge_GrandRiver_SouthE", new Vector3(104f, -0.05f, 53.7f), new Vector3(92f, 0.35f, 0.7f), quayStoneMat);
            CreateQuayBorder(terrainRoot, "QuayEdge_GrandRiver_North", new Vector3(0f, -0.05f, 82.3f), new Vector3(300f, 0.35f, 0.7f), quayStoneMat);
            CreateQuayBorder(terrainRoot, "QuayEdge_EastCanal_West", new Vector3(41.7f, -0.05f, -28f), new Vector3(0.7f, 0.35f, 164f), quayStoneMat);
            CreateQuayBorder(terrainRoot, "QuayEdge_EastCanal_East", new Vector3(58.3f, -0.05f, -28f), new Vector3(0.7f, 0.35f, 164f), quayStoneMat);

            // Flowing Shimmering Grand River Water (Y = -3.35m, 320m wide x 32m across!) & East Canal Water!
            CreateWaterPlane(terrainRoot, "Water_GrandAcropolisRiver", new Vector3(0f, -3.35f, 68f), new Vector3(320f, 1f, 32f), riverWaterMat);
            CreateWaterPlane(terrainRoot, "Water_EastCanal", new Vector3(50f, -3.38f, -26f), new Vector3(20f, 1f, 166f), riverWaterMat);

            // 4 Iconic Walkable & Fly-Under Bridges Crossing the Grand River & East Canal!
            PlaceExpansionModel(expModels, "SM_DP_GrandRiverBridge_32m", terrainRoot, new Vector3(0f, 0.0f, 68f), 0f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_IronFootbridge_24m", terrainRoot, new Vector3(-28f, 0.0f, 68f), 0f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_IronFootbridge_24m", terrainRoot, new Vector3(30f, 0.0f, 68f), 0f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_CanalBridge_18m", terrainRoot, new Vector3(50f, 0.0f, 14f), 0f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_CanalBridge_18m", terrainRoot, new Vector3(50f, 0.0f, -22f), 0f, addMeshCollider: true);

            // 4 Gently Gliding Lantern Canal Steamboats on the Grand River & East Canal!
            SpawnRiverBoat(expModels, terrainRoot, "RiverBoat_GrandEastbound", new Vector3(-78f, -3.28f, 63f), new Vector3(88f, -3.28f, 63f), 3.1f);
            SpawnRiverBoat(expModels, terrainRoot, "RiverBoat_GrandWestbound", new Vector3(82f, -3.28f, 73f), new Vector3(-84f, -3.28f, 73f), 2.7f);
            SpawnRiverBoat(expModels, terrainRoot, "RiverBoat_EastCanalNorth", new Vector3(50f, -3.30f, -68f), new Vector3(50f, -3.30f, 44f), 2.3f);
            SpawnRiverBoat(expModels, terrainRoot, "RiverBoat_ParkLagoon", new Vector3(-12f, -3.28f, 68f), new Vector3(-92f, -3.28f, 68f), 2.2f);

            // Waterfront Promenade Lamps & Riverside Trees along BOTH Riverbanks!
            for (int x = -84; x <= 92; x += 16)
            {
                if (Mathf.Abs(x) < 8 || Mathf.Abs(x + 28) < 5 || Mathf.Abs(x - 30) < 5 || (x > 40 && x < 60)) continue;
                var sl = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", terrainRoot, new Vector3(x, 0.05f, 52.6f), 0f, addSolidBox: true);
                var nl = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", terrainRoot, new Vector3(x, 0.05f, 83.4f), 180f, addSolidBox: true);
                if (Mathf.Abs(x) <= 68)
                {
                    if (sl != null) AddWarmPointLight(sl.transform, "RiverGlow", new Vector3(0f, 4.1f, 0f), ParseHex("#FFB95E"), 5.5f, 16f);
                    if (nl != null) AddWarmPointLight(nl.transform, "RiverGlow", new Vector3(0f, 4.1f, 0f), ParseHex("#FFB95E"), 5.5f, 16f);
                }
                string treePf = (Mathf.Abs(x) % 32 == 0) ? "Props/PF_DP_StreetTree_Autumn" : "Props/PF_DP_StreetTree_Pine";
                PlaceDpPrefab(treePf, terrainRoot, new Vector3(x + 6f, 0f, 51.5f), x * 13f, addSolidBox: true);
                PlaceDpPrefab(treePf, terrainRoot, new Vector3(x + 5f, 0f, 84.8f), x * 19f, addSolidBox: true);
            }

            // B) DISTRICT 01: Grand Main Boulevard & Tramway (South Z = -44..+48 -> across Grand Bridge -> North Z = +84..+120!)
            var roadRoot = new GameObject("01_MainBoulevard_And_NorthAvenue").transform;
            roadRoot.SetParent(townRoot, false);
            for (int z = -44; z <= 48; z += 8)
            {
                PlaceDpPrefab("Civil/PF_DP_CobbleRoad_8m", roadRoot, new Vector3(0f, 0f, z), 0f);
                StripAllColliders(PlaceDpPrefab("Railway/PF_DP_RailwayTrack_10m", roadRoot, new Vector3(0f, 0.02f, z), 0f));
            }
            // Tram tracks cleanly across the Grand River Bridge & North Cathedral Avenue!
            for (int z = 56; z <= 116; z += 8)
            {
                if (z >= 84) PlaceDpPrefab("Civil/PF_DP_CobbleRoad_8m", roadRoot, new Vector3(0f, 0f, z), 0f);
                StripAllColliders(PlaceDpPrefab("Railway/PF_DP_RailwayTrack_10m", roadRoot, new Vector3(0f, 0.02f, z), 0f));
            }
            // Side Plazas & North Cathedral Forecourt
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", roadRoot, new Vector3(-15f, 0.01f, 6f), 0f);
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", roadRoot, new Vector3(-27f, 0.01f, 6f), 0f);
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", roadRoot, new Vector3(16f, 0.01f, 14f), 0f);
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", roadRoot, new Vector3(0f, 0.01f, 108f), 0f);
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", roadRoot, new Vector3(-12f, 0.01f, 108f), 0f);
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", roadRoot, new Vector3(12f, 0.01f, 108f), 0f);

            PlaceDpPrefab("Props/PF_DP_SteamPipe_OverheadArch", roadRoot, new Vector3(0f, 0f, -6f), 0f);
            PlaceDpPrefab("Buildings/PF_DP_TownArchGate", roadRoot, new Vector3(0f, 0f, 18f), 0f, addClimbCollider: true);
            PlaceDpPrefab("Props/PF_DP_SteamPipe_OverheadArch", roadRoot, new Vector3(0f, 0f, 46f), 0f);
            PlaceDpPrefab("Buildings/PF_DP_TownArchGate", roadRoot, new Vector3(0f, 0f, 92f), 0f, addClimbCollider: true);

            // C) DISTRICT 02: South-West Old Town, Fountain Plaza, Kiki's Bakery Row, Witch Atelier & Gothic Clocktower!
            var westRoot = new GameObject("02_SouthWest_FountainBakeryClocktower").transform;
            westRoot.SetParent(townRoot, false);

            // Varied Boulevard West Facades (mixing Mansard, Gothic Gable, Kiki Half-Timbered Bakery & Amsterdam Canal House!)
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", westRoot, new Vector3(-10.2f, 0f, -34f), 90f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", westRoot, new Vector3(-9.8f, 0f, -24.5f), 90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", westRoot, new Vector3(-9.6f, 0f, -15f), 90f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", westRoot, new Vector3(-10.2f, 0f, -5.8f), 90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", westRoot, new Vector3(-10.4f, 0f, 17.5f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", westRoot, new Vector3(-9.6f, 0f, 25.4f), 90f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", westRoot, new Vector3(-9.8f, 0f, 42.5f), 90f, addMeshCollider: true);

            // Fountain Square Centerpiece
            var fountain = PlaceDpPrefab("Props/PF_DP_PlazaFountain", westRoot, new Vector3(-16.5f, 0f, 6.0f), 0f, addClimbCollider: true);
            if (fountain != null)
            {
                AddParticleEffect(fountain.transform, "FountainWaterSpray", new Vector3(0f, 3.85f, 0f),
                    ParseHex("#8BEBFF"), ParseHex("#FFFFFF"), 0.14f, 2.2f, 36f, 0.35f, 1.3f, gravity: 0.45f);
                AddWarmPointLight(fountain.transform, "FountainGlow", new Vector3(0f, 4.4f, 0f), ParseHex("#8AEBFF"), 4.5f, 14f);
            }

            var workshop = PlaceDpPrefab("Buildings/PF_DP_House_WitchWorkshop_E", westRoot, new Vector3(-28.5f, 0f, 6.0f), 90f, addClimbCollider: true);
            var clocktower = PlaceDpPrefab("Buildings/PF_DP_ClockTower_Gothic", westRoot, new Vector3(-23.5f, 0f, 19.5f), 32f, addClimbCollider: true);
            if (clocktower != null)
            {
                AddWarmPointLight(clocktower.transform, "ClockFaceLight", new Vector3(0f, 19.8f, 4.5f), ParseHex("#FFCC72"), 12f, 28f);
                var cwGear = PlaceDpPrefab("Props/PF_DP_GearCluster_Wall", clocktower.transform, new Vector3(0f, 13.8f, 3.25f), 0f);
                if (cwGear != null) cwGear.AddComponent<RotatingClockworkGear>().DegreesPerSecond = 24f;
            }
            if (workshop != null)
            {
                var wsGear = PlaceDpPrefab("Props/PF_DP_GearCluster_Wall", workshop.transform, new Vector3(4.3f, 5.8f, 2.2f), 90f);
                if (wsGear != null) wsGear.AddComponent<RotatingClockworkGear>().DegreesPerSecond = -34f;
            }

            // Expanded South-West Quarter (more varied charming European streets & riverfront canal houses!)
            PlaceDpPrefab("Civil/PF_DP_StoneStaircase_Wide", westRoot, new Vector3(-26.5f, 0f, -5.5f), 180f);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", westRoot, new Vector3(-24f, 0f, -18f), 0f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", westRoot, new Vector3(-35f, 0f, -18f), 0f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", westRoot, new Vector3(-44f, 0f, -6f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", westRoot, new Vector3(-44f, 0f, 8f), 90f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", westRoot, new Vector3(-44f, 0f, 22f), 90f, addMeshCollider: true);
            // South-West Riverfront Colorful Canal Row facing the Grand River (+Z)!
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", westRoot, new Vector3(-42f, 0f, 44f), 180f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", westRoot, new Vector3(-52f, 0f, 44f), 180f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", westRoot, new Vector3(-63f, 0f, 43f), 180f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", westRoot, new Vector3(-18f, 0f, 44f), 180f, addMeshCollider: true);

            // D) DISTRICT 03: South-East Boulevard, Steampunk Boiler Works & East Canal Waterfront!
            var eastRoot = new GameObject("03_SouthEast_CanalDistrict_And_BoilerWorks").transform;
            eastRoot.SetParent(townRoot, false);

            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", eastRoot, new Vector3(9.8f, 0f, -34f), -90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", eastRoot, new Vector3(9.6f, 0f, -24.5f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", eastRoot, new Vector3(9.8f, 0f, -15.5f), -90f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", eastRoot, new Vector3(10.2f, 0f, -6.0f), -90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", eastRoot, new Vector3(9.6f, 0f, 2.5f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", eastRoot, new Vector3(10.6f, 0f, 11.2f), -90f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", eastRoot, new Vector3(9.8f, 0f, 22.8f), -90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", eastRoot, new Vector3(9.6f, 0f, 43.2f), -90f, addClimbCollider: true);

            // West Bank of East Canal (colorful Amsterdam Canal Houses looking across the water!)
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", eastRoot, new Vector3(33.5f, 0f, -32f), -90f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", eastRoot, new Vector3(33.0f, 0f, -12f), -90f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", eastRoot, new Vector3(33.5f, 0f, 2.5f), -90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", eastRoot, new Vector3(33.5f, 0f, 43.5f), 180f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", eastRoot, new Vector3(22.5f, 0f, 44f), 180f, addMeshCollider: true);

            // Far East Quarter (Across the East Canal Bridges! X = +66..+105!)
            var factory = PlaceDpPrefab("Buildings/PF_DP_BoilerFactory_Hall", eastRoot, new Vector3(74f, 0f, 14f), 90f, addClimbCollider: true);
            if (factory != null)
            {
                AddParticleEffect(factory.transform, "FactorySmokestackPlume", new Vector3(4.8f, 19.2f, 3.4f),
                    new Color(0.75f, 0.72f, 0.78f, 0.38f), new Color(0.35f, 0.36f, 0.42f, 0f), 1.4f, 4.2f, 16f, 0.9f, 5.5f, gravity: -0.08f);
            }
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", eastRoot, new Vector3(66.5f, 0f, -32f), 90f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", eastRoot, new Vector3(66.5f, 0f, -10f), 90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", eastRoot, new Vector3(66.5f, 0f, 43f), 180f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", eastRoot, new Vector3(78f, 0f, 43f), 180f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_ClockTower_Gothic", eastRoot, new Vector3(84f, 0f, -12f), -35f, addClimbCollider: true);

            // E) DISTRICT 04: NORTH BANK GRAND CATHEDRAL QUARTER & ASTROLABE OBSERVATORY (Z = +86..+155)!
            var northRoot = new GameObject("04_NorthBank_GrandCathedral_And_Observatory").transform;
            northRoot.SetParent(townRoot, false);

            // Towering 48m Twin-Spire Grand Gothic Cathedral crowning the end of Main Boulevard across the River (faces South toward Bridge!)
            var cathedral = PlaceExpansionModel(expModels, "SM_DP_GrandCathedral_Spire", northRoot, new Vector3(0f, 0f, 136f), 180f, addMeshCollider: true);
            if (cathedral != null)
            {
                AddWarmPointLight(cathedral.transform, "RoseWindowGlow", new Vector3(0f, 16.5f, 15.5f), ParseHex("#FF8AA8"), 18f, 38f);
                AddWarmPointLight(cathedral.transform, "CathedralPortalGlow", new Vector3(0f, 6.0f, 15.5f), ParseHex("#FFD080"), 14f, 30f);
            }

            // North Avenue Flanking Canal Houses, Bakeries & Gothic Shops!
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", northRoot, new Vector3(-11.5f, 0f, 92f), 90f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", northRoot, new Vector3(-11.5f, 0f, 102f), 90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", northRoot, new Vector3(-18f, 0f, 114f), 45f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", northRoot, new Vector3(11.5f, 0f, 92f), -90f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", northRoot, new Vector3(11.5f, 0f, 102f), -90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", northRoot, new Vector3(18f, 0f, 114f), -45f, addClimbCollider: true);

            // Mage Astrolabe Copper-Dome Observatory overlooking the North-East Riverbank!
            var obs = PlaceExpansionModel(expModels, "SM_DP_CopperDome_Observatory_H", northRoot, new Vector3(38f, 0f, 106f), 155f, addMeshCollider: true);
            if (obs != null)
                AddWarmPointLight(obs.transform, "ObservatoryCelestialGlow", new Vector3(0f, 21f, 0f), ParseHex("#8CEBFF"), 16f, 34f);

            // North-East Riverfront Townhouses & Dense Outer Skyline Quarters!
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", northRoot, new Vector3(56f, 0f, 92f), 180f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", northRoot, new Vector3(67f, 0f, 92f), 180f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", northRoot, new Vector3(78f, 0f, 92f), 180f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", northRoot, new Vector3(89f, 0f, 92f), 180f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", northRoot, new Vector3(102f, 0f, 94f), -135f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", northRoot, new Vector3(58f, 0f, 116f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", northRoot, new Vector3(44f, 0f, 134f), 180f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", northRoot, new Vector3(72f, 0f, 122f), -90f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", northRoot, new Vector3(88f, 0f, 124f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", northRoot, new Vector3(28f, 0f, 148f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", northRoot, new Vector3(-28f, 0f, 148f), 180f, addClimbCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", northRoot, new Vector3(-42f, 0f, 148f), 180f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", northRoot, new Vector3(-56f, 0f, 144f), 140f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_ClockTower_Gothic", northRoot, new Vector3(68f, 0f, 144f), -25f, addClimbCollider: true);

            // Outer South-West, South-East & Far-West Dense European Neighborhoods (300m sprawling skyline!)
            for (int i = 0; i < 6; i++)
            {
                float wx = -58f - i * 11f;
                PlaceExpansionModel(expModels, (i % 2 == 0) ? "SM_DP_TimberFrame_Bakery_F" : "SM_DP_SteppedGable_CanalHouse_G",
                    northRoot, new Vector3(wx, 0f, 44f), 0f, addMeshCollider: true);
                PlaceDpPrefab((i % 2 == 0) ? "Buildings/PF_DP_House_Mansard_Shop_A" : "Buildings/PF_DP_House_GothicGable_B",
                    northRoot, new Vector3(wx, 0f, 14f), 90f, addClimbCollider: true);
                PlaceDpPrefab((i % 2 == 0) ? "Buildings/PF_DP_House_TallBrick_D" : "Buildings/PF_DP_House_CornerTurret_C",
                    northRoot, new Vector3(wx, 0f, -18f), 0f, addClimbCollider: true);
                PlaceDpPrefab((i % 2 == 0) ? "Props/PF_DP_StreetTree_Autumn" : "Props/PF_DP_StreetTree_Pine",
                    northRoot, new Vector3(wx + 4f, 0f, -34f), i * 33f, addSolidBox: true);
            }
            for (int i = 0; i < 5; i++)
            {
                float ex = 78f + i * 11f;
                PlaceExpansionModel(expModels, (i % 2 == 0) ? "SM_DP_SteppedGable_CanalHouse_G" : "SM_DP_TimberFrame_Bakery_F",
                    northRoot, new Vector3(ex, 0f, -34f), 0f, addMeshCollider: true);
                PlaceDpPrefab((i % 2 == 0) ? "Buildings/PF_DP_House_Mansard_Shop_A" : "Buildings/PF_DP_House_TallBrick_D",
                    northRoot, new Vector3(ex, 0f, 43f), 0f, addClimbCollider: true);
            }
            // Extra lush trees framing outer squares
            for (int x = -96; x <= 96; x += 24)
            {
                PlaceDpPrefab((Mathf.Abs(x) % 48 == 0) ? "Props/PF_DP_StreetTree_Autumn" : "Props/PF_DP_StreetTree_Pine",
                    northRoot, new Vector3(x, 0f, 158f), x * 11f, addSolidBox: true);
                PlaceDpPrefab((Mathf.Abs(x) % 48 == 0) ? "Props/PF_DP_StreetTree_Pine" : "Props/PF_DP_StreetTree_Autumn",
                    northRoot, new Vector3(x, 0f, -52f), x * 17f, addSolidBox: true);
            }

            // F) DISTRICT 05: NORTH-WEST BOTANICAL GLASSHOUSE PARK & SPINNING RIVERSIDE WINDMILL!
            var parkRoot = new GameObject("05_NorthWest_BotanicalPark_And_Windmill").transform;
            parkRoot.SetParent(townRoot, false);

            // Iconic 24m Spinning Riverside Windmill facing South-East across the Grand River & Iron Footbridge!
            var windmill = PlaceExpansionModel(expModels, "SM_DP_Riverside_Windmill_Tower", parkRoot, new Vector3(-44f, 0f, 96f), 152f, addMeshCollider: true);
            if (windmill != null)
            {
                var sails = PlaceExpansionModel(expModels, "SM_DP_Windmill_Sails", windmill.transform, new Vector3(0f, 17.8f, 4.95f), 0f, addMeshCollider: false);
                if (sails != null)
                {
                    var rot = sails.AddComponent<RotatingClockworkGear>();
                    rot.LocalAxis = Vector3.forward;
                    rot.DegreesPerSecond = 16f;
                }
                AddWarmPointLight(windmill.transform, "WindmillWarmGlow", new Vector3(0f, 9f, 5.5f), ParseHex("#FFD078"), 10f, 22f);
            }

            // Luminous Victorian Botanical Glass Conservatory in the Park!
            var glasshouse = PlaceExpansionModel(expModels, "SM_DP_Victorian_GlassConservatory", parkRoot, new Vector3(-34f, 0f, 122f), 162f, addMeshCollider: true);
            if (glasshouse != null)
                AddWarmPointLight(glasshouse.transform, "ConservatoryEmeraldGlow", new Vector3(0f, 6.5f, 0f), ParseHex("#6CFFE8"), 14f, 28f);

            // Park Trees, Benches & West North-Bank Cottages
            PlaceExpansionModel(expModels, "SM_DP_TimberFrame_Bakery_F", parkRoot, new Vector3(-64f, 0f, 94f), 15f, addMeshCollider: true);
            PlaceExpansionModel(expModels, "SM_DP_SteppedGable_CanalHouse_G", parkRoot, new Vector3(-75f, 0f, 102f), 45f, addMeshCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_WitchWorkshop_E", parkRoot, new Vector3(-64f, 0f, 120f), 65f, addClimbCollider: true);
            for (int i = 0; i < 6; i++)
            {
                float px = -22f - i * 8.5f;
                float pz = 104f + (i % 2) * 8f;
                PlaceDpPrefab(i % 2 == 0 ? "Props/PF_DP_StreetTree_Autumn" : "Props/PF_DP_StreetTree_Pine", parkRoot, new Vector3(px, 0f, pz), i * 47f, addSolidBox: true);
            }
            PlaceDpPrefab("Props/PF_DP_ParkBench_Victorian", parkRoot, new Vector3(-28f, 0f, 90f), 0f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_ParkBench_Victorian", parkRoot, new Vector3(-38f, 0f, 108f), 140f, addSolidBox: true);

            // G) DISTRICT 06: 240m Elevated Cross-Town Stone Arch Viaduct + Moving 999 Train & Extended Old Tram!
            var railRoot = new GameObject("06_ElevatedViaduct_And_MovingTrains").transform;
            railRoot.SetParent(townRoot, false);
            for (int x = -112; x <= 112; x += 16)
            {
                PlaceDpPrefab("Railway/PF_DP_Viaduct_Arch_16m", railRoot, new Vector3(x, 0f, 32f), 90f);
                StripAllColliders(PlaceDpPrefab("Railway/PF_DP_RailwayTrack_10m", railRoot, new Vector3(x, 8.40f, 32f), 90f));
            }
            var station = PlaceDpPrefab("Railway/PF_DP_Station_Canopy_16m", railRoot, new Vector3(-16f, 7.65f, 26.2f), 90f);
            if (station != null)
                AddWarmPointLight(station.transform, "StationWarmLight", new Vector3(0f, 4.2f, 0f), ParseHex("#FFC870"), 9f, 22f);

            // Galaxy Express 999 Steam Train thundering across the entire 240m skyline!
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
            trainMover.WhistleClip = LoadAudio("SFX_DP_SteamLocomotive_Whistle.wav");

            // Old Tram cruising ALL THE WAY across the Grand River Bridge to the North Cathedral Square!
            var tramGo = PlaceDpPrefab("Vehicles/PF_DP_OldTram_Chibitic", railRoot, new Vector3(0f, 0.56f, 5f), 0f);
            if (tramGo != null)
            {
                StripAllColliders(tramGo);
                AddKinematicBoxCollider(tramGo, new Vector3(0f, 1.55f, 0f), new Vector3(2.4f, 3.1f, 8.2f));
                AddWarmPointLight(tramGo.transform, "TramHeadlightFront", new Vector3(0f, 1.6f, 4.8f), ParseHex("#FFD480"), 9f, 18f);
                var tramMover = tramGo.AddComponent<MovingOldTram>();
                tramMover.PointA = new Vector3(0f, 0.56f, -34f);
                tramMover.PointB = new Vector3(0f, 0.56f, 104f);
                tramMover.Speed = 7.4f;
                var bellSrc = tramGo.AddComponent<AudioSource>();
                bellSrc.spatialBlend = 0.75f; bellSrc.maxDistance = 60f;
                tramMover.BellSource = bellSrc;
                tramMover.BellClip = LoadAudio("SFX_DP_OldTram_BrassBell.wav");
            }

            // H) Street Dressing & Poly Haven CC0 Studio Props!
            var propsRoot = new GameObject("07_StreetDressing_And_CC0_Props").transform;
            propsRoot.SetParent(townRoot, false);

            for (int z = -34; z <= 112; z += 14)
            {
                if (z >= 48 && z <= 84) continue; // Bridge has its own built-in brass gas lamps!
                var lLamp = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", propsRoot, new Vector3(-4.3f, 0.16f, z), 90f, addSolidBox: true);
                var rLamp = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", propsRoot, new Vector3(4.3f, 0.16f, z), 90f, addSolidBox: true);
                if (z >= -24 && z <= 102)
                {
                    if (lLamp != null) AddWarmPointLight(lLamp.transform, "GasGlow", new Vector3(0f, 4.15f, 0f), ParseHex("#FFB95E"), 6.0f, 15f);
                    if (rLamp != null) AddWarmPointLight(rLamp.transform, "GasGlow", new Vector3(0f, 4.15f, 0f), ParseHex("#FFB95E"), 6.0f, 15f);
                }
            }
            PlaceDpPrefab("Props/PF_DP_StreetTree_Autumn", propsRoot, new Vector3(-10.2f, 0f, -2.5f), 15f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_StreetTree_Pine", propsRoot, new Vector3(-21.5f, 0f, 1.0f), 45f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_StreetTree_Autumn", propsRoot, new Vector3(-21.8f, 0f, 11.2f), 110f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_StreetTree_Pine", propsRoot, new Vector3(5.6f, 0f, 15.2f), 25f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_StreetTree_Autumn", propsRoot, new Vector3(5.6f, 0f, -10.5f), 85f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_StreetTree_Pine", propsRoot, new Vector3(-5.6f, 0f, 38.5f), 140f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_StreetTree_Autumn", propsRoot, new Vector3(5.6f, 0f, 39.5f), 10f, addSolidBox: true);

            PlaceDpPrefab("Props/PF_DP_MarketStall_Awning", propsRoot, new Vector3(-10.8f, 0f, 6.2f), 90f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_MarketStall_Awning", propsRoot, new Vector3(-10.8f, 0f, 10.6f), 90f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_MarketStall_Awning", propsRoot, new Vector3(22f, 0f, 94f), 0f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_MarketStall_Awning", propsRoot, new Vector3(-19f, 0f, 94f), 0f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_ParkBench_Victorian", propsRoot, new Vector3(-16.5f, 0f, 1.2f), 0f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_ParkBench_Victorian", propsRoot, new Vector3(-16.5f, 0f, 10.8f), 180f, addSolidBox: true);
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
            PlacePolyHavenModel("tool_cart", propsRoot, new Vector3(-23.2f, 0f, 6.5f), 75f, 1.0f);

            // I) 7 Glowing Genshin Anemo-Style Wind Updraft Currents across the Metropolis!
            var windRoot = new GameObject("08_ArcaneWindCurrents").transform;
            windRoot.SetParent(townRoot, false);
            CreateWindCurrent(windRoot, "WindCurrent_PlazaToStation", new Vector3(-12.5f, 0f, 19.5f), 2.3f, 15.5f, windMat);
            CreateWindCurrent(windRoot, "WindCurrent_BoulevardToRoof", new Vector3(4.5f, 0f, 12.5f), 2.1f, 14.5f, windMat);
            CreateWindCurrent(windRoot, "WindCurrent_ClocktowerAscent", new Vector3(-19.5f, 0f, 15.5f), 2.4f, 21.0f, windMat);
            CreateWindCurrent(windRoot, "WindCurrent_GrandBridgeSky", new Vector3(14f, -3.0f, 68f), 2.6f, 22.0f, windMat);
            CreateWindCurrent(windRoot, "WindCurrent_WindmillUpdraft", new Vector3(-34f, 0f, 94f), 2.5f, 24.0f, windMat);
            CreateWindCurrent(windRoot, "WindCurrent_CathedralSpire", new Vector3(14f, 0f, 124f), 2.6f, 28.0f, windMat);
            CreateWindCurrent(windRoot, "WindCurrent_EastCanalBridge", new Vector3(50f, -3.0f, 36f), 2.5f, 20.0f, windMat);

            // J) 10 Scenic Golden Quest Delivery Parcels across All 6 Districts!
            var questRoot = new GameObject("09_DeliveryQuestWaypoints");
            questRoot.transform.SetParent(townRoot, false);
            var questMgr = questRoot.AddComponent<DeliveryQuestManager>();

            var parcels = new List<DeliveryParcel>
            {
                CreateDeliveryParcel(questRoot.transform, "Parcel_01_MainBoulevardGate", "중앙 대로 아크로폴리스 게이트", new Vector3(0f, 0.8f, 13.5f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_02_FountainPlaza", "서쪽 2단 분수대 광장", new Vector3(-16.5f, 1.0f, 1.8f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_03_ElevatedStation", "고가 석조 철교 999 역 플랫폼", new Vector3(-15.5f, 9.2f, 26.2f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_04_ClocktowerBelfry", "고딕 시계탑 전망 테라스", new Vector3(-21.0f, 17.5f, 19.5f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_05_GrandRiverBridge", "아크로폴리스 3연 아치 대교", new Vector3(0f, 1.2f, 68.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_06_IronFootbridge", "서쪽 빅토리아 철제 아치교", new Vector3(-28f, 2.4f, 68.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_07_RiversideWindmill", "강변 대풍차 전망 발코니", new Vector3(-39f, 14.2f, 92.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_08_GlassConservatory", "북서쪽 빅토리아 유리 온실", new Vector3(-24f, 1.2f, 114.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_09_GrandCathedralPlaza", "북쪽 쌍첨탑 대성당 광장", new Vector3(0f, 1.4f, 116.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_10_AstrolabeObservatory", "청동 돔 천문대 테라스", new Vector3(32f, 13.5f, 102.0f), beaconMat),
            };
            questMgr.Parcels = parcels.ToArray();

            var goalGo = new GameObject("FinalDeliveryGoalBeacon");
            goalGo.transform.SetParent(questRoot.transform, false);
            goalGo.transform.position = new Vector3(0f, 0.2f, 110f);
            var goalBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            goalBeam.name = "EmeraldGoalPillar";
            goalBeam.transform.SetParent(goalGo.transform, false);
            goalBeam.transform.localPosition = new Vector3(0f, 20f, 0f);
            goalBeam.transform.localScale = new Vector3(3.6f, 20f, 3.6f);
            Object.DestroyImmediate(goalBeam.GetComponent<Collider>());
            goalBeam.GetComponent<Renderer>().sharedMaterial = windMat;
            questMgr.FinalGoalBeacon = goalGo.transform;

            AddParticleEffect(townRoot, "Acropolis_TwilightMagicMotes", new Vector3(0f, 8.0f, 45f),
                ParseHex("#FFE4A0"), ParseHex("#6CE0FF"), 0.14f, 0.35f, 55f, 65f, 6.5f, gravity: -0.02f);

            // =========================================================================
            // 6. SPAWN PLAYABLE VROID ANIME WITCH-COURIER + BROOM HAND IK + CAMERA + HUD!
            // =========================================================================
            var playerRoot = new GameObject("WitchCourier_Player");
            playerRoot.layer = 2;
            playerRoot.transform.position = new Vector3(-1.8f, 0.02f, -14.5f);
            playerRoot.transform.rotation = Quaternion.Euler(0f, 4f, 0f);

            var cc = playerRoot.AddComponent<CharacterController>();
            cc.height = 1.66f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.83f, 0f);
            cc.stepOffset = 0.42f;
            cc.slopeLimit = 52f;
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

            // Baroque Magic Broom inside +Z-forward Pivot WITH Exact Wooden Handle Hand-IK Grip Markers!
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

                // Exact Grip Points flush on the forward wooden broom shaft for Unity Humanoid OnAnimatorIK!
                var gripFront = new GameObject("BroomGripFront").transform;
                gripFront.SetParent(broomPivot.transform, false);
                gripFront.localPosition = new Vector3(-0.025f, 0.005f, 0.42f);
                gripFront.localRotation = Quaternion.Euler(14f, 22f, -72f);

                var gripRear = new GameObject("BroomGripRear").transform;
                gripRear.SetParent(broomPivot.transform, false);
                gripRear.localPosition = new Vector3(0.025f, 0.005f, 0.22f);
                gripRear.localRotation = Quaternion.Euler(14f, -22f, 72f);

                var lookAhead = new GameObject("BroomLookTarget").transform;
                lookAhead.SetParent(broomPivot.transform, false);
                lookAhead.localPosition = new Vector3(0f, 0.58f, 3.2f);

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

            // Main Camera (farClipPlane = 550m to showcase the entire 300m River & Cathedral Metropolis!)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.10f;
            cam.farClipPlane = 550f;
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

            var sysGo = new GameObject("WitchCourier_Systems");
            var audioDir = sysGo.AddComponent<WitchAudioDirector>();
            audioDir.Player = controller;
            audioDir.QuestManager = questMgr;
            audioDir.BgmTracks = new[]
            {
                LoadAudio("BGM_DP_TownLobby_MagicWaltz_Loop.wav"),
                LoadAudio("BGM_DP_Parkour_MountainKing_Loop.wav"),
                LoadAudio("BGM_DP_GothicDistrict_DanseMacabre_Loop.wav"),
                LoadAudio("BGM_DP_ViaductChase_HungarianDance_Loop.wav"),
            };
            audioDir.RainAmbienceLoop = LoadAudio("AMB_DP_RainyLondonNight_Loop.wav");
            audioDir.FootstepCobbleClips = new[]
            {
                LoadAudio("SFX_DP_Footstep_Cobble_01.wav"),
                LoadAudio("SFX_DP_Footstep_Cobble_02.wav"),
                LoadAudio("SFX_DP_Footstep_Cobble_03.wav"),
            };
            audioDir.JumpMagicClip = LoadAudio("SFX_DP_Jump_MagicWhoosh.wav");
            audioDir.LandImpactClip = LoadAudio("SFX_DP_Land_CobbleImpact.wav");
            audioDir.SlideSteamClip = LoadAudio("SFX_DP_Slide_IronSteam.wav");
            audioDir.WallRunLatchClip = LoadAudio("SFX_DP_WallRun_Latch.wav");
            audioDir.DashWhooshClip = LoadAudio("SFX_DP_AirDive_Whoosh.wav");
            audioDir.GaleBoostClip = LoadAudio("SFX_DP_Jump_MagicWhoosh.wav");
            audioDir.ParcelHarpClip = LoadAudio("SFX_DP_LetterCollect_MagicHarp.wav");
            audioDir.BigBenCheckpointClip = LoadAudio("SFX_DP_BigBen_WestminsterChime.wav");
            audioDir.GoalFanfareClip = LoadAudio("SFX_DP_GoalComplete_Fanfare.wav");

            var hud = sysGo.AddComponent<WitchGenshinHUD>();
            hud.Player = controller;
            hud.QuestManager = questMgr;
            hud.AudioDirector = audioDir;

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[WitchAcropolisSceneBuilder] Built v3 300m Grand River Metropolis + Custom Broom-Grip & Dash at {ScenePath}!");

            CaptureMetropolisShowcaseScreenshots(cam, playerRoot.transform, heroAnimator, broomTransform, animClips);
        }

        private static void CaptureMetropolisShowcaseScreenshots(Camera cam, Transform player, Animator heroAnim, Transform broomTr, Dictionary<string, AnimationClip> clips)
        {
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "UnityShowcase");
            Directory.CreateDirectory(outDir);

            Vector3 origPlayerPos = player.position;
            Quaternion origPlayerRot = player.rotation;
            Vector3 origCamPos = cam.transform.position;
            Quaternion origCamRot = cam.transform.rotation;
            float origFov = cam.fieldOfView;

            if (heroAnim != null && clips != null && clips.TryGetValue("Idle_Loop", out var idleClip) && idleClip != null)
                idleClip.SampleAnimation(heroAnim.gameObject, 0.25f);

            // Warmup pass
            RenderShot(cam, new Vector3(-1.6f, 2.25f, -19.2f), new Vector3(-0.4f, 2.4f, 6.0f), null);

            // Shot 1: Grand River, Triple-Arch Stone Bridge, Lantern Riverboats, Windmill & Twin-Spire Cathedral Vista!
            cam.fieldOfView = 58f;
            RenderShot(cam, new Vector3(-42f, 16.5f, 44f), new Vector3(4f, 8.5f, 102f), Path.Combine(outDir, "v3_01_river_bridges_cathedral.png"));

            // Shot 2: North-West Riverside Windmill, Iron Footbridge & Luminous Botanical Glass Conservatory!
            cam.fieldOfView = 56f;
            RenderShot(cam, new Vector3(-8f, 11.5f, 48f), new Vector3(-42f, 9.0f, 102f), Path.Combine(outDir, "v3_02_windmill_glasshouse_bridge.png"));

            // Shot 3: Wide Aerial Panorama of the Entire 300m River & Canal Metropolis!
            cam.fieldOfView = 62f;
            RenderShot(cam, new Vector3(72f, 52f, -12f), new Vector3(-6f, 6f, 76f), Path.Combine(outDir, "v3_03_metropolis_aerial_panorama.png"));

            // Shot 4: South Boulevard with Kiki's Half-Timbered Bakery, Canal Houses, Witch & Distant Cathedral!
            player.position = new Vector3(-1.8f, 0.02f, -14.5f);
            player.rotation = Quaternion.Euler(0f, 4f, 0f);
            cam.fieldOfView = 58f;
            RenderShot(cam, new Vector3(-1.6f, 2.15f, -18.8f), new Vector3(-0.2f, 3.2f, 40f), Path.Combine(outDir, "v3_04_boulevard_bakery_vista.png"));

            player.position = origPlayerPos;
            player.rotation = origPlayerRot;
            cam.transform.position = origCamPos;
            cam.transform.rotation = origCamRot;
            cam.fieldOfView = origFov;
            Debug.Log($"[WitchAcropolisSceneBuilder] Saved 4 v3 Metropolis URP screenshots to {outDir}");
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

        private static Dictionary<string, Material> CreateExpansionCityMaterials()
        {
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var softLit = Shader.Find("LinaStyle/StylizedSoftLit_URP") ?? urpLit;

            // Reuse existing 2K PBR Dieselpunk materials directly!
            var d = new Dictionary<string, Material>
            {
                ["MAT_DP_WeatheredStone"] = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_WeatheredStone.mat"),
                ["MAT_DP_Cobblestone"] = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_Cobblestone.mat"),
                ["MAT_DP_LondonBrick"] = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_LondonBrick.mat"),
                ["MAT_DP_DarkSlateRoof"] = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_DarkSlateRoof.mat"),
                ["MAT_DP_CastIron"] = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_CastIron.mat"),
                ["MAT_DP_AgedWood"] = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_AgedWood.mat"),
                ["MAT_DP_AntiqueBrass"] = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_AntiqueBrass.mat"),
                ["MAT_DP_WarmGaslight"] = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_WarmGaslight.mat"),
            };

            // Grab existing 2K brick/stone/plaster base maps so new European architectural colors have rich PBR texture detail!
            Texture brickBase = d["MAT_DP_LondonBrick"] != null && d["MAT_DP_LondonBrick"].HasProperty("_BaseMap") ? d["MAT_DP_LondonBrick"].GetTexture("_BaseMap") : null;
            Texture brickBump = d["MAT_DP_LondonBrick"] != null && d["MAT_DP_LondonBrick"].HasProperty("_BumpMap") ? d["MAT_DP_LondonBrick"].GetTexture("_BumpMap") : null;
            Texture stoneBase = d["MAT_DP_WeatheredStone"] != null && d["MAT_DP_WeatheredStone"].HasProperty("_BaseMap") ? d["MAT_DP_WeatheredStone"].GetTexture("_BaseMap") : null;
            Texture stoneBump = d["MAT_DP_WeatheredStone"] != null && d["MAT_DP_WeatheredStone"].HasProperty("_BumpMap") ? d["MAT_DP_WeatheredStone"].GetTexture("_BumpMap") : null;

            d["MAT_DP_TerracottaBrick"] = MakeExpPbrMat(urpLit, "MAT_DP_TerracottaBrick", "#C96A48", 0.0f, 0.25f, brickBase, brickBump, Color.black, 0f);
            d["MAT_DP_CreamPlaster"] = MakeExpPbrMat(urpLit, "MAT_DP_CreamPlaster", "#EADEC9", 0.0f, 0.18f, stoneBase, stoneBump, Color.black, 0f);
            d["MAT_DP_RedRoofTile"] = MakeExpPbrMat(urpLit, "MAT_DP_RedRoofTile", "#A84232", 0.05f, 0.35f, brickBase, brickBump, Color.black, 0f);
            d["MAT_DP_VerdigrisCopper"] = MakeExpPbrMat(urpLit, "MAT_DP_VerdigrisCopper", "#3E9888", 0.62f, 0.58f, null, stoneBump, Color.black, 0f);
            d["MAT_DP_BurgundyTrim"] = MakeExpPbrMat(urpLit, "MAT_DP_BurgundyTrim", "#862938", 0.05f, 0.35f, null, null, Color.black, 0f);
            d["MAT_DP_CanvasSail"] = MakeExpPbrMat(urpLit, "MAT_DP_CanvasSail", "#F2E7CF", 0.0f, 0.15f, null, null, Color.black, 0f);
            d["MAT_DP_RoseGlass"] = MakeExpPbrMat(urpLit, "MAT_DP_RoseGlass", "#FF86A6", 0.10f, 0.85f, null, null, ParseHex("#FF6A94"), 2.4f);
            d["MAT_DP_ConservatoryGlass"] = MakeExpPbrMat(urpLit, "MAT_DP_ConservatoryGlass", "#7CF0E6", 0.15f, 0.90f, null, null, ParseHex("#48DFD4"), 1.65f);

            AssetDatabase.SaveAssets();
            return d;
        }

        private static Material MakeExpPbrMat(Shader sh, string name, string hex, float metallic, float smoothness,
            Texture baseMap, Texture bumpMap, Color emitCol, float emitMult)
        {
            string p = $"{WitchMatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            else m.shader = sh;

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", ParseHex(hex));
            if (baseMap != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", baseMap);
            if (bumpMap != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", bumpMap); m.EnableKeyword("_NORMALMAP"); }
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (emitMult > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emitCol * emitMult);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Dictionary<string, GameObject> ConfigureExpansionModels(Dictionary<string, Material> mats)
        {
            var dict = new Dictionary<string, GameObject>();
            string[] names =
            {
                "SM_DP_GrandRiverBridge_32m",
                "SM_DP_IronFootbridge_24m",
                "SM_DP_CanalBridge_18m",
                "SM_DP_GrandCathedral_Spire",
                "SM_DP_Riverside_Windmill_Tower",
                "SM_DP_Windmill_Sails",
                "SM_DP_Victorian_GlassConservatory",
                "SM_DP_TimberFrame_Bakery_F",
                "SM_DP_SteppedGable_CanalHouse_G",
                "SM_DP_CopperDome_Observatory_H",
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
                    foreach (var kv in mats)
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
            AddWarmPointLight(boat.transform, "BoatLantern", new Vector3(0f, 2.0f, 4.3f), ParseHex("#FFD480"), 7.5f, 16f);
            var mover = boat.AddComponent<FloatingRiverBoat>();
            mover.PointA = ptA;
            mover.PointB = ptB;
            mover.Speed = speed;
        }

        private static void CreateGroundSlab(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateQuayBorder(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateWaterPlane(Transform parent, string name, Vector3 pos, Vector3 scale, Material waterMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            // Unity Primitive Plane is 10x10 units -> divide by 10!
            go.transform.localScale = new Vector3(scale.x * 0.1f, 1f, scale.z * 0.1f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (waterMat != null) go.GetComponent<Renderer>().sharedMaterial = waterMat;
        }

        private static Material CreateTiledCobbleGroundMaterial()
        {
            var cobbleMat = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_Cobblestone.mat");
            string p = $"{WitchMatDir}/MAT_Acropolis_GroundTiled.mat";
            var gMat = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (gMat == null)
            {
                gMat = cobbleMat != null ? new Material(cobbleMat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(gMat, p);
            }
            if (gMat.HasProperty("_BaseMap")) gMat.SetTextureScale("_BaseMap", new Vector2(40f, 40f));
            if (gMat.HasProperty("_BumpMap")) gMat.SetTextureScale("_BumpMap", new Vector2(40f, 40f));
            EditorUtility.SetDirty(gMat);
            return gMat;
        }

        private static Material CreateRiverWaterMaterial()
        {
            string matPath = $"{WitchMatDir}/MAT_Acropolis_RiverWater.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var sh = Shader.Find("WitchCourier/AcropolisRiverWater_URP") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;
            EditorUtility.SetDirty(mat);
            return mat;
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
                                ti.alphaIsTransparency = true;
                                ti.sRGBTexture = true;
                                ti.maxTextureSize = 2048;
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

        private static Dictionary<string, AnimationClip> ConfigureQuaterniusHumanoidClips()
        {
            string animFbx = $"{WitchArtDir}/Models/AN_WitchLocomotion_CC0.fbx";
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
                        // Pin ground locomotion clips cleanly to feet (Y=0); keep BroomRide's natural seat height!
                        bool isBroom = c.name.Contains("BroomRide");
                        c.keepOriginalPositionY = isBroom;
                        c.heightFromFeet = !isBroom;
                        defClips[i] = c;
                    }
                    importer.clipAnimations = defClips;
                    importer.SaveAndReimport();
                }
            }

            var clips = new Dictionary<string, AnimationClip>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(animFbx))
            {
                if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                {
                    string cleanName = ac.name.Contains("|") ? ac.name.Substring(ac.name.IndexOf('|') + 1) : ac.name;
                    clips[cleanName] = ac;
                    Debug.Log($"[WitchAcropolisSceneBuilder] Loaded Humanoid Clip: '{cleanName}' (len={ac.length:F2}s, loop={ac.isLooping})");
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

            // CRITICAL: Enable IK Pass on Base Layer so Unity invokes OnAnimatorIK for Broom Hand-Grip IK!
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
            if (clips.TryGetValue("Idle_Loop", out var cIdle)) tree.AddChild(cIdle, 0.0f);
            if (clips.TryGetValue("Walk_Loop", out var cWalk)) tree.AddChild(cWalk, 3.0f);
            if (clips.TryGetValue("Jog_Fwd_Loop", out var cJog)) tree.AddChild(cJog, 6.6f);
            if (clips.TryGetValue("Sprint_Loop", out var cSprint)) tree.AddChild(cSprint, 10.8f);
            locoState.motion = tree;
            sm.defaultState = locoState;

            var airState = sm.AddState("Airborne", new Vector3(540, 40, 0));
            if (clips.TryGetValue("Jump_Loop", out var cJumpLoop)) airState.motion = cJumpLoop;

            // Custom Iconic Side-Saddle + Forward-Lean Broom-Grip Animation!
            var broomState = sm.AddState("BroomRide", new Vector3(400, -100, 0));
            if (clips.TryGetValue("Witch_BroomRide_Loop", out var cBroom)) broomState.motion = cBroom;

            var slideState = sm.AddState("Slide", new Vector3(260, 180, 0));
            if (clips.TryGetValue("Crouch_Fwd_Loop", out var cSlide)) slideState.motion = cSlide;

            // Custom Snappy Genshin/WuWa Forward Dash-Lunge (NO somersault roll!)
            var dashState = sm.AddState("Dash", new Vector3(540, 180, 0));
            if (clips.TryGetValue("Witch_ArcaneDash_Lunge", out var cDashLunge)) dashState.motion = cDashLunge;
            else if (clips.TryGetValue("Sprint_Loop", out var cSpr)) dashState.motion = cSpr;
            dashState.speed = 1.85f;

            var galeState = sm.AddState("GaleCast", new Vector3(540, -180, 0));
            if (clips.TryGetValue("Spell_Simple_Shoot", out var cSpell)) galeState.motion = cSpell;
            galeState.speed = 1.35f;

            // Clean crossfades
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

            // Forward Dash-Lunge seamlessly blends right into Sprint!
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
            if (mat.HasProperty("_MainColor")) mat.SetColor("_MainColor", ParseHex("#FFD468"));
            if (mat.HasProperty("_SecondaryColor")) mat.SetColor("_SecondaryColor", ParseHex("#FFF4C0"));
            if (mat.HasProperty("_Opacity")) mat.SetFloat("_Opacity", 0.42f);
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
                AddFittedBoxCollider(go);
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
            cyl.transform.localScale = new Vector3(radius * 1.4f, height * 0.5f, radius * 1.4f);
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

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "QuestLightBeam";
            pillar.transform.SetParent(go.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 14f, 0f);
            pillar.transform.localScale = new Vector3(0.85f, 14f, 0.85f);
            Object.DestroyImmediate(pillar.GetComponent<Collider>());
            pillar.GetComponent<Renderer>().sharedMaterial = beaconMat;

            AddWarmPointLight(go.transform, "ParcelLight", new Vector3(0f, 1.4f, 0f), ParseHex("#FFD468"), 5.5f, 12f);
            var burst = AddParticleEffect(go.transform, "CollectBurst", new Vector3(0f, 1.2f, 0f),
                ParseHex("#FFE070"), ParseHex("#6CE0FF"), 0.24f, 5.5f, 0f, 0.4f, 0.75f, gravity: 0.1f, startOnAwake: false, burstCount: 36);

            parcel.VisualFloatingRoot = visRoot;
            parcel.PillarBeam = pillar;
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
                    ti.alphaIsTransparency = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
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
            list.RemoveAll(s => s.path == scenePath);
            list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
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
