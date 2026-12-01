using System.Collections;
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
        public IEnumerator AcropolisOpenTown_WitchParkourGlideTrainAndQuest_AllWork()
        {
            SceneManager.LoadScene("WitchCourier_Acropolis", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var player = Object.FindAnyObjectByType<WitchCourierController>();
            var cam = Object.FindAnyObjectByType<WitchThirdPersonCamera>();
            var quest = Object.FindAnyObjectByType<DeliveryQuestManager>();
            var audioDir = Object.FindAnyObjectByType<WitchAudioDirector>();
            var train = Object.FindAnyObjectByType<MovingSteamTrain>();
            var tram = Object.FindAnyObjectByType<MovingOldTram>();
            var hud = Object.FindAnyObjectByType<WitchGenshinHUD>();

            Assert.IsNotNull(player, "WitchCourierController missing");
            Assert.IsNotNull(cam, "WitchThirdPersonCamera missing");
            Assert.IsNotNull(quest, "DeliveryQuestManager missing");
            Assert.IsNotNull(audioDir, "WitchAudioDirector missing");
            Assert.IsNotNull(train, "MovingSteamTrain missing");
            Assert.IsNotNull(tram, "MovingOldTram missing");
            Assert.IsNotNull(hud, "WitchGenshinHUD missing");
            Assert.AreEqual(6, quest.TotalCount, "Expected 6 Acropolis delivery parcels");
            Assert.IsTrue(audioDir.BgmTracks != null && audioDir.BgmTracks.Length == 4 && audioDir.BgmTracks[0] != null,
                "All 4 orchestral BGM tracks must be wired");

            Vector3 trainStart = train.transform.position;
            Vector3 tramStart = tram.transform.position;
            Vector3 playerStart = player.transform.position;

            // 1. Test Sprint + WuWa Arcane Dash forward down Main Boulevard
            player.UseTestOverride = true;
            player.TestMoveInput = new Vector2(0f, 1f);
            player.TestSprint = true;
            player.TestDashQueued = true;

            float peakSpeed = 0f;
            for (int i = 0; i < 35; i++)
            {
                peakSpeed = Mathf.Max(peakSpeed, player.HorizontalSpeed);
                yield return new WaitForFixedUpdate();
            }
            Assert.Greater(peakSpeed, 9.5f, "Expected WuWa sprint/dash speed > 9.5 m/s");
            Assert.Greater(Vector3.Distance(playerStart, player.transform.position), 3.0f, "Witch did not advance forward");

            // 2. Test [Q] Arcane Gale Boost + Mid-Air Magic Broom Gliding!
            float yBeforeGale = player.transform.position.y;
            player.TestGaleQueued = true;
            yield return null;
            for (int i = 0; i < 12; i++) yield return new WaitForFixedUpdate();
            Assert.Greater(player.transform.position.y, yBeforeGale + 1.5f, "Arcane Gale [Q] should launch Witch upward");

            player.TestJumpQueued = true; // Mid-air Space deploys Magic Broom Glide!
            yield return null;
            yield return null;
            Assert.IsTrue(player.IsBroomGliding, "Mid-air Space should activate Magic Broom Gliding");
            Assert.AreEqual(WitchMoveState.BroomGlide, player.State);

            for (int i = 0; i < 18; i++) yield return new WaitForFixedUpdate();
            Assert.Less(player.CurrentStamina, player.MaxStamina, "Gliding/dashing should consume Genshin stamina");

            // 3. Test Delivery Parcel Collection
            Assert.AreEqual(0, quest.CollectedCount);
            quest.Parcels[0].Collect(player);
            Assert.AreEqual(1, quest.CollectedCount, "Parcel pickup should increment quest progress");

            // 4. Verify Living Train & Old Tram actually moved!
            Assert.Greater(Vector3.Distance(trainStart, train.transform.position), 0.5f, "999 Steam Train must move along Viaduct");
            Assert.Greater(Vector3.Distance(tramStart, tram.transform.position), 0.2f, "Old Tram must move along Boulevard");

            player.UseTestOverride = false;
        }
    }
}
