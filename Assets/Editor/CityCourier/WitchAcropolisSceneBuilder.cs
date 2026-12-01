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
    /// One-click AA Open-Town Scene Builder for "Witch Courier: Acropolis" (Genshin x Wuthering Waves vertical slice).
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

            // 1. Setup VRoid Anime Hero Cel/MToon Materials, Humanoid Rig, Baroque Broom & CC0 Humanoid Animator!
            var witchMaterials = CreateWitchHeroAndPropMaterials();
            var witchModelPrefab = ConfigureVRoidHeroModel(witchMaterials);
            var broomModelPrefab = ConfigureMagicBroomModel(witchMaterials);
            var animClips = ConfigureQuaterniusHumanoidClips();
            var animatorController = BuildWitchHumanoidAnimatorController(animClips);

            // 2. Setup Stylized Twilight Skybox & URP ACES + Bloom Post-Processing Profile!
            var skyboxMat = CreateTwilightSkyboxMaterial();
            var windMat = CreateArcaneWindMaterial();
            var beaconMat = CreateBeaconGlowMaterial();
            var volumeProfile = CreateOrUpdateVolumeProfile();

            // Tune MAT_DP_WarmGaslight for rich ACES Filmic golden-amber glow
            var warmMat = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_WarmGaslight.mat");
            if (warmMat != null)
            {
                if (warmMat.HasProperty("_BaseColor")) warmMat.SetColor("_BaseColor", ParseHex("#FFA838"));
                if (warmMat.HasProperty("_EmissionColor")) warmMat.SetColor("_EmissionColor", ParseHex("#FF8A18"));
                if (warmMat.HasProperty("_EmissionStrength")) warmMat.SetFloat("_EmissionStrength", 2.35f);
                EditorUtility.SetDirty(warmMat);
            }

            // 3. Create Brand New Open-Town Scene!
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Twilight Lighting & Fog (Genshin/Ghibli Evening Glow!)
            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ParseHex("#485D8E");
            RenderSettings.ambientEquatorColor = ParseHex("#644D5E");
            RenderSettings.ambientGroundColor = ParseHex("#26222B");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ParseHex("#24283D");
            RenderSettings.fogDensity = 0.0052f;

            // Warm Dusk Key Sun
            var sunGo = new GameObject("Twilight Key Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = ParseHex("#FFD8A8");
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sunGo.transform.rotation = Quaternion.Euler(34f, -38f, 0f);

            // Cool Moonlight Rim Fill Directional Light
            var moonGo = new GameObject("Moonlight Rim Fill");
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = ParseHex("#789EF0");
            moon.intensity = 0.48f;
            moon.shadows = LightShadows.None;
            moonGo.transform.rotation = Quaternion.Euler(48f, 145f, 0f);

            // Global URP Post-Processing Volume (ACES + Bloom + Vignette!)
            var volGo = new GameObject("Global PostProcess Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = volumeProfile;

            // =========================================================================
            // 4. BUILD THE LIVING 1900s GOTHIC x DIESELPUNK OPEN TOWN ("ACROPOLIS")
            // =========================================================================
            var townRoot = new GameObject("Acropolis Open Town").transform;
            var cobbleMat = AssetDatabase.LoadAssetAtPath<Material>($"{DpMatDir}/MAT_DP_Cobblestone.mat");

            // Seamless 180x180m Cobblestone City Ground Base aligned at exact Y = 0.00m top surface!
            var baseGround = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseGround.name = "Acropolis_CobbleGroundBase";
            baseGround.transform.SetParent(townRoot, false);
            baseGround.transform.position = new Vector3(0f, -0.50f, 16f);
            baseGround.transform.localScale = new Vector3(180f, 1.0f, 180f);
            if (cobbleMat != null)
            {
                var gMat = new Material(cobbleMat);
                gMat.name = "MAT_Acropolis_GroundTiled";
                if (gMat.HasProperty("_BaseMap")) gMat.SetTextureScale("_BaseMap", new Vector2(36f, 36f));
                if (gMat.HasProperty("_BumpMap")) gMat.SetTextureScale("_BumpMap", new Vector2(36f, 36f));
                AssetDatabase.CreateAsset(gMat, $"{WitchMatDir}/MAT_Acropolis_GroundTiled.mat");
                baseGround.GetComponent<Renderer>().sharedMaterial = gMat;
            }

            // A) Central Main Boulevard (Z = -28 .. +68)
            var roadRoot = new GameObject("01_MainBoulevard").transform;
            roadRoot.SetParent(townRoot, false);
            for (int z = -28; z <= 68; z += 8)
            {
                PlaceDpPrefab("Civil/PF_DP_CobbleRoad_8m", roadRoot, new Vector3(0f, 0f, z), 0f);
                // Strip bumpy MeshCollider from ground tram rails so running across Main Boulevard is silky smooth!
                var track = PlaceDpPrefab("Railway/PF_DP_RailwayTrack_10m", roadRoot, new Vector3(0f, 0.02f, z), 0f);
                StripAllColliders(track);
            }
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", roadRoot, new Vector3(-15f, 0.01f, 6f), 0f);
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", roadRoot, new Vector3(-27f, 0.01f, 6f), 0f);
            PlaceDpPrefab("Civil/PF_DP_CobblePlaza_12m", roadRoot, new Vector3(16f, 0.01f, 14f), 0f);

            PlaceDpPrefab("Props/PF_DP_SteamPipe_OverheadArch", roadRoot, new Vector3(0f, 0f, -6f), 0f);
            PlaceDpPrefab("Buildings/PF_DP_TownArchGate", roadRoot, new Vector3(0f, 0f, 18f), 0f, addClimbCollider: true);
            PlaceDpPrefab("Props/PF_DP_SteamPipe_OverheadArch", roadRoot, new Vector3(0f, 0f, 48f), 0f);

            // B) West District: Fountain Square, Witch Atelier, Gothic Clocktower, Mansard Shops
            var westRoot = new GameObject("02_WestDistrict_FountainAndClocktower").transform;
            westRoot.SetParent(townRoot, false);

            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", westRoot, new Vector3(-9.6f, 0f, -15f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", westRoot, new Vector3(-9.8f, 0f, -6.2f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", westRoot, new Vector3(-10.4f, 0f, 17.5f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", westRoot, new Vector3(-9.6f, 0f, 25.4f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", westRoot, new Vector3(-9.6f, 0f, 43.5f), 90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", westRoot, new Vector3(-9.8f, 0f, 52.5f), 90f, addClimbCollider: true);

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

            PlaceDpPrefab("Civil/PF_DP_StoneStaircase_Wide", westRoot, new Vector3(-26.5f, 0f, -5.5f), 180f);
            PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", westRoot, new Vector3(-22.5f, 0f, -10.5f), 0f);
            PlaceDpPrefab("Civil/PF_DP_RetainingWall_8m", westRoot, new Vector3(-24.5f, 0f, 15.5f), 180f);

            // C) East District: Mansard Shops, London Brick Terraces & Boiler Factory
            var eastRoot = new GameObject("03_EastDistrict_ShopsAndBoilerFactory").transform;
            eastRoot.SetParent(townRoot, false);

            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", eastRoot, new Vector3(9.8f, 0f, -15.5f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", eastRoot, new Vector3(9.6f, 0f, -6.5f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", eastRoot, new Vector3(9.6f, 0f, 1.8f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", eastRoot, new Vector3(10.6f, 0f, 10.6f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", eastRoot, new Vector3(9.6f, 0f, 22.8f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", eastRoot, new Vector3(9.6f, 0f, 43.2f), -90f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_CornerTurret_C", eastRoot, new Vector3(10.6f, 0f, 52.0f), -90f, addClimbCollider: true);

            var factory = PlaceDpPrefab("Buildings/PF_DP_BoilerFactory_Hall", eastRoot, new Vector3(24.5f, 0f, 15.5f), -90f, addClimbCollider: true);
            if (factory != null)
            {
                AddParticleEffect(factory.transform, "FactorySmokestackPlume", new Vector3(4.8f, 19.2f, 3.4f),
                    new Color(0.75f, 0.72f, 0.78f, 0.38f), new Color(0.35f, 0.36f, 0.42f, 0f), 1.4f, 4.2f, 16f, 0.9f, 5.5f, gravity: -0.08f);
            }

            PlaceDpPrefab("Buildings/PF_DP_House_TallBrick_D", eastRoot, new Vector3(24f, 0f, -4f), 0f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", eastRoot, new Vector3(24f, 0f, 42f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_Mansard_Shop_A", westRoot, new Vector3(-24f, 0f, 44f), 180f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_House_GothicGable_B", westRoot, new Vector3(-25f, 0f, -18f), 0f, addClimbCollider: true);
            PlaceDpPrefab("Buildings/PF_DP_ClockTower_Gothic", eastRoot, new Vector3(28f, 0f, 55f), -45f, addClimbCollider: true);

            // D) Elevated Cross-Town Stone Arch Viaduct + Station Canopy + Kinematic Moving 999 Train & Tram!
            var railRoot = new GameObject("04_ElevatedViaduct_And_MovingTrains").transform;
            railRoot.SetParent(townRoot, false);
            for (int x = -64; x <= 64; x += 16)
            {
                PlaceDpPrefab("Railway/PF_DP_Viaduct_Arch_16m", railRoot, new Vector3(x, 0f, 32f), 90f);
                var vTrack = PlaceDpPrefab("Railway/PF_DP_RailwayTrack_10m", railRoot, new Vector3(x, 8.40f, 32f), 90f);
                StripAllColliders(vTrack);
            }
            var station = PlaceDpPrefab("Railway/PF_DP_Station_Canopy_16m", railRoot, new Vector3(-16f, 7.65f, 26.2f), 90f);
            if (station != null)
                AddWarmPointLight(station.transform, "StationWarmLight", new Vector3(0f, 4.2f, 0f), ParseHex("#FFC870"), 9f, 22f);

            // Moving 999 Train with proper Kinematic Rigidbody + BoxCollider (zero PhysX non-convex jitter!)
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
            trainMover.StartPoint = new Vector3(-64f, 8.95f, 32f);
            trainMover.EndPoint = new Vector3(78f, 8.95f, 32f);
            trainMover.Speed = 12.5f;
            var whistleSrc = trainRoot.AddComponent<AudioSource>();
            whistleSrc.spatialBlend = 0.75f;
            whistleSrc.maxDistance = 85f;
            trainMover.WhistleSource = whistleSrc;
            trainMover.WhistleClip = LoadAudio("SFX_DP_SteamLocomotive_Whistle.wav");

            // Moving Chibitic Old Tram with Kinematic Rigidbody + BoxCollider!
            var tramGo = PlaceDpPrefab("Vehicles/PF_DP_OldTram_Chibitic", railRoot, new Vector3(0f, 0.56f, 5f), 0f);
            if (tramGo != null)
            {
                StripAllColliders(tramGo);
                AddKinematicBoxCollider(tramGo, new Vector3(0f, 1.55f, 0f), new Vector3(2.4f, 3.1f, 8.2f));
                AddWarmPointLight(tramGo.transform, "TramHeadlightFront", new Vector3(0f, 1.6f, 4.8f), ParseHex("#FFD480"), 9f, 18f);
                var tramMover = tramGo.AddComponent<MovingOldTram>();
                tramMover.PointA = new Vector3(0f, 0.56f, -20f);
                tramMover.PointB = new Vector3(0f, 0.56f, 52f);
                tramMover.Speed = 6.8f;
                var bellSrc = tramGo.AddComponent<AudioSource>();
                bellSrc.spatialBlend = 0.75f;
                bellSrc.maxDistance = 55f;
                tramMover.BellSource = bellSrc;
                tramMover.BellClip = LoadAudio("SFX_DP_OldTram_BrassBell.wav");
            }

            // E) Street Dressing with Clean Solid Colliders (no ghosting through benches, stalls, trees, fences!)
            var propsRoot = new GameObject("05_StreetDressing_And_CC0_Props").transform;
            propsRoot.SetParent(townRoot, false);

            for (int z = -22; z <= 58; z += 12)
            {
                var lLamp = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", propsRoot, new Vector3(-4.3f, 0.16f, z), 90f, addSolidBox: true);
                var rLamp = PlaceDpPrefab("Props/PF_DP_VictorianLamp_Double", propsRoot, new Vector3(4.3f, 0.16f, z), 90f, addSolidBox: true);
                if (z >= -12 && z <= 42)
                {
                    if (lLamp != null) AddWarmPointLight(lLamp.transform, "GasGlow", new Vector3(0f, 4.15f, 0f), ParseHex("#FFB95E"), 6.2f, 15f);
                    if (rLamp != null) AddWarmPointLight(rLamp.transform, "GasGlow", new Vector3(0f, 4.15f, 0f), ParseHex("#FFB95E"), 6.2f, 15f);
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
            PlaceDpPrefab("Props/PF_DP_ParkBench_Victorian", propsRoot, new Vector3(-16.5f, 0f, 1.2f), 0f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_ParkBench_Victorian", propsRoot, new Vector3(-16.5f, 0f, 10.8f), 180f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_WoodenHandcart", propsRoot, new Vector3(4.9f, 0.16f, -2.5f), -24f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_PostBox_Victorian", propsRoot, new Vector3(4.8f, 0.16f, 6.2f), -90f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_MagicBroom_Rack", propsRoot, new Vector3(-5.0f, 0.16f, -9.2f), 90f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_GothicFence_4m", propsRoot, new Vector3(-21.0f, 0f, 14.5f), 0f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_IronGate_Pillar", propsRoot, new Vector3(-18.6f, 0f, 14.5f), 0f, addSolidBox: true);
            PlaceDpPrefab("Props/PF_DP_Bollard_Chain_3m", propsRoot, new Vector3(-5.1f, 0.16f, 14.2f), 90f, addSolidBox: true);

            // Poly Haven CC0 Studio-Scan Props with clean solid colliders!
            PlacePolyHavenModel("CoffeeCart_01", propsRoot, new Vector3(-12.2f, 0f, 13.8f), 135f, 1.0f);
            PlacePolyHavenModel("wooden_crate_01", propsRoot, new Vector3(5.3f, 0.16f, 9.4f), 18f, 1.0f);
            PlacePolyHavenModel("wine_barrel_01", propsRoot, new Vector3(5.6f, 0.16f, 10.8f), 0f, 1.0f);
            PlacePolyHavenModel("painted_wooden_bench", propsRoot, new Vector3(-13.0f, 0f, 2.2f), 45f, 1.0f);
            PlacePolyHavenModel("concrete_cat_statue", propsRoot, new Vector3(-6.2f, 0.16f, -9.0f), 120f, 1.6f);
            PlacePolyHavenModel("fire_hydrant", propsRoot, new Vector3(4.6f, 0.16f, 18.8f), 0f, 1.0f);
            PlacePolyHavenModel("vintage_suitcase", propsRoot, new Vector3(-14.2f, 8.80f, 27.0f), 30f, 1.2f);
            PlacePolyHavenModel("Barrel_01", propsRoot, new Vector3(17.5f, 0f, 12.2f), 0f, 1.0f);
            PlacePolyHavenModel("tool_cart", propsRoot, new Vector3(-23.2f, 0f, 6.5f), 75f, 1.0f);

            // F) 4 Glowing Genshin Anemo-Style Arcane Wind Updraft Currents (smooth controlled lift!)
            var windRoot = new GameObject("06_ArcaneWindCurrents").transform;
            windRoot.SetParent(townRoot, false);
            CreateWindCurrent(windRoot, "WindCurrent_PlazaToStation", new Vector3(-12.5f, 0f, 19.5f), 2.3f, 15.5f, windMat);
            CreateWindCurrent(windRoot, "WindCurrent_BoulevardToRoof", new Vector3(4.5f, 0f, 12.5f), 2.1f, 14.5f, windMat);
            CreateWindCurrent(windRoot, "WindCurrent_EastToViaduct", new Vector3(14.5f, 0f, 24.5f), 2.3f, 15.5f, windMat);
            CreateWindCurrent(windRoot, "WindCurrent_ClocktowerAscent", new Vector3(-19.5f, 0f, 15.5f), 2.4f, 21.0f, windMat);

            // G) 6 Glowing Golden Genshin Quest Delivery Parcels + Final Fountain Goal Shrine
            var questRoot = new GameObject("07_DeliveryQuestWaypoints");
            questRoot.transform.SetParent(townRoot, false);
            var questMgr = questRoot.AddComponent<DeliveryQuestManager>();

            var parcels = new List<DeliveryParcel>
            {
                CreateDeliveryParcel(questRoot.transform, "Parcel_01_MainBoulevardGate", "중앙 대로 아크로폴리스 게이트", new Vector3(0f, 0.8f, 13.5f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_02_FountainPlaza", "서쪽 광장 2단 분수대", new Vector3(-16.5f, 1.0f, 1.8f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_03_EastMansardRoof", "동쪽 만사드 상점가 지붕", new Vector3(9.6f, 13.9f, -6.5f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_04_ElevatedStation", "고가 석조 철교 999 역 플랫폼", new Vector3(-15.5f, 9.2f, 26.2f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_05_ViaductCenter", "석조 아치 고가철교 중앙", new Vector3(8.0f, 9.3f, 32.0f), beaconMat),
                CreateDeliveryParcel(questRoot.transform, "Parcel_06_ClocktowerBelfry", "고딕 시계탑 전망 테라스", new Vector3(-21.0f, 17.5f, 19.5f), beaconMat),
            };
            questMgr.Parcels = parcels.ToArray();

            var goalGo = new GameObject("FinalDeliveryGoalBeacon");
            goalGo.transform.SetParent(questRoot.transform, false);
            goalGo.transform.position = new Vector3(-16.5f, 0.2f, 6.0f);
            var goalBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            goalBeam.name = "EmeraldGoalPillar";
            goalBeam.transform.SetParent(goalGo.transform, false);
            goalBeam.transform.localPosition = new Vector3(0f, 16f, 0f);
            goalBeam.transform.localScale = new Vector3(3.4f, 16f, 3.4f);
            Object.DestroyImmediate(goalBeam.GetComponent<Collider>());
            goalBeam.GetComponent<Renderer>().sharedMaterial = windMat;
            questMgr.FinalGoalBeacon = goalGo.transform;

            AddParticleEffect(townRoot, "Acropolis_TwilightMagicMotes", new Vector3(0f, 6.5f, 14f),
                ParseHex("#FFE4A0"), ParseHex("#6CE0FF"), 0.12f, 0.35f, 45f, 34f, 6.5f, gravity: -0.02f);

            // =========================================================================
            // 5. SPAWN PLAYABLE VROID ANIME WITCH-COURIER HEROINE + HUMANOID ANIMATOR + CAMERA + HUD!
            // =========================================================================
            var playerRoot = new GameObject("WitchCourier_Player");
            playerRoot.layer = 2; // Ignore Raycast
            // Place cleanly on the Cobblestone Boulevard surface (Y = 0.02m, feet grounded at Y = 0!)
            playerRoot.transform.position = new Vector3(-1.8f, 0.02f, -14.5f);
            playerRoot.transform.rotation = Quaternion.Euler(0f, 4f, 0f);

            var cc = playerRoot.AddComponent<CharacterController>();
            cc.height = 1.66f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.83f, 0f);
            cc.stepOffset = 0.40f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.02f;

            var controller = playerRoot.AddComponent<WitchCourierController>();

            // Instantiate VRoid Anime Heroine (Victoria Rubin CC0 + Baroque Witch Hat) facing exact +Z forward!
            GameObject visualGo = null;
            Animator heroAnimator = null;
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
                controller.VisualRoot = visualGo.transform;
            }

            // Attach Baroque Magic Broom inside a clean +Z-forward Pivot (inner FBX rotated -90 deg X so lantern=+Z front, bristles=-Z back!)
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

                // Attach soft celestial lantern glow directly to the broom's front crystal tip!
                AddWarmPointLight(broomPivot.transform, "WitchLanternGlow", new Vector3(0f, -0.05f, 0.88f), ParseHex("#C2F4FF"), 1.35f, 7.5f);
                broomTransform = broomPivot.transform;
            }

            // Genshin/WuWa Magic Particle Trails
            var broomVfx = AddParticleEffect(playerRoot.transform, "VFX_BroomMagicSparkles", new Vector3(0f, 0.72f, -0.55f),
                ParseHex("#6CE0FF"), ParseHex("#FFE490"), 0.14f, 1.4f, 48f, 0.25f, 0.85f, gravity: 0.02f, startOnAwake: true);
            var dashVfx = AddParticleEffect(playerRoot.transform, "VFX_ArcaneDashBurst", new Vector3(0f, 0.92f, 0f),
                ParseHex("#6CE0FF"), ParseHex("#FFFFFF"), 0.22f, 4.2f, 0f, 0.32f, 0.45f, gravity: 0f, startOnAwake: false, burstCount: 28);
            var galeVfx = AddParticleEffect(playerRoot.transform, "VFX_ArcaneGaleRing", new Vector3(0f, 0.30f, 0f),
                ParseHex("#80F4FF"), ParseHex("#FFD478"), 0.28f, 5.8f, 0f, 0.80f, 0.62f, gravity: -0.22f, startOnAwake: false, burstCount: 40);

            var driver = playerRoot.AddComponent<WitchAnimatorDriver>();
            driver.Controller = controller;
            driver.ArmatureRoot = visualGo != null ? visualGo.transform : playerRoot.transform;
            driver.HumanoidAnimator = heroAnimator;
            driver.MagicBroomTransform = broomTransform;
            driver.BroomSparkleVFX = broomVfx;
            driver.DashBurstVFX = dashVfx;
            driver.GaleBurstVFX = galeVfx;

            PrefabUtility.SaveAsPrefabAsset(playerRoot, $"{WitchPrefDir}/PF_WitchCourier_Player.prefab");

            // Main Camera (Genshin 3rd-Person Orbit Action Camera with URP Post-Processing ON!)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.10f;
            cam.farClipPlane = 350f;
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

            // Wire QuestManager, AudioDirector, and Genshin HUD!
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
            Debug.Log($"[WitchAcropolisSceneBuilder] Built v2 VRoid Hero + CC0 Humanoid Acropolis Open Town at {ScenePath}!");

            // Sample Idle & Broom Ride poses cleanly to render 5 genuine Unity URP showcase screenshots!
            CaptureLiveShowcaseScreenshots(cam, playerRoot.transform, heroAnimator, broomTransform, animClips);
        }

        [MenuItem("Tools/Witch Courier/Capture URP Showcase Screenshots")]
        public static void CaptureFromActiveScene()
        {
            var cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            var player = Object.FindAnyObjectByType<WitchCourierController>();
            var driver = Object.FindAnyObjectByType<WitchAnimatorDriver>();
            if (cam != null && player != null)
            {
                var clips = ConfigureQuaterniusHumanoidClips();
                CaptureLiveShowcaseScreenshots(cam, player.transform, driver != null ? driver.HumanoidAnimator : null,
                    driver != null ? driver.MagicBroomTransform : null, clips);
            }
        }

        private static void CaptureLiveShowcaseScreenshots(Camera cam, Transform player, Animator heroAnim, Transform broomTr, Dictionary<string, AnimationClip> clips)
        {
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "UnityShowcase");
            Directory.CreateDirectory(outDir);

            Vector3 origPlayerPos = player.position;
            Quaternion origPlayerRot = player.rotation;
            Vector3 origCamPos = cam.transform.position;
            Quaternion origCamRot = cam.transform.rotation;
            float origFov = cam.fieldOfView;
            Vector3 origBroomPos = broomTr != null ? broomTr.localPosition : Vector3.zero;
            Quaternion origBroomRot = broomTr != null ? broomTr.localRotation : Quaternion.identity;

            // Pose Victoria into natural CC0 Idle_Loop for ground shots!
            if (heroAnim != null && clips != null && clips.TryGetValue("Idle_Loop", out var idleClip) && idleClip != null)
                idleClip.SampleAnimation(heroAnim.gameObject, 0.25f);

            // Warmup render pass
            RenderShot(cam, new Vector3(-1.6f, 2.25f, -19.2f), new Vector3(-0.4f, 2.4f, 6.0f), null);

            // Shot 1: True Genshin/WuWa 3rd-Person Gameplay View behind grounded VRoid Witch facing +Z down Main Boulevard!
            player.position = new Vector3(-1.8f, 0.02f, -13.5f);
            player.rotation = Quaternion.Euler(0f, 6f, 0f);
            cam.fieldOfView = 58f;
            RenderShot(cam, new Vector3(-1.65f, 2.10f, -17.6f), new Vector3(-0.6f, 2.15f, 8.0f), Path.Combine(outDir, "unity_01_gameplay_boulevard.png"));

            // Shot 2: Front-3/4 In-Game Close-Up Anime Portrait of Victoria Rubin in Baroque Witch Hat under Twilight Lamps!
            player.position = new Vector3(-2.4f, 0.02f, -10.5f);
            player.rotation = Quaternion.Euler(0f, 160f, 0f);
            cam.fieldOfView = 36f;
            RenderShot(cam, new Vector3(-1.45f, 1.48f, -13.15f), new Vector3(-2.35f, 1.32f, -10.5f), Path.Combine(outDir, "unity_02_witch_cel_portrait.png"));

            // Shot 3: Wide Open West Fountain Plaza Hero Vista
            player.position = new Vector3(-12.2f, 0.02f, 2.5f);
            player.rotation = Quaternion.Euler(0f, -48f, 0f);
            cam.fieldOfView = 60f;
            RenderShot(cam, new Vector3(-7.6f, 2.55f, -1.2f), new Vector3(-19.5f, 4.6f, 11.5f), Path.Combine(outDir, "unity_03_fountain_clocktower_plaza.png"));

            // Shot 4: Mid-Air Magic Broom Riding Action Shot right over Main Boulevard (horizontal broom!)
            if (broomTr != null)
            {
                broomTr.localPosition = new Vector3(0f, 0.62f, 0.14f);
                broomTr.localRotation = Quaternion.Euler(-4f, 0f, -8f);
            }
            player.position = new Vector3(-2.6f, 4.8f, 4.5f);
            player.rotation = Quaternion.Euler(0f, 16f, 0f);
            cam.fieldOfView = 58f;
            RenderShot(cam, new Vector3(-5.8f, 5.8f, 1.2f), new Vector3(-2.4f, 5.6f, 4.8f), Path.Combine(outDir, "unity_05_broom_flight_action.png"));

            // Shot 5: High Aerial Rooftop & Elevated Viaduct 999 Steam Train Vista!
            player.position = new Vector3(-5.5f, 12.2f, 12.5f);
            player.rotation = Quaternion.Euler(0f, 16f, 0f);
            cam.fieldOfView = 64f;
            RenderShot(cam, new Vector3(-7.5f, 13.8f, 6.2f), new Vector3(-3.5f, 10.5f, 30.0f), Path.Combine(outDir, "unity_04_rooftop_viaduct_999train.png"));

            // Restore exact scene start transform & Idle pose
            if (heroAnim != null && clips != null && clips.TryGetValue("Idle_Loop", out idleClip) && idleClip != null)
                idleClip.SampleAnimation(heroAnim.gameObject, 0f);
            if (broomTr != null)
            {
                broomTr.localPosition = origBroomPos;
                broomTr.localRotation = origBroomRot;
            }
            player.position = origPlayerPos;
            player.rotation = origPlayerRot;
            cam.transform.position = origCamPos;
            cam.transform.rotation = origCamRot;
            cam.fieldOfView = origFov;
            Debug.Log($"[WitchAcropolisSceneBuilder] Saved 5 polished v2 Unity URP screenshots to {outDir}");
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

        private static Dictionary<string, Material> CreateWitchHeroAndPropMaterials()
        {
            var celShader = Shader.Find("WitchCourier/GenshinCelOutline_URP") ?? Shader.Find("Universal Render Pipeline/Lit");
            var overlayShader = Shader.Find("WitchCourier/GenshinAnimeOverlay_URP") ?? Shader.Find("Universal Render Pipeline/Unlit");

            var d = new Dictionary<string, Material>();

            // 1. Load exact VRoid MToon manifest for Victoria Rubin (all 16 anime materials with artist-painted textures!)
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
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
                            if (m.HasProperty("_ShadeColor")) m.SetColor("_ShadeColor", shadeCol);
                            if (m.HasProperty("_FaceMode")) m.SetFloat("_FaceMode", isFaceOrEye ? 1.0f : 0.0f);
                            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", isAlphaMask ? 1.0f : 0.0f);
                            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", Mathf.Clamp(entry.alphaCutoff, 0.35f, 0.55f));
                            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", entry.doubleSided ? 0f : 2f); // 0 = Off (Double Sided), 2 = Back
                            if (m.HasProperty("_AmbientFill")) m.SetFloat("_AmbientFill", isFaceOrEye ? 0.84f : 0.74f);
                            if (m.HasProperty("_BaseColor") && entry.name.Contains("Face_00_SKIN"))
                                m.SetColor("_BaseColor", new Color(0.95f, 0.94f, 0.94f, 1f));
                            if (m.HasProperty("_SpecStrength")) m.SetFloat("_SpecStrength", isHair ? 0.32f : (isFaceOrEye ? 0.0f : 0.18f));
                            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", isFaceOrEye ? 0.18f : 0.52f);
                            if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", ParseHex("#FFE4BA"));

                            // Delicate rose-plum ink outlines ONLY on Face skin, Body skin, Dress & Shoes (zero outline on eyes/hair masks!)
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

            // 2. Baroque Witch Hat Materials (harmonized with Victoria's ivory/rose/gold dress!)
            d["MAT_WitchHat_Velvet"] = MakeCelMat(celShader, "MAT_WitchHat_Velvet", "#2D1E42", "#170E24", null, 0.25f, 0.62f, 0.0015f, Color.black, 0f, doubleSided: true);
            d["MAT_WitchHat_GoldTrim"] = MakeCelMat(celShader, "MAT_WitchHat_GoldTrim", "#F5CB62", "#9A742B", null, 1.10f, 0.85f, 0.0012f, Color.black, 0f, doubleSided: true);
            d["MAT_WitchHat_IvoryLining"] = MakeCelMat(celShader, "MAT_WitchHat_IvoryLining", "#FFF1DC", "#C8B2B8", null, 0.10f, 0.45f, 0.0010f, Color.black, 0f, doubleSided: true);
            d["MAT_WitchHat_RoseRibbon"] = MakeCelMat(celShader, "MAT_WitchHat_RoseRibbon", "#EC709B", "#8F3258", null, 0.35f, 0.65f, 0.0012f, Color.black, 0f, doubleSided: true);

            // 3. Baroque Arcane Magic Broom Materials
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
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                }
                importer.SaveAndReimport();

                // Verify Humanoid Avatar is valid!
                var av = AssetDatabase.LoadAssetAtPath<Avatar>(fbxPath);
                Debug.Log($"[WitchAcropolisSceneBuilder] VRoid Hero Humanoid Avatar: valid={av != null && av.isValid}, human={av != null && av.isHuman}");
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
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                }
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
                                   || c.name.Contains("Sitting") || c.name.Contains("Driving");
                        c.loopTime = isLoop;
                        c.loopPose = isLoop;
                        // CRITICAL: Lock root XZ and pin height from feet so character NEVER floats or sinks through floor!
                        c.lockRootRotation = true;
                        c.keepOriginalOrientation = true;
                        c.lockRootPositionXZ = true;
                        c.keepOriginalPositionXZ = true;
                        c.lockRootHeightY = true;
                        c.keepOriginalPositionY = false;
                        c.heightFromFeet = true;
                        defClips[i] = c;
                    }
                    importer.clipAnimations = defClips;
                    importer.SaveAndReimport();
                }

                var av = AssetDatabase.LoadAssetAtPath<Avatar>(animFbx);
                Debug.Log($"[WitchAcropolisSceneBuilder] Quaternius CC0 Humanoid Avatar: valid={av != null && av.isValid}, human={av != null && av.isHuman}");
            }

            var clips = new Dictionary<string, AnimationClip>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(animFbx))
            {
                if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                {
                    // Blender FBX prefixes action names with "Rig|" — strip prefix cleanly for lookup!
                    string cleanName = ac.name.Contains("|") ? ac.name.Substring(ac.name.IndexOf('|') + 1) : ac.name;
                    clips[cleanName] = ac;
                    Debug.Log($"[WitchAcropolisSceneBuilder] Loaded CC0 Humanoid Clip: '{cleanName}' (raw='{ac.name}', len={ac.length:F2}s, loop={ac.isLooping})");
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

            var sm = ctrl.layers[0].stateMachine;

            // 1. Ground Locomotion BlendTree (Idle -> Walk -> Jog -> Sprint)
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
            if (clips.TryGetValue("Sprint_Loop", out var cSprint)) tree.AddChild(cSprint, 10.4f);
            locoState.motion = tree;
            sm.defaultState = locoState;

            // 2. Airborne Jump/Fall Loop
            var airState = sm.AddState("Airborne", new Vector3(540, 40, 0));
            if (clips.TryGetValue("Jump_Loop", out var cJumpLoop)) airState.motion = cJumpLoop;

            // 3. Magic Broom Riding (Graceful Seated Pose!)
            var broomState = sm.AddState("BroomRide", new Vector3(400, -100, 0));
            if (clips.TryGetValue("Sitting_Idle_Loop", out var cSit)) broomState.motion = cSit;
            else if (clips.TryGetValue("Driving_Loop", out var cDrive)) broomState.motion = cDrive;

            // 4. Slide (Crouch Forward Loop)
            var slideState = sm.AddState("Slide", new Vector3(260, 180, 0));
            if (clips.TryGetValue("Crouch_Fwd_Loop", out var cSlide)) slideState.motion = cSlide;

            // 5. Arcane Dash (Roll)
            var dashState = sm.AddState("Dash", new Vector3(540, 180, 0));
            if (clips.TryGetValue("Roll", out var cRoll)) dashState.motion = cRoll;
            dashState.speed = 1.6f;

            // 6. Arcane Gale Spell Cast
            var galeState = sm.AddState("GaleCast", new Vector3(540, -180, 0));
            if (clips.TryGetValue("Spell_Simple_Shoot", out var cSpell)) galeState.motion = cSpell;
            galeState.speed = 1.35f;

            // Clean crossfade transitions
            var toAir = locoState.AddTransition(airState);
            toAir.hasExitTime = false; toAir.duration = 0.12f;
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            var toGround = airState.AddTransition(locoState);
            toGround.hasExitTime = false; toGround.duration = 0.10f;
            toGround.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            toGround.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            // Any -> BroomRide
            var anyToBroom = sm.AddAnyStateTransition(broomState);
            anyToBroom.hasExitTime = false; anyToBroom.duration = 0.16f; anyToBroom.canTransitionToSelf = false;
            anyToBroom.AddCondition(AnimatorConditionMode.If, 0f, "OnBroom");

            var broomToLoco = broomState.AddTransition(locoState);
            broomToLoco.hasExitTime = false; broomToLoco.duration = 0.14f;
            broomToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");
            broomToLoco.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            var broomToAir = broomState.AddTransition(airState);
            broomToAir.hasExitTime = false; broomToAir.duration = 0.14f;
            broomToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");
            broomToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

            // Slide
            var locoToSlide = locoState.AddTransition(slideState);
            locoToSlide.hasExitTime = false; locoToSlide.duration = 0.10f;
            locoToSlide.AddCondition(AnimatorConditionMode.If, 0f, "Sliding");

            var slideToLoco = slideState.AddTransition(locoState);
            slideToLoco.hasExitTime = false; slideToLoco.duration = 0.12f;
            slideToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "Sliding");

            // Dash Trigger
            var anyToDash = sm.AddAnyStateTransition(dashState);
            anyToDash.hasExitTime = false; anyToDash.duration = 0.08f; anyToDash.canTransitionToSelf = false;
            anyToDash.AddCondition(AnimatorConditionMode.If, 0f, "Dash");
            anyToDash.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            var dashExit = dashState.AddTransition(locoState);
            dashExit.hasExitTime = true; dashExit.exitTime = 0.72f; dashExit.duration = 0.12f;

            // Gale Cast Trigger
            var anyToGale = sm.AddAnyStateTransition(galeState);
            anyToGale.hasExitTime = false; anyToGale.duration = 0.08f; anyToGale.canTransitionToSelf = false;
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
                ti.maxTextureSize = 2048;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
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
            vig.intensity.overrideState = true; vig.intensity.value = 0.20f;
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
            sc.radius = 2.2f;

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
            pillar.transform.localPosition = new Vector3(0f, 12f, 0f);
            pillar.transform.localScale = new Vector3(0.85f, 12f, 0.85f);
            Object.DestroyImmediate(pillar.GetComponent<Collider>());
            pillar.GetComponent<Renderer>().sharedMaterial = beaconMat;

            AddWarmPointLight(go.transform, "ParcelLight", new Vector3(0f, 1.4f, 0f), ParseHex("#FFD468"), 5.5f, 11f);
            var burst = AddParticleEffect(go.transform, "CollectBurst", new Vector3(0f, 1.2f, 0f),
                ParseHex("#FFE070"), ParseHex("#6CE0FF"), 0.22f, 5.5f, 0f, 0.4f, 0.75f, gravity: 0.1f, startOnAwake: false, burstCount: 36);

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
            if (pMat.HasProperty("_Blend")) pMat.SetFloat("_Blend", 2f); // Additive glow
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
                        // Delicate 4-point star sparkle core!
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
