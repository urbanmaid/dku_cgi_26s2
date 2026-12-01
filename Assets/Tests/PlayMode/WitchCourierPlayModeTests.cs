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
        public IEnumerator AcropolisOpenTown_GroundedIdleBroomFlightCameraAndQuest_AllPassStrictly()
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
            var hud = Object.FindAnyObjectByType<WitchGenshinHUD>();

            Assert.IsNotNull(player, "WitchCourierController missing");
            Assert.IsNotNull(driver, "WitchAnimatorDriver missing");
            Assert.IsNotNull(driver.HumanoidAnimator, "HumanoidAnimator missing on VRoid Witch");
            Assert.IsTrue(driver.HumanoidAnimator.isHuman, "Witch Avatar must be valid Unity Humanoid");
            Assert.IsNotNull(driver.MagicBroomTransform, "MagicBroomTransform missing");
            Assert.IsNotNull(camCtrl, "WitchThirdPersonCamera missing");
            Assert.IsNotNull(cam, "Main Camera missing");
            Assert.IsNotNull(quest, "DeliveryQuestManager missing");
            Assert.IsNotNull(audioDir, "WitchAudioDirector missing");
            Assert.IsNotNull(train, "MovingSteamTrain missing");
            Assert.IsNotNull(tram, "MovingOldTram missing");
            Assert.IsNotNull(hud, "WitchGenshinHUD missing");
            Assert.AreEqual(6, quest.TotalCount, "Expected 6 Acropolis delivery parcels");
            Assert.IsTrue(audioDir.BgmTracks != null && audioDir.BgmTracks.Length == 4 && audioDir.BgmTracks[0] != null,
                "All 4 orchestral BGM tracks must be wired");

            player.UseTestOverride = true;

            // =========================================================================
            // 1. STRICT IDLE GROUND-LOCK TEST (Proves ZERO floating & ZERO floor-sinking!)
            // =========================================================================
            Transform hips = driver.HumanoidAnimator.GetBoneTransform(HumanBodyBones.Hips);
            Transform leftFoot = driver.HumanoidAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform rightFoot = driver.HumanoidAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
            Assert.IsNotNull(hips, "Humanoid Hips bone missing");
            Assert.IsNotNull(leftFoot, "Humanoid LeftFoot bone missing");

            // Let physics settle for 5 frames
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();

            float minPlayerY = float.MaxValue, maxPlayerY = float.MinValue;
            float minHipsY = float.MaxValue, maxHipsY = float.MinValue;
            float minFootY = float.MaxValue, maxFootY = float.MinValue;

            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForFixedUpdate();
                float py = player.transform.position.y;
                float hy = hips.position.y;
                float fy = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
                minPlayerY = Mathf.Min(minPlayerY, py);
                maxPlayerY = Mathf.Max(maxPlayerY, py);
                minHipsY = Mathf.Min(minHipsY, hy);
                maxHipsY = Mathf.Max(maxHipsY, hy);
                minFootY = Mathf.Min(minFootY, fy);
                maxFootY = Mathf.Max(maxFootY, fy);

                Assert.IsTrue(player.IsGrounded, $"Idle frame {i}: Witch must stay cleanly grounded!");
            }

            Debug.Log($"[PlayModeTest] Idle 1.2s Ground-Lock Stats: playerY=[{minPlayerY:F3}, {maxPlayerY:F3}], hipsY=[{minHipsY:F3}, {maxHipsY:F3}], footY=[{minFootY:F3}, {maxFootY:F3}]");
            Assert.Less(maxPlayerY - minPlayerY, 0.04f, "Player root drifted vertically during Idle!");
            Assert.Less(maxHipsY - minHipsY, 0.10f, "Hips bobbed wildly during Idle!");
            Assert.Greater(minFootY, -0.05f, "Witch foot sank underground during Idle!");
            Assert.Less(maxFootY, 0.25f, "Witch foot floated off ground during Idle!");

            CapturePlayModeFrame(cam, "playmode_01_idle_grounded.png");

            Vector3 trainStart = train.transform.position;
            Vector3 tramStart = tram.transform.position;
            Vector3 playerStart = player.transform.position;

            // =========================================================================
            // 2. SPRINT + DASH + JUMP + LANDING PHYSICS TEST
            // =========================================================================
            player.TestMoveInput = new Vector2(0f, 1f);
            player.TestSprint = true;
            player.TestDashQueued = true;

            float peakSpeed = 0f;
            for (int i = 0; i < 30; i++)
            {
                peakSpeed = Mathf.Max(peakSpeed, player.HorizontalSpeed);
                yield return new WaitForFixedUpdate();
            }
            Assert.Greater(peakSpeed, 9.5f, "Expected sprint/dash speed > 9.5 m/s");
            Assert.Greater(Vector3.Distance(playerStart, player.transform.position), 3.0f, "Witch did not advance forward");

            // Jump & verify clean arc
            float yBeforeJump = player.transform.position.y;
            player.TestJumpQueued = true;
            yield return null;
            float peakJumpY = yBeforeJump;
            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
                peakJumpY = Mathf.Max(peakJumpY, player.transform.position.y);
            }
            Assert.Greater(peakJumpY, yBeforeJump + 1.2f, "Normal Jump should gain > 1.2m cleanly");

            // =========================================================================
            // 3. FREE MAGIC BROOM FLIGHT [F] + CAMERA TRACKING LOCK TEST
            //    (Directly verifies Broom NEVER shoots off into sky & camera stays centered!)
            // =========================================================================
            player.TestBroomToggleQueued = true;
            player.TestSprint = false;
            player.TestMoveInput = new Vector2(0f, 1f);
            yield return null;
            yield return null;
            Assert.IsTrue(player.IsBroomFlying, "[F] key should mount Magic Broom cleanly");
            Assert.AreEqual(WitchMoveState.BroomFly, player.State);

            // Climb gently for 0.45s then cruise level for 0.45s!
            player.TestJumpHeld = true;
            for (int i = 0; i < 22; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.LessOrEqual(player.VerticalSpeed, 7.5f, "Broom flight vertical speed must stay controlled!");
                // Visual Hips must NEVER detach from CharacterController root!
                float rigOffset = Vector3.Distance(hips.position, player.transform.position + Vector3.up * 0.9f);
                Assert.Less(rigOffset, 0.85f, $"Visual rig detached from CharacterController during Broom Flight! offset={rigOffset:F2}m");
            }

            player.TestJumpHeld = false;
            for (int i = 0; i < 22; i++)
            {
                yield return new WaitForFixedUpdate();
                Vector3 pivot = player.transform.position + camCtrl.PivotOffset;
                Vector3 toTarget = (pivot - cam.transform.position).normalized;
                float alignDot = Vector3.Dot(cam.transform.forward, toTarget);
                Vector3 vp = cam.WorldToViewportPoint(pivot);
                Assert.Greater(alignDot, 0.92f, $"Camera lost track of Witch during Broom Flight! dot={alignDot:F3}");
                Assert.IsTrue(vp.z > 1.0f && vp.x > 0.2f && vp.x < 0.8f && vp.y > 0.2f && vp.y < 0.8f,
                    $"Witch drifted out of camera viewport during Broom Flight! vp={vp}");
            }
            Assert.Less(player.transform.position.y, 12.0f, "Broom flight should NOT shoot uncontrollably into outer space!");

            CapturePlayModeFrame(cam, "playmode_02_broom_flight_live.png");

            // Dismount broom cleanly with [F] and verify [Q] Arcane Gale + Mid-Air Broom Glide!
            player.TestBroomToggleQueued = true;
            yield return null;
            Assert.IsFalse(player.IsOnBroom, "Second [F] press should dismount cleanly");

            player.TestGaleQueued = true;
            yield return null;
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            player.TestJumpQueued = true; // Mid-air Space deploys Broom Glide!
            yield return null;
            yield return null;
            Assert.IsTrue(player.IsBroomGliding, "Mid-air Space should activate Magic Broom Gliding");

            for (int i = 0; i < 14; i++) yield return new WaitForFixedUpdate();
            Assert.Less(player.CurrentStamina, player.MaxStamina, "Gliding/dashing should consume stamina");

            // =========================================================================
            // 4. QUEST PARCELS + MOVING 999 TRAIN & TRAM
            // =========================================================================
            Assert.AreEqual(0, quest.CollectedCount);
            quest.Parcels[0].Collect(player);
            Assert.AreEqual(1, quest.CollectedCount, "Parcel pickup should increment quest progress");
            Assert.Greater(Vector3.Distance(trainStart, train.transform.position), 0.5f, "999 Steam Train must move along Viaduct");
            Assert.Greater(Vector3.Distance(tramStart, tram.transform.position), 0.2f, "Old Tram must move along Boulevard");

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
