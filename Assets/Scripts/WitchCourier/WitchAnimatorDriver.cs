using System.Collections.Generic;
using UnityEngine;

namespace WitchCourier
{
    /// <summary>
    /// Smoothly animates the Blender 5.3 WitchArmature skeleton in real time with Genshin/WuWa responsiveness:
    /// breathing idle, energetic sprint, dynamic wind-blown cape & twin-tails, wall-run lean, low slide,
    /// and signature Magic Broom Gliding (smoothly bringing the broom from her back to directly beneath her seat!).
    /// </summary>
    public sealed class WitchAnimatorDriver : MonoBehaviour
    {
        public WitchCourierController Controller;
        public Transform ArmatureRoot;
        public ParticleSystem BroomSparkleVFX;
        public ParticleSystem DashBurstVFX;
        public ParticleSystem GaleBurstVFX;

        private readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        private readonly Dictionary<string, Quaternion> baseRot = new Dictionary<string, Quaternion>();
        private readonly Dictionary<string, Vector3> basePos = new Dictionary<string, Vector3>();

        private float animTime;
        private float glideBlend;
        private float runBlend;
        private float slideBlend;
        private float airBlend;
        private float wallBlend;
        private bool initialized;

        private void Start()
        {
            CacheBones();
            if (Controller != null)
            {
                Controller.OnDashTriggered += () => { if (DashBurstVFX != null) DashBurstVFX.Play(); };
                Controller.OnArcaneGaleCast += () => { if (GaleBurstVFX != null) GaleBurstVFX.Play(); };
            }
        }

