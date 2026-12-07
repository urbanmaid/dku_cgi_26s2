using System.Collections.Generic;
using UnityEngine;

namespace WitchCourier
{
    /// <summary>
    /// Drives our VRoid Anime Witch-Courier Heroine via a real Unity Humanoid Animator
    /// (Quaternius CC0 locomotion clips: Idle, Walk, Run, Sprint, Jump, Fall, Land, Slide, BroomSit, Spell),
    /// plus genuine LateUpdate SpringBone physics on VRoid Hair & Baroque Skirt chains,
    /// natural anime eye blinking / joyful broom-ride expressions, and smooth world-meter Magic Broom mounting!
    /// ZERO scaled-hips offsets -> feet stay 100% grounded on Y = 0 and character NEVER detaches from camera!
    /// </summary>
    public sealed class WitchAnimatorDriver : MonoBehaviour
    {
        public WitchCourierController Controller;
        public Transform ArmatureRoot;
        public Animator HumanoidAnimator;
        public WitchBroomHandIK BroomHandIK;
        public Transform MagicBroomTransform;
        public ParticleSystem BroomSparkleVFX;
        public ParticleSystem DashBurstVFX;
        public ParticleSystem GaleBurstVFX;

        private sealed class SpringBoneNode
        {
            public Transform Bone;
            public Quaternion RestLocalRot;
            public Vector3 CurrentEuler;
            public Vector3 AngularVel;
            public float Stiffness;
            public float Drag;
            public float WindInfluence;
            public bool IsSkirt;
            public bool IsFrontSkirt;
        }

        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashGrounded = Animator.StringToHash("Grounded");
        private static readonly int HashVertVel = Animator.StringToHash("VerticalVel");
        private static readonly int HashOnBroom = Animator.StringToHash("OnBroom");
        private static readonly int HashSliding = Animator.StringToHash("Sliding");
        private static readonly int HashWallClimbing = Animator.StringToHash("WallClimbing");
        private static readonly int HashWallClimbSpeed = Animator.StringToHash("WallClimbSpeed");
        private static readonly int HashWallRunning = Animator.StringToHash("WallRunning");
        private static readonly int HashDash = Animator.StringToHash("Dash");
        private static readonly int HashGale = Animator.StringToHash("Gale");

        private readonly List<SpringBoneNode> springNodes = new List<SpringBoneNode>();
        private SkinnedMeshRenderer faceMesh;
        private int blinkIdx = -1;
        private int joyIdx = -1;
        private int funIdx = -1;

        private float blinkTimer = 2.4f;
        private float blinkPhase;
        private float joyWeight;
        private float broomBlend;
        private float hoverTime;
        private Vector3 prevWorldPos;
        private bool initialized;

        private void Start()
        {
            InitializeRig();
            prevWorldPos = transform.position;
            if (Controller != null)
            {
                Controller.OnDashTriggered += () =>
                {
                    if (DashBurstVFX != null) DashBurstVFX.Play();
                    if (HumanoidAnimator != null && HumanoidAnimator.runtimeAnimatorController != null)
                        HumanoidAnimator.SetTrigger(HashDash);
                };
                Controller.OnArcaneGaleCast += () =>
                {
                    if (GaleBurstVFX != null) GaleBurstVFX.Play();
                    if (HumanoidAnimator != null && HumanoidAnimator.runtimeAnimatorController != null)
                        HumanoidAnimator.SetTrigger(HashGale);
                };
            }
        }

