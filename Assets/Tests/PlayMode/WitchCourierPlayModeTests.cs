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
            Assert.IsTrue(audioDir.BgmTracks != null && audioDir.BgmTracks.Length == 4 && audioDir.BgmTracks[0] != null,
                "All 4 orchestral BGM tracks must be wired");

            player.UseTestOverride = true;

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

            for (int i = 0; i < 26; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.LessOrEqual(player.VerticalSpeed, 8.0f, "Broom flight vertical speed must stay controlled!");
                Vector3 pivot = player.transform.position + camCtrl.PivotOffset;
                Vector3 vp = cam.WorldToViewportPoint(pivot);
                Assert.IsTrue(vp.z > 1.0f && vp.x > 0.15f && vp.x < 0.85f && vp.y > 0.15f && vp.y < 0.85f,
                    $"Witch drifted out of camera viewport during Broom Flight! vp={vp}");
            }

            // Verify Hand-Grip IK locked onto the wooden broom shaft!
            Assert.Greater(driver.BroomHandIK.BroomIKWeight, 0.90f, "Broom Hand IK weight must reach > 0.9 during broom flight");
            float lDist = Vector3.Distance(leftHand.position, driver.BroomHandIK.BroomGripFront.position);
            float rDist = Vector3.Distance(rightHand.position, driver.BroomHandIK.BroomGripRear.position);
            Debug.Log($"[PlayModeTest] Broom Hand-Grip IK distances: LeftHand={lDist:F3}m, RightHand={rDist:F3}m");
            Assert.Less(lDist, 0.25f, $"Left hand not gripping front broom handle! dist={lDist:F3}m");
            Assert.Less(rDist, 0.25f, $"Right hand not gripping rear broom handle! dist={rDist:F3}m");

            // Capture live 3rd-person Broom Flight over the Grand River & Bridge!
            CapturePlayModeFrame(cam, "playmode_05_river_bridge_flight.png");

            // Temporarily orbit camera to side-3/4 close-up to visually inspect Victoria gripping her broom handle!
            camCtrl.enabled = false;
            Vector3 pPos = player.transform.position;
            Vector3 rightSide = player.transform.right;
            Vector3 fwd = player.transform.forward;
            cam.transform.position = pPos + rightSide * 1.85f + fwd * 1.45f + Vector3.up * 1.25f;
            cam.transform.rotation = Quaternion.LookRotation((pPos + Vector3.up * 0.98f - cam.transform.position).normalized, Vector3.up);
            cam.fieldOfView = 42f;
            CapturePlayModeFrame(cam, "playmode_03_broom_grip_closeup.png");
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