        private void CacheBones()
        {
            if (initialized) return;
            Transform root = ArmatureRoot != null ? ArmatureRoot : transform;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!bones.ContainsKey(t.name))
                {
                    bones[t.name] = t;
                    baseRot[t.name] = t.localRotation;
                    basePos[t.name] = t.localPosition;
                }
            }
            initialized = bones.Count > 0;
        }

        private void LateUpdate()
        {
            if (Controller == null) return;
            if (!initialized) CacheBones();

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float spd = Controller.HorizontalSpeed;
            bool gliding = Controller.IsBroomGliding;
            bool sliding = Controller.IsSliding;
            bool wallRun = Controller.IsWallRunning;
            bool grounded = Controller.IsGrounded;

            glideBlend = Mathf.MoveTowards(glideBlend, gliding ? 1f : 0f, dt * 6.5f);
            slideBlend = Mathf.MoveTowards(slideBlend, sliding ? 1f : 0f, dt * 9f);
            wallBlend = Mathf.MoveTowards(wallBlend, wallRun ? 1f : 0f, dt * 8f);
            airBlend = Mathf.MoveTowards(airBlend, (!grounded && !gliding && !wallRun) ? 1f : 0f, dt * 7f);
            float targetRun = (grounded && !sliding && !gliding) ? Mathf.Clamp01(spd / 7.5f) : (wallRun ? 1f : 0f);
            runBlend = Mathf.MoveTowards(runBlend, targetRun, dt * 9f);

            float cycleSpeed = gliding ? 3.2f : (spd > 8.5f ? 11.5f : (spd > 0.5f ? 8.5f : 2.2f));
            animTime += dt * cycleSpeed;

            float s = Mathf.Sin(animTime);
            float c = Mathf.Cos(animTime);
            float s2 = Mathf.Sin(animTime * 2f);

            // Toggle continuous magic sparkle particles during Broom Glide / Sprint Dash
            if (BroomSparkleVFX != null)
            {
                var em = BroomSparkleVFX.emission;
                em.enabled = gliding || Controller.IsDashing || Controller.State == WitchMoveState.Sprint;
            }

            // Reset to rest pose, then layer procedural anime kinematics
            float bankDeg = -Controller.TurnInputRate * (gliding ? 22f : 10f);
            float wallRoll = wallRun ? -Controller.WallRunSide * 18f : 0f;

            // Hips vertical bob & overall lean
            float hipsBob = (0.012f * s) * (1f - runBlend) + (0.045f * Mathf.Abs(s) - 0.03f) * runBlend
                            + (0.14f + 0.04f * s) * glideBlend - 0.36f * slideBlend;
            float hipsPitch = 10f * runBlend + 6f * glideBlend - 36f * slideBlend;
            float hipsYaw = 14f * glideBlend;
            ApplyBone("Hips", new Vector3(0f, hipsBob, 0f), new Vector3(hipsPitch, hipsYaw, bankDeg + wallRoll));

            // Spine & Chest energetic anime posture
            ApplyBone("Spine", Vector3.zero, new Vector3(12f * runBlend + 10f * glideBlend + 18f * slideBlend, 6f * s * runBlend - 8f * glideBlend, 0f));
            ApplyBone("Chest", Vector3.zero, new Vector3(6f * runBlend + 2f * s * (1f - runBlend), -9f * s * runBlend, 0f));
            ApplyBone("Head", Vector3.zero, new Vector3(-14f * runBlend - 10f * glideBlend + 16f * slideBlend, 3f * c * (1f - runBlend) - 6f * glideBlend, -bankDeg * 0.4f));

            // Secondary wind-blown hair & burgundy cape physics (pure Genshin/WuWa visual juice!)
            float windPush = Mathf.Clamp(spd * 3.4f, 5f, 48f) + (gliding ? 18f : 0f);
            ApplyBone("CapeBack", Vector3.zero, new Vector3(windPush + 7f * s2, 0f, bankDeg * 0.6f));
            ApplyBone("HairBack", Vector3.zero, new Vector3(windPush * 0.85f + 6f * s2, 0f, bankDeg * 0.5f));
            ApplyBone("HairTwinL", Vector3.zero, new Vector3(windPush * 0.92f + 8f * s2, 0f, 10f + windPush * 0.25f));
            ApplyBone("HairTwinR", Vector3.zero, new Vector3(windPush * 0.92f + 8f * s2, 0f, -10f - windPush * 0.25f));
            ApplyBone("HatBone", Vector3.zero, new Vector3(-windPush * 0.14f, 0f, bankDeg * 0.25f));

            // Arms
            float armSwing = 44f * s * runBlend;
            ApplyBone("UpperArm_L", Vector3.zero, new Vector3(
                -armSwing + 42f * glideBlend + 25f * airBlend - 25f * slideBlend,
                0f,
                -10f + 22f * glideBlend - 26f * airBlend));
            ApplyBone("LowerArm_L", Vector3.zero, new Vector3(16f + 34f * runBlend + 22f * glideBlend, 0f, 14f * glideBlend));

            ApplyBone("UpperArm_R", Vector3.zero, new Vector3(
                armSwing + 32f * glideBlend - 20f * airBlend + 32f * slideBlend,
                0f,
                10f - 24f * glideBlend + 26f * airBlend));
            ApplyBone("LowerArm_R", Vector3.zero, new Vector3(16f + 34f * runBlend + 28f * glideBlend, 0f, -14f * glideBlend));

            // Legs
            float legSwing = 46f * s * runBlend;
            float kneeL = (-Mathf.Max(0f, -56f * s) - 12f) * runBlend - 66f * glideBlend - 46f * airBlend - 12f * slideBlend;
            float kneeR = (-Mathf.Max(0f, 56f * s) - 12f) * runBlend - 56f * glideBlend - 22f * airBlend - 72f * slideBlend;

            ApplyBone("Thigh_L", Vector3.zero, new Vector3(legSwing + 54f * glideBlend + 34f * airBlend + 62f * slideBlend, 0f, 6f * glideBlend));
            ApplyBone("Shin_L", Vector3.zero, new Vector3(kneeL, 0f, 0f));
            ApplyBone("Thigh_R", Vector3.zero, new Vector3(-legSwing + 42f * glideBlend - 12f * airBlend + 30f * slideBlend, 0f, -8f * glideBlend));
            ApplyBone("Shin_R", Vector3.zero, new Vector3(kneeR, 0f, 0f));

            // Signature Magic Broom positioning: smoothly transitions from diagonal back-carry -> right beneath her for Broom Gliding!
            Vector3 broomBackPos = new Vector3(0.04f, 0.03f * s, -0.06f);
            Vector3 broomBackRot = new Vector3(18f, -74f, 48f);
            Vector3 broomRidePos = new Vector3(0.0f, -0.20f + 0.035f * s, 0.24f);
            Vector3 broomRideRot = new Vector3(-7f + 2f * s, 0f, bankDeg * 0.5f);

            Vector3 bPos = Vector3.Lerp(broomBackPos, broomRidePos, glideBlend);
            Vector3 bRot = Vector3.Lerp(broomBackRot, broomRideRot, glideBlend);
            ApplyBone("BroomBone", bPos, bRot);
        }

        private void ApplyBone(string boneName, Vector3 offsetPos, Vector3 offsetEulerDeg)
        {
            if (!bones.TryGetValue(boneName, out var tr)) return;
            tr.localPosition = basePos[boneName] + offsetPos;
            tr.localRotation = baseRot[boneName] * Quaternion.Euler(offsetEulerDeg);
        }
    }
}