        private void InitializeRig()
        {
            if (initialized) return;
            Transform root = ArmatureRoot != null ? ArmatureRoot : transform;

            if (HumanoidAnimator == null)
                HumanoidAnimator = root.GetComponentInChildren<Animator>(true);
            if (HumanoidAnimator != null)
                HumanoidAnimator.applyRootMotion = false;
            if (BroomHandIK == null && HumanoidAnimator != null)
                BroomHandIK = HumanoidAnimator.GetComponent<WitchBroomHandIK>();

            // Discover VRoid Face SkinnedMeshRenderer & BlendShapes (Blink / Joy / Fun!)
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null || smr.sharedMesh.blendShapeCount == 0) continue;
                faceMesh = smr;
                var m = smr.sharedMesh;
                for (int i = 0; i < m.blendShapeCount; i++)
                {
                    string bn = m.GetBlendShapeName(i);
                    if (bn.Contains("Fcl_EYE_Close") && !bn.Contains("_L") && !bn.Contains("_R")) blinkIdx = i;
                    else if (bn.Contains("Fcl_ALL_Joy")) joyIdx = i;
                    else if (bn.Contains("Fcl_ALL_Fun")) funIdx = i;
                }
                break;
            }

            // Discover VRoid SpringBone Hair, Skirt, and Baroque Sleeve joints for Genshin-style flowing motion!
            springNodes.Clear();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                bool isHair = n.StartsWith("HairJoint-");
                bool isSkirt = n.Contains("Skirt");
                bool isSleeve = n.Contains("TipSleeve") || n.Contains("LowerSleeve");
                if (!isHair && !isSkirt && !isSleeve) continue;

