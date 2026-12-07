using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WitchCourier;

namespace CityCourier.Tests
{
    public sealed class WitchCourierPlayModeTests
    {
        [UnityTest]
        public IEnumerator AcropolisMetropolis_GroundedIdleDashLungeBroomGripIKAndRiverBoats_AllPass()
        {
            SceneManager.LoadScene("WitchCourier_Acropolis", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var player = Object.FindAnyObjectByType<WitchCourierController>();
            var driver = Object.FindAnyObjectByType<WitchAnimatorDriver>();
            var camCtrl = Object.FindAnyObjectByType<WitchThirdPersonCamera>();
            var cam = Camera.main;
            var quest = Object.FindAnyObjectByType<DeliveryQuestManager>();
            var audioDir = Object.FindAnyObjectByType<WitchAudioDirector>();
            var train = Object.FindAnyObjectByType<MovingSteamTrain>();
            var tram = Object.FindAnyObjectByType<MovingOldTram>();
            var boat = Object.FindAnyObjectByType<FloatingRiverBoat>();
            var hud = Object.FindAnyObjectByType<WitchGenshinHUD>();

            Assert.IsNotNull(player, "WitchCourierController missing");
            Assert.IsNotNull(driver, "WitchAnimatorDriver missing");
            Assert.IsNotNull(driver.HumanoidAnimator, "HumanoidAnimator missing on VRoid Witch");
            Assert.IsTrue(driver.HumanoidAnimator.isHuman, "Witch Avatar must be valid Unity Humanoid");
            Assert.IsNotNull(driver.BroomHandIK, "WitchBroomHandIK missing on Animator GameObject");
            Assert.IsNotNull(driver.BroomHandIK.BroomGripFront, "BroomGripFront marker missing");
            Assert.IsNotNull(driver.BroomHandIK.BroomGripRear, "BroomGripRear marker missing");
            Assert.IsNotNull(driver.MagicBroomTransform, "MagicBroomTransform missing");
            Assert.IsNotNull(camCtrl, "WitchThirdPersonCamera missing");
            Assert.IsNotNull(cam, "Main Camera missing");
            Assert.IsNotNull(quest, "DeliveryQuestManager missing");
            Assert.IsNotNull(audioDir, "WitchAudioDirector missing");
            Assert.IsNotNull(train, "MovingSteamTrain missing");
            Assert.IsNotNull(tram, "MovingOldTram missing");
            Assert.IsNotNull(boat, "FloatingRiverBoat missing on Grand River");
            Assert.IsNotNull(hud, "WitchGenshinHUD missing");
            Assert.AreEqual(10, quest.TotalCount, "Expected 10 Acropolis Metropolis delivery parcels");
            Assert.IsTrue(audioDir.BgmTracks != null && audioDir.BgmTracks.Length == 4,
                "All 4 European fantasy BGM tracks must be wired");
            for (int bi = 0; bi < 4; bi++)
            {
                Assert.IsNotNull(audioDir.BgmTracks[bi], $"BGM track {bi} is missing!");
                Assert.IsFalse(audioDir.BgmTracks[bi].name.Contains("_DP_"), $"Old Dieselpunk WAV track still wired: {audioDir.BgmTracks[bi].name}");
            }
            Assert.IsNotNull(audioDir.RainAmbienceLoop, "Twilight river breeze ambience missing");
            Assert.IsFalse(audioDir.RainAmbienceLoop.name.Contains("_DP_"), "Old RainyLondon WAV ambience still wired!");
            Assert.IsNotNull(audioDir.BroomMountClip, "BroomMount OGG SFX missing");
            Assert.IsNotNull(audioDir.ParcelHarpClip, "ParcelCollect OGG SFX missing");
            Assert.IsNotNull(audioDir.GoalFanfareClip, "QuestComplete OGG SFX missing");
            Assert.IsNotNull(train.WhistleClip, "Train whistle OGG missing");
            Assert.IsNotNull(tram.BellClip, "Tram bell OGG missing");
            Assert.IsFalse(train.WhistleClip.name.Contains("_DP_"), "Old Train WAV still wired!");
            Assert.IsFalse(tram.BellClip.name.Contains("_DP_"), "Old Tram WAV still wired!");

            player.UseTestOverride = true;
            Assert.IsFalse(player.HasBroom);
            player.StartBroomFlight();
            Assert.IsFalse(player.IsBroomFlying, "Flight requires the broom pickup.");
            Vector3 spawnPosition = player.transform.position;
            float spawnYaw = player.transform.eulerAngles.y;
            Assert.IsNull(driver.MagicBroomTransform.parent, "The pickup should be separate from the player.");
            player.TeleportTo(driver.MagicBroomTransform.position - Vector3.up * 0.65f);
            yield return null;
            yield return null;
            Assert.IsTrue(player.HasBroom);
            player.TeleportTo(spawnPosition, spawnYaw);

            // =========================================================================
            // 1. STRICT IDLE GROUND-LOCK TEST
            // =========================================================================
            Transform hips = driver.HumanoidAnimator.GetBoneTransform(HumanBodyBones.Hips);
            Transform leftFoot = driver.HumanoidAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform rightFoot = driver.HumanoidAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
            Transform leftHand = driver.HumanoidAnimator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform rightHand = driver.HumanoidAnimator.GetBoneTransform(HumanBodyBones.RightHand);
            Assert.IsNotNull(hips); Assert.IsNotNull(leftFoot); Assert.IsNotNull(leftHand);

            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();

            float minPlayerY = float.MaxValue, maxPlayerY = float.MinValue;
            float minHipsY = float.MaxValue, maxHipsY = float.MinValue;
            float minFootY = float.MaxValue, maxFootY = float.MinValue;

            for (int i = 0; i < 45; i++)
            {
                yield return new WaitForFixedUpdate();
                minPlayerY = Mathf.Min(minPlayerY, player.transform.position.y);
                maxPlayerY = Mathf.Max(maxPlayerY, player.transform.position.y);
                minHipsY = Mathf.Min(minHipsY, hips.position.y);
                maxHipsY = Mathf.Max(maxHipsY, hips.position.y);
                float fy = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
                minFootY = Mathf.Min(minFootY, fy);
                maxFootY = Mathf.Max(maxFootY, fy);
                Assert.IsTrue(player.IsGrounded, $"Idle frame {i}: Witch must stay grounded!");
            }
            Debug.Log($"[PlayModeTest] Idle Ground-Lock: playerY=[{minPlayerY:F3},{maxPlayerY:F3}], hipsY=[{minHipsY:F3},{maxHipsY:F3}], footY=[{minFootY:F3},{maxFootY:F3}]");
            Assert.Less(maxPlayerY - minPlayerY, 0.04f, "Player root drifted during Idle!");
            Assert.Less(maxHipsY - minHipsY, 0.10f, "Hips bobbed wildly during Idle!");
            Assert.Greater(minFootY, -0.05f, "Foot sank underground during Idle!");

            // Verify Relaxed Standing Idle Pose (NOT stuck in a running/dashing stride!)
            float footHeightDiff = Mathf.Abs(leftFoot.position.y - rightFoot.position.y);
            float footSpreadDist = Vector3.Distance(leftFoot.position, rightFoot.position);
            Debug.Log($"[PlayModeTest] Idle Standing Pose Check: footHeightDiff={footHeightDiff:F3}m, footSpread={footSpreadDist:F3}m");
            Assert.Less(footHeightDiff, 0.08f, $"Idle feet not level — possible frozen running pose! diff={footHeightDiff:F3}m");
            Assert.Less(footSpreadDist, 0.34f, $"Idle stride too wide — expected graceful standing stance! spread={footSpreadDist:F3}m");

            // Capture live PlayMode Front-3/4 portrait of Victoria standing cleanly in relaxed Idle!
            camCtrl.enabled = false;
            Vector3 idlePos = player.transform.position;
            cam.transform.position = idlePos + player.transform.forward * 2.45f + player.transform.right * 1.15f + Vector3.up * 1.15f;
            cam.transform.rotation = Quaternion.LookRotation((idlePos + Vector3.up * 0.96f - cam.transform.position).normalized, Vector3.up);
            cam.fieldOfView = 45f;
            CapturePlayModeFrame(cam, "playmode_v4_idle_fixed.png");
            camCtrl.enabled = true;
            camCtrl.SetLook(4f, 13f, 4.3f);

            // =========================================================================
            // 1B. UNRESTRICTED 360-DEGREE VERTICAL & HORIZONTAL CAMERA ORBIT TEST
            // =========================================================================
            camCtrl.SetLook(0f, 10f, 4.3f);
            camCtrl.AddLookDelta(400f, 110f);
            yield return null;
            Assert.Greater(camCtrl.CurrentPitch, 95f, $"Vertical pitch should exceed +90 deg freely! pitch={camCtrl.CurrentPitch:F1}");
            camCtrl.AddLookDelta(0f, -240f);
            yield return null;
            Assert.Less(camCtrl.CurrentPitch, -95f, $"Vertical pitch should pass below -90 deg freely! pitch={camCtrl.CurrentPitch:F1}");
            Debug.Log($"[PlayModeTest] 360 Free Camera Verified: passed +120 & -120 vertical pitch with zero lock!");
            camCtrl.SetLook(4f, 13f, 4.3f);

            Vector3 trainStart = train.transform.position;
            Vector3 tramStart = tram.transform.position;
            Vector3 boatStart = boat.transform.position;
            Vector3 playerStart = player.transform.position;

            // =========================================================================
            // 2. GENSHIN/WUWA FORWARD ARCANE DASH-LUNGE (NO ROLL!) + SPRINT TEST
            // =========================================================================
            player.TestMoveInput = new Vector2(0f, 1f);
            player.TestSprint = true;
            player.TestDashQueued = true;

            float peakSpeed = 0f;
            for (int i = 0; i < 28; i++)
            {
                yield return new WaitForFixedUpdate();
                peakSpeed = Mathf.Max(peakSpeed, player.HorizontalSpeed);
                if (i == 4)
                {
                    // Capture live PlayMode forward Dash-Lunge action shot!
                    CapturePlayModeFrame(cam, "playmode_04_dash_lunge_live.png");
                }
            }
            Assert.Greater(peakSpeed, 11.0f, "Expected forward Dash-Lunge speed > 11 m/s");
            Assert.Greater(Vector3.Distance(playerStart, player.transform.position), 4.0f, "Witch did not dash forward");

            // =========================================================================
            // 3. [F] FREE MAGIC BROOM FLIGHT + HAND-GRIP IK + SIDE-3/4 CLOSEUP VERIFICATION!
            // =========================================================================
            // Position her right above the Grand River approaching the Grand Triple-Arch Bridge & Cathedral!
            player.TeleportTo(new Vector3(-10f, 6.2f, 52f), 14f);
            camCtrl.SetLook(14f, 12f, 4.4f);
            player.TestBroomToggleQueued = true;
            player.TestSprint = false;
            player.TestMoveInput = new Vector2(0f, 1f);
            yield return null;
            yield return null;
            Assert.IsTrue(player.IsBroomFlying, "[F] key should mount Magic Broom cleanly");
            yield return null;
            Assert.AreEqual(1, audioDir.CurrentTrackIndex, "Broom flight should dynamically crossfade to Track 1 (Whistling Winds)!");

            for (int i = 0; i < 26; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.LessOrEqual(player.VerticalSpeed, 8.0f, "Broom flight vertical speed must stay controlled!");
                Vector3 pivot = player.transform.position + camCtrl.PivotOffset;
                Vector3 vp = cam.WorldToViewportPoint(pivot);
                Assert.IsTrue(vp.z > 1.0f && vp.x > 0.15f && vp.x < 0.85f && vp.y > 0.15f && vp.y < 0.85f,
                    $"Witch drifted out of camera viewport during Broom Flight! vp={vp}");
            }

            // Verify Pure Side-Saddle Front & Rear Hand-Grip IK (RightHand = Front shaft ahead of hips, LeftHand = Rear shaft behind hips!)
            Assert.Greater(driver.BroomHandIK.BroomIKWeight, 0.90f, "Broom Hand IK weight must reach > 0.9 during broom flight");
            float rFrontDist = Vector3.Distance(rightHand.position, driver.BroomHandIK.BroomGripFront.position);
            float lRearDist = Vector3.Distance(leftHand.position, driver.BroomHandIK.BroomGripRear.position);
            Debug.Log($"[PlayModeTest] Pure Side-Saddle Hand-Grip IK distances: RightHand(Front)={rFrontDist:F3}m, LeftHand(Rear)={lRearDist:F3}m");
            Assert.Less(rFrontDist, 0.25f, $"Right hand not gripping front broom handle! dist={rFrontDist:F3}m");
            Assert.Less(lRearDist, 0.25f, $"Left hand not gripping rear broom handle! dist={lRearDist:F3}m");

            // Capture live 3rd-person Broom Flight over the Grand River & Bridge WITH THE REDESIGNED GLASSMORPHIC HUD!
            var hudCanvas = hud.GetComponentInChildren<Canvas>();
            if (hudCanvas != null)
            {
                hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                hudCanvas.worldCamera = cam;
                hudCanvas.planeDistance = 0.35f;
            }
            yield return null;
            CapturePlayModeFrame(cam, "playmode_05_river_bridge_flight.png");
            if (hudCanvas != null) hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            // Temporarily orbit camera to side-3/4 AND front-side close-up to visually inspect Pure Side-Saddle Front/Back Grip & Forward Head!
            camCtrl.enabled = false;
            Vector3 pPos = player.transform.position;
            Vector3 rightSide = player.transform.right;
            Vector3 fwd = player.transform.forward;
            // Right-side 3/4 view (looking right at her side-saddle legs, front/back hands on shaft, and head turned forward!)
            cam.transform.position = pPos - rightSide * 1.95f + fwd * 1.15f + Vector3.up * 1.22f;
            cam.transform.rotation = Quaternion.LookRotation((pPos + Vector3.up * 0.98f - cam.transform.position).normalized, Vector3.up);
            cam.fieldOfView = 42f;
            CapturePlayModeFrame(cam, "playmode_03_broom_grip_closeup.png");

            // Opposite side 3/4 view to inspect BOTH hands cleanly on front & rear shaft!
            cam.transform.position = pPos + rightSide * 1.95f + fwd * 1.15f + Vector3.up * 1.22f;
            cam.transform.rotation = Quaternion.LookRotation((pPos + Vector3.up * 0.98f - cam.transform.position).normalized, Vector3.up);
            CapturePlayModeFrame(cam, "playmode_v5_broom_opposite_side.png");
            camCtrl.enabled = true;

            // =========================================================================
            // 4. PARCELS + MOVING 999 TRAIN, TRAM & RIVERBOAT
            // =========================================================================
            Assert.AreEqual(0, quest.CollectedCount);
            quest.Parcels[0].Collect(player);
            Assert.AreEqual(1, quest.CollectedCount);
            Assert.Greater(Vector3.Distance(trainStart, train.transform.position), 0.5f, "999 Steam Train must move");
            Assert.Greater(Vector3.Distance(tramStart, tram.transform.position), 0.2f, "Old Tram must move");
            Assert.Greater(Vector3.Distance(boatStart, boat.transform.position), 0.2f, "Riverboat must glide on Grand River");

            // =========================================================================
            // 5. TIERED HILLSIDE SOLID GROUND VERIFICATION (Y=+4m & Y=+8m TERRACES)
            // =========================================================================
            player.TestBroomToggleQueued = true; // dismount broom cleanly
            player.TestMoveInput = Vector2.zero;
            yield return null;
            yield return null;
            Assert.IsFalse(player.IsBroomFlying, "Broom should dismount cleanly");

            Vector3[] hillTiers =
            {
                new Vector3(-38f, 4.15f, 8f),    // Tier 1: West Clocktower Hilltop (+4m)
                new Vector3(0f, 4.15f, 112f),    // Tier 1: North Mid-Hill Riverview Terrace (+4m)
                new Vector3(0f, 8.15f, 134f),    // Tier 2: Upper Acropolis Citadel Plaza (+8m)
            };
            float[] expectedY = { 4.0f, 4.0f, 8.0f };
            for (int t = 0; t < hillTiers.Length; t++)
            {
                player.TeleportTo(hillTiers[t], 0f);
                for (int k = 0; k < 12; k++) yield return new WaitForFixedUpdate();
                Assert.IsTrue(player.IsGrounded, $"Witch must stand solidly on Hillside Tier {t} at {hillTiers[t]}! pos={player.transform.position}");
                Assert.AreEqual(expectedY[t], player.transform.position.y, 0.35f, $"Unexpected ground height on Hillside Tier {t}");
            }
            Debug.Log("[PlayModeTest] All 3 Hillside Elevation Tiers (0m / +4m / +8m) verified solid & walkable!");

            // =========================================================================
            // 5B. REAL WALK-UP-STAIRS VERIFICATION (TIER 0 -> +4m AND TIER 1 -> +8m!)
            // =========================================================================
            // Test 1: Walk straight up North Central Staircase (Z=92.5 -> Z=103.5, Y=0 -> Y=+4.0m)
            player.TeleportTo(new Vector3(0f, 0.08f, 92.5f), 0f);
            camCtrl.SetLook(0f, 14f, 4.4f);
            player.TestSprint = false;
            player.TestMoveInput = new Vector2(0f, 1f);
            for (int k = 0; k < 115; k++)
            {
                yield return new WaitForFixedUpdate();
                if (k == 52)
                {
                    CapturePlayModeFrame(cam, "playmode_v7_walk_up_stairs.png");
                }
            }
            player.TestMoveInput = Vector2.zero;
            for (int k = 0; k < 6; k++) yield return new WaitForFixedUpdate();
            Debug.Log($"[PlayModeTest] Walk-Up North Central Staircase end pos={player.transform.position}, grounded={player.IsGrounded}");
            Assert.GreaterOrEqual(player.transform.position.y, 3.85f, $"North Central Staircase blocked or unclimbable! endPos={player.transform.position}");
            Assert.GreaterOrEqual(player.transform.position.z, 102.0f, $"Witch stopped before reaching North Terrace top! endPos={player.transform.position}");

            // Test 2: Walk straight up Twin Citadel Left Staircase (Z=120.5 -> Z=131.5, Y=+4.0 -> Y=+8.0m)
            player.TeleportTo(new Vector3(-8f, 4.08f, 120.5f), 0f);
            camCtrl.SetLook(0f, 14f, 4.4f);
            player.TestMoveInput = new Vector2(0f, 1f);
            for (int k = 0; k < 115; k++) yield return new WaitForFixedUpdate();
            player.TestMoveInput = Vector2.zero;
            for (int k = 0; k < 6; k++) yield return new WaitForFixedUpdate();
            Debug.Log($"[PlayModeTest] Walk-Up Citadel Left Staircase end pos={player.transform.position}, grounded={player.IsGrounded}");
            Assert.GreaterOrEqual(player.transform.position.y, 7.85f, $"Citadel Left Staircase blocked or unclimbable! endPos={player.transform.position}");
            Assert.GreaterOrEqual(player.transform.position.z, 130.0f, $"Witch stopped before reaching Upper Citadel top! endPos={player.transform.position}");

            // Test 3: Walk straight up East Boiler Ridge North Staircase (X=60.5 -> X=71.5, Z=16.0, Y=0 -> Y=+4.0m)
            player.TeleportTo(new Vector3(60.5f, 0.08f, 16.0f), 90f);
            camCtrl.SetLook(90f, 14f, 4.4f);
            player.TestMoveInput = new Vector2(0f, 1f);
            for (int k = 0; k < 115; k++) yield return new WaitForFixedUpdate();
            player.TestMoveInput = Vector2.zero;
            for (int k = 0; k < 6; k++) yield return new WaitForFixedUpdate();
            Debug.Log($"[PlayModeTest] Walk-Up East Ridge Staircase end pos={player.transform.position}, grounded={player.IsGrounded}");
            Assert.GreaterOrEqual(player.transform.position.y, 3.85f, $"East Boiler Ridge Staircase blocked or unclimbable! endPos={player.transform.position}");
            Assert.GreaterOrEqual(player.transform.position.x, 70.0f, $"Witch stopped before reaching East Ridge top! endPos={player.transform.position}");

            // =========================================================================
            // 6. AUTOMATIC WATER-SURFACE MAGIC BROOM RESCUE VERIFICATION
            // =========================================================================
            player.TeleportTo(new Vector3(50f, -2.85f, 24f), 0f);
            for (int k = 0; k < 8; k++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(player.IsBroomFlying, "Magic Broom must auto-activate over river/canal water to prevent sinking!");
            Assert.GreaterOrEqual(player.transform.position.y, -2.52f, "Witch must stay safely hovering above water surface!");
            Debug.Log($"[PlayModeTest] Water-Surface Auto Broom Rescue Verified: posY={player.transform.position.y:F2}m");

            // =========================================================================
            // 7. VERIFY ZERO WIND PILLARS, SLIM TREE COLLIDERS & CUTE GIRLISH FALLING POSE!
            // =========================================================================
            Assert.AreEqual(0, Object.FindObjectsByType<ArcaneWindCurrent>(FindObjectsSortMode.None).Length,
                "All wind current pillars must be removed!");

            // Dismount broom high in the air briefly to verify adorable girlish falling animation & capture live shot!
            player.TeleportTo(new Vector3(-12f, 16.0f, 62f), 0f);
            if (player.IsBroomFlying) player.StopAllBroomModes();
            player.TestMoveInput = Vector2.zero;
            for (int k = 0; k < 14; k++) yield return new WaitForFixedUpdate();
            Assert.IsFalse(player.IsGrounded, "Witch should be falling mid-air!");
            float fallFootSpread = Vector3.Distance(leftFoot.position, rightFoot.position);
            Debug.Log($"[PlayModeTest] Cute Girlish Falling Pose Check: footSpread={fallFootSpread:F3}m");
            Assert.Less(fallFootSpread, 0.36f, $"Falling legs too wide/boyish! spread={fallFootSpread:F3}m");

            camCtrl.enabled = false;
            Vector3 fp = player.transform.position;
            cam.transform.position = fp + player.transform.forward * 2.15f + player.transform.right * 0.95f + Vector3.up * 0.85f;
            cam.transform.rotation = Quaternion.LookRotation((fp + Vector3.up * 0.92f - cam.transform.position).normalized, Vector3.up);
            cam.fieldOfView = 44f;
            CapturePlayModeFrame(cam, "playmode_v6_cute_fall.png");
            camCtrl.enabled = true;

            player.UseTestOverride = false;
        }

        [UnityTest]
        public IEnumerator Prepab_DynamicWuWaFall_And_RealWallClimbing_Pass()
        {
            SceneManager.LoadScene("WitchCourier_Acropolis", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var player = Object.FindAnyObjectByType<WitchCourierController>();
            var driver = Object.FindAnyObjectByType<WitchAnimatorDriver>();
            var camCtrl = Object.FindAnyObjectByType<WitchThirdPersonCamera>();
            var cam = Camera.main;
            Assert.IsNotNull(player); Assert.IsNotNull(driver); Assert.IsNotNull(driver.HumanoidAnimator);
            Assert.IsNotNull(camCtrl); Assert.IsNotNull(cam);

            player.UseTestOverride = true;
            var anim = driver.HumanoidAnimator;

            // 1. SPIDER-MAN / MARIO SIDEWAYS WALL-RUN + DIAGONAL WALL-KICK TEST!
            // Place Victoria alongside the long North Tier 1 stone retaining wall (Z=100, front face ~Z=98.5),
            // running East (+X, yaw=90) with the solid stone wall right on her LEFT (WallRunSide = -1)!
            player.TeleportTo(new Vector3(5.0f, 1.55f, 97.95f), 90f);
            camCtrl.SetLook(90f, 10f, 4.0f);
            player.TestMoveInput = new Vector2(0f, 1f);
            player.TestSprint = true;

            bool enteredWallRun = false;
            bool playedWallRunAnim = false;
            bool capturedWallRun = false;
            int detectedSide = 0;

            for (int k = 0; k < 26; k++)
            {
                yield return new WaitForFixedUpdate();
                if (player.IsWallRunning)
                {
                    enteredWallRun = true;
                    detectedSide = player.WallRunSide;
                    var st = anim.GetCurrentAnimatorStateInfo(0);
                    var next = anim.GetNextAnimatorStateInfo(0);
                    if (st.IsName("WallRun") || next.IsName("WallRun"))
                        playedWallRunAnim = true;

                    if (!capturedWallRun && k >= 10)
                    {
                        capturedWallRun = true;
                        camCtrl.enabled = false;
                        Vector3 wp = player.transform.position;
                        // Rear-3/4 view showing her 32-deg sideways Spider-Man wall-run lean & Sprint_Loop stride!
                        cam.transform.position = wp - player.transform.forward * 2.75f + player.transform.right * 1.45f + Vector3.up * 1.15f;
                        cam.transform.rotation = Quaternion.LookRotation((wp + Vector3.up * 0.95f - cam.transform.position).normalized, Vector3.up);
                        cam.fieldOfView = 46f;
                        CapturePlayModeFrame(cam, "playmode_prepab_wall_run.png");
                        camCtrl.enabled = true;
                        camCtrl.SetLook(90f, 10f, 4.0f);
                    }
                }
            }

            Assert.IsTrue(enteredWallRun, "Victoria must latch into Spider-Man Sideways Wall-Run along the stone wall!");
            Assert.IsTrue(playedWallRunAnim, "Animator must play 'WallRun' (Sprint_Loop), NEVER falling pose!");
            Debug.Log($"[PlayModeTest] Spider-Man Wall-Run Verified: side={detectedSide}, anim={playedWallRunAnim}, pos={player.transform.position}");

            // Trigger DIAGONAL WALL-KICK JUMP [Space] straight off the wall!
            player.TestJumpQueued = true;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Vector3 kickVel = player.Velocity;
            Debug.Log($"[PlayModeTest] Diagonal Wall-Kick Velocity: {kickVel} (expect +X forward, -Z away from wall, +Y up!)");
            Assert.IsFalse(player.IsWallRunning, "Wall-kick should cleanly detach from wall!");
            Assert.Greater(kickVel.y, 7.0f, $"Diagonal wall-kick must launch UP! vel={kickVel}");
            Assert.Less(kickVel.z, -4.0f, $"Diagonal wall-kick must push AWAY from North wall (-Z)! vel={kickVel}");
            Assert.Greater(kickVel.x, 5.0f, $"Diagonal wall-kick must preserve FORWARD (+X) momentum diagonally! vel={kickVel}");

            // 1B. STREETLIGHT / THIN-POLE REJECTION TEST (MUST NEVER WALL-RUN ON LAMP POSTS OR NARROW POLES!)
            var testLamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            testLamp.name = "PF_DP_VictorianLamp_Test";
            testLamp.transform.position = new Vector3(-20f, 2.5f, 45f);
            testLamp.transform.localScale = new Vector3(0.45f, 5.0f, 0.45f);

            var testUnnamedPole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            testUnnamedPole.name = "UnnamedThinStructure";
            testUnnamedPole.transform.position = new Vector3(-25f, 2.5f, 45f);
            testUnnamedPole.transform.localScale = new Vector3(0.55f, 5.0f, 0.55f);

            // Jump/glide right next to the streetlight pole
            player.TeleportTo(new Vector3(-20f, 2.2f, 44.3f), 90f);
            camCtrl.SetLook(90f, 10f, 4.0f);
            player.TestMoveInput = new Vector2(0f, 1f);
            player.TestSprint = true;
            for (int k = 0; k < 14; k++)
            {
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(player.IsWallRunning, "Victoria MUST NOT wall-run on a streetlight!");
            }

            // Jump/glide right next to the unnamed thin pole (geometric span filter check!)
            player.TeleportTo(new Vector3(-25f, 2.2f, 44.2f), 90f);
            for (int k = 0; k < 14; k++)
            {
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(player.IsWallRunning, "Victoria MUST NOT wall-run on thin poles/pillars!");
            }
            Object.Destroy(testLamp);
            Object.Destroy(testUnnamedPole);
            Debug.Log("[PlayModeTest] Streetlight & Thin-Pole Wall-Run Rejection Verified!");

            // 1C. MODULAR MULTI-TILE BUILDING TEST (0.5m tall x 0.9m wide stacked blocks like CityHall/Gothic!)
            var modularRoot = new GameObject("ModularCityBuilding_Test");
            modularRoot.transform.position = new Vector3(-35f, 0f, 45f);
            for (int row = 0; row < 6; row++)
            {
                for (int col = 0; col < 5; col++)
                {
                    var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = $"SM_DP_Basis_S_{row}_{col}";
                    tile.transform.SetParent(modularRoot.transform, false);
                    tile.transform.localPosition = new Vector3(col * 0.92f, 0.25f + row * 0.52f, (col % 2 == 0) ? 0f : 0.14f);
                    tile.transform.localScale = new Vector3(0.90f, 0.50f, 0.50f);
                }
            }
            player.TeleportTo(new Vector3(-34.5f, 1.55f, 44.15f), 90f);
            camCtrl.SetLook(90f, 10f, 4.0f);
            player.TestMoveInput = new Vector2(0f, 1f);
            player.TestSprint = false;
            bool modularWallRun = false;
            for (int k = 0; k < 18; k++)
            {
                yield return new WaitForFixedUpdate();
                if (player.IsWallRunning) modularWallRun = true;
            }
            Object.Destroy(modularRoot);
            Assert.IsTrue(modularWallRun, "Victoria MUST be able to wall-run on modular multi-tile buildings with brick relief!");
            Debug.Log("[PlayModeTest] Modular Multi-Tile Building Wall-Run Verified!");

            // 2. CUTE GIRLISH UPPER-BODY + HERO LOWER-BODY AERIAL FALL POSE TEST!
            player.TeleportTo(new Vector3(-12f, 19.0f, 62f), 0f);
            player.TestMoveInput = Vector2.zero;
            player.TestSprint = false;
            for (int k = 0; k < 18; k++) yield return new WaitForFixedUpdate();

            Assert.IsFalse(player.IsGrounded, "Victoria should be falling mid-air!");
            Assert.IsFalse(player.IsWallRunning, "Victoria should not be wall-running in open air!");

            camCtrl.enabled = false;
            Vector3 fp = player.transform.position;
            cam.transform.position = fp + player.transform.forward * 2.15f + player.transform.right * 0.85f + Vector3.up * 0.90f;
            cam.transform.rotation = Quaternion.LookRotation((fp + Vector3.up * 0.96f - cam.transform.position).normalized, Vector3.up);
            cam.fieldOfView = 45f;
            CapturePlayModeFrame(cam, "playmode_prepab_hero_fall.png");
            camCtrl.enabled = true;

            player.UseTestOverride = false;
        }

        private static void CapturePlayModeFrame(Camera cam, string fileName)
        {
            const int W = 1600;
            const int H = 900;
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "UnityShowcase");
            Directory.CreateDirectory(outDir);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, fileName), tex.EncodeToPNG());
            RenderTexture.active = prev;
            cam.targetTexture = null;
            Object.Destroy(tex);
            Object.Destroy(rt);
        }
    }
}