                springNodes.Add(new SpringBoneNode
                {
                    Bone = t,
                    RestLocalRot = t.localRotation,
                    Stiffness = isHair ? 55f : (isSkirt ? 68f : 75f),
                    Drag = isHair ? 6.5f : 7.5f,
                    WindInfluence = isHair ? 1.0f : (isSkirt ? 0.35f : 0.45f),
                    IsSkirt = isSkirt,
                    IsFrontSkirt = isSkirt && (n.Contains("Front") || n.Contains("_F_") || n.Contains("Skirt_0") || n.Contains("Skirt_1") || n.Contains("Skirt_7"))
                });
            }

            initialized = true;
        }

        private void Update()
        {
            if (Controller == null) return;
            if (!initialized) InitializeRig();

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            hoverTime += dt;

            bool onBroom = Controller.IsOnBroom;
            broomBlend = Mathf.MoveTowards(broomBlend, onBroom ? 1f : 0f, dt * 6.5f);

            // Feed clean parameters to Unity Humanoid Animator (ZERO raw bone teleportation!)
            if (HumanoidAnimator != null && HumanoidAnimator.runtimeAnimatorController != null)
            {
                HumanoidAnimator.SetFloat(HashSpeed, Controller.HorizontalSpeed, 0.08f, dt);
                HumanoidAnimator.SetBool(HashGrounded, Controller.IsGrounded);
                HumanoidAnimator.SetFloat(HashVertVel, Controller.VerticalSpeed);
                HumanoidAnimator.SetBool(HashOnBroom, onBroom);
                HumanoidAnimator.SetBool(HashSliding, Controller.IsSliding);
                HumanoidAnimator.SetBool(HashWallClimbing, Controller.IsWallClimbing);
                HumanoidAnimator.SetFloat(HashWallClimbSpeed, Controller.WallClimbAnimSpeed);
                HumanoidAnimator.SetBool(HashWallRunning, Controller.IsWallRunning);
            }

            // Keep visual root cleanly planted at exact Y = 0 on ground; subtle hover breath on broom,
            // crisp wall-hugging tilt during WallClimb, and dynamic WuWa aerial sway during free-fall!
            if (Controller.VisualRoot != null)
            {
                bool isFreeFall = !Controller.IsGrounded && !onBroom && !Controller.IsWallRunning && !Controller.IsDashing;
                float broomHoverY = onBroom ? (0.08f + 0.03f * Mathf.Sin(hoverTime * 3.4f)) : 0f;
                float broomBankZ = -Controller.TurnInputRate * (onBroom ? 16f : (Controller.IsWallRunning ? 0f : 4.5f));
                // Iconic Spider-Man / Titanfall 32-degree sideways body lean away from the wall!
                float wallRollZ = Controller.IsWallRunning ? Controller.WallRunSide * 32f : 0f;
                float fallSwayZ = isFreeFall ? (2.5f * Mathf.Sin(hoverTime * 4.5f)) : 0f;

                float pitchX = 0f;
                if (onBroom)
                    pitchX = Mathf.Clamp(-Controller.VerticalSpeed * 2.0f + Controller.HorizontalSpeed * 0.45f, -15f, 16f) * broomBlend;
                else if (Controller.IsDashing)
                    pitchX = 14f;
                else if (Controller.IsWallRunning)
                    pitchX = 11f;
                else if (isFreeFall)
                    pitchX = Mathf.Clamp(-Controller.VerticalSpeed * 0.65f, -4f, 12f);

                // Shift VisualRoot slightly toward the wall during Spider-Man WallRun so her boots visually plant on the stone!
                float wallHugX = Controller.IsWallRunning ? (Controller.WallRunSide * 0.16f) : 0f;
                Vector3 targetLocalPos = new Vector3(wallHugX, broomHoverY * broomBlend, 0f);
                Quaternion targetLocalRot = Quaternion.Euler(pitchX, 0f, broomBankZ + wallRollZ + fallSwayZ);

                Controller.VisualRoot.localPosition = Vector3.Lerp(Controller.VisualRoot.localPosition, targetLocalPos, 1f - Mathf.Exp(-14f * dt));
                Controller.VisualRoot.localRotation = Quaternion.Slerp(Controller.VisualRoot.localRotation, targetLocalRot, 1f - Mathf.Exp(-14f * dt));
            }

            // Smooth world-meter Magic Broom positioning (MagicBroomPivot has +Z = lantern front, -Z = straw tail):
            // On foot -> diagonally holstered behind back; On Broom -> positioned directly beneath her side-saddle hips
            // with the wooden shaft extending cleanly forward right into BOTH of her gripping hands!
            if (MagicBroomTransform != null && Controller.HasBroom)
            {
                float gentleFloat = 0.020f * Mathf.Sin(hoverTime * 2.6f);
                Vector3 backPos = new Vector3(-0.04f, 0.92f + gentleFloat, -0.25f);
                Quaternion backRot = Quaternion.Euler(34f, -118f, 0f);

                float ridePitch = Mathf.Clamp(-Controller.VerticalSpeed * 2.2f + 2.0f * Mathf.Sin(hoverTime * 3.0f), -16f, 16f);
                float rideBank = -Controller.TurnInputRate * 18f;
                Vector3 ridePos = new Vector3(0f, 0.85f + 0.025f * Mathf.Sin(hoverTime * 3.4f), 0.10f);
                Quaternion rideRot = Quaternion.Euler(ridePitch - 3f, 0f, rideBank);

                MagicBroomTransform.localPosition = Vector3.Lerp(backPos, ridePos, broomBlend);
                MagicBroomTransform.localRotation = Quaternion.Slerp(backRot, rideRot, broomBlend);
            }

            // Drive Humanoid Hand IK weight cleanly onto the broom shaft!
            if (BroomHandIK != null)
            {
                BroomHandIK.BroomIKWeight = Mathf.SmoothStep(0f, 1f, broomBlend);
            }

            // Sparkle particle trail when riding Magic Broom or Sprinting/Dashing
            if (BroomSparkleVFX != null)
            {
                var em = BroomSparkleVFX.emission;
                em.enabled = onBroom || Controller.IsDashing || Controller.State == WitchMoveState.Sprint;
            }

            UpdateAnimeExpressions(dt, onBroom);
        }

        private void LateUpdate()
        {
            if (Controller == null || !initialized) return;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt <= 0f) return;

            // Compute character velocity in local frame for real Genshin-style hair & skirt spring sway!
            Vector3 worldVel = (transform.position - prevWorldPos) / dt;
            prevWorldPos = transform.position;
            Vector3 localVel = transform.InverseTransformDirection(worldVel);

            float windFwd = Mathf.Clamp(localVel.z * 2.2f, -12f, 26f) + 2.5f * Mathf.Sin(hoverTime * 2.1f);
            float windSide = Mathf.Clamp(-localVel.x * 2.4f - Controller.TurnInputRate * 14f, -18f, 18f);
            bool isFreeFalling = !Controller.IsGrounded && !Controller.IsOnBroom && !Controller.IsWallClimbing && !Controller.IsWallRunning && Controller.VerticalSpeed < -1.0f;
            float fallBillow = isFreeFalling ? Mathf.Clamp01(-Controller.VerticalSpeed / 11f) : 0f;
            float windVert = Mathf.Clamp(-localVel.y * (isFreeFalling ? 2.4f : 1.4f), -12f, isFreeFalling ? 34f : 18f);

            for (int i = 0; i < springNodes.Count; i++)
            {
                var node = springNodes[i];
                if (node.Bone == null) continue;

                float phase = hoverTime * (isFreeFalling ? 8.2f : 3.2f) + i * 0.65f;
                float skirtDrapePitch = 0f;
                if (node.IsSkirt && (broomBlend > 0.05f || !Controller.IsGrounded))
                {
                    // Gracefully drape baroque skirt downward over thighs during side-saddle broom flight, wall-climb & WuWa free-fall!
                    float airBlend = Mathf.Max(broomBlend, Controller.IsGrounded ? 0f : 0.80f);
                    skirtDrapePitch = (node.IsFrontSkirt ? -24f : -12f) * airBlend;
                }
                float windScale = (node.IsSkirt && (broomBlend > 0.1f || !Controller.IsGrounded)) ? (node.WindInfluence * 0.22f) : node.WindInfluence;
                float hairUpLift = (!node.IsSkirt && isFreeFalling) ? (18f * fallBillow + 5.5f * Mathf.Sin(phase)) : 0f;
                Vector3 targetEuler = new Vector3(
                    skirtDrapePitch + hairUpLift + (windFwd + windVert * 0.65f + 2.4f * Mathf.Sin(phase)) * windScale,
                    0f,
                    (windSide + (isFreeFalling ? 4.5f : 1.8f) * Mathf.Cos(phase * 0.85f)) * windScale
                );

                // Critically damped spring integration applied cleanly relative to RestLocalRot (never accumulates!)
                Vector3 accel = (targetEuler - node.CurrentEuler) * node.Stiffness - node.AngularVel * node.Drag;
                node.AngularVel += accel * dt;
                node.CurrentEuler += node.AngularVel * dt;
                node.CurrentEuler.x = Mathf.Clamp(node.CurrentEuler.x, -32f, node.IsSkirt ? 12f : 38f);
                node.CurrentEuler.z = Mathf.Clamp(node.CurrentEuler.z, -22f, 22f);

                node.Bone.localRotation = node.RestLocalRot * Quaternion.Euler(node.CurrentEuler);
            }
        }

        private void UpdateAnimeExpressions(float dt, bool onBroom)
        {
            if (faceMesh == null) return;

            // Natural anime eye blink every 2.8 - 5.2 seconds
            blinkTimer -= dt;
            float blinkWeight = 0f;
            if (blinkTimer <= 0f)
            {
                blinkPhase += dt * 11.5f;
                if (blinkPhase >= Mathf.PI)
                {
                    blinkPhase = 0f;
                    blinkTimer = Random.Range(2.8f, 5.2f);
                }
                else
                {
                    blinkWeight = Mathf.Sin(blinkPhase) * 100f;
                }
            }
            if (blinkIdx >= 0) faceMesh.SetBlendShapeWeight(blinkIdx, blinkWeight);

            // Cheerful anime smile while gliding/flying on her Magic Broom!
            float targetJoy = onBroom ? 42f : 12f;
            joyWeight = Mathf.MoveTowards(joyWeight, targetJoy, dt * 80f);
            if (funIdx >= 0) faceMesh.SetBlendShapeWeight(funIdx, joyWeight);
            else if (joyIdx >= 0) faceMesh.SetBlendShapeWeight(joyIdx, joyWeight * 0.7f);
        }
    }
}
