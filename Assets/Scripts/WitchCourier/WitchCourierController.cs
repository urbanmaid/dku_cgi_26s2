using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WitchCourier
{
    public enum WitchMoveState
    {
        Idle,
        Walk,
        Run,
        Sprint,
        Dash,
        Jump,
        Fall,
        BroomGlide,
        BroomFly,
        WallRun,
        WallClimb,
        Slide
    }

    [RequireComponent(typeof(CharacterController))]
    public sealed class WitchCourierController : MonoBehaviour
    {
        public const float MaxFlightSeconds = 12f;

        [Header("Core Speeds (Genshin / WuWa Feel)")]
        public float WalkSpeed = 3.2f;
        public float RunSpeed = 6.8f;
        public float SprintSpeed = 11.2f;
        public float DashSpeed = 19.2f;
        public float GlideSpeed = 12.2f;
        public float BroomFlySpeed = 14.8f;
        public float BroomBoostSpeed = 20.5f;
        public float BroomVerticalSpeed = 6.2f;
        public float MaxFlightAltitude = 46.0f;
        public float SlideSpeed = 12.5f;
        public float WallRunSpeed = 11.4f;
        public float WallRunSprintSpeed = 13.8f;
        public float WallKickOutSpeed = 8.6f;
        public float WallKickForwardSpeed = 9.8f;
        public float WallKickUpMultiplier = 1.25f;

        [Header("Jump, Gravity & Magic Broom Gliding")]
        public float JumpHeight = 2.15f;
        public float Gravity = 24.0f;
        public float MaxFallSpeed = 28.0f;
        public float GlideFallSpeed = 1.65f;
        public float AirControl = 0.72f;
        public float TurnSmoothSpeed = 14.0f;

        [Header("Stamina & Skills")]
        public float MaxStamina = 100f;
        public float SprintStaminaCost = 12f;
        public float GlideStaminaCost = 7f;
        public float BroomBoostStaminaCost = 14f;
        public float DashStaminaCost = 16f;
        public float StaminaRegenRate = 30f;
        public float ArcaneGaleCooldown = 4.5f;
        public float ArcaneGaleUpSpeed = 10.8f;

        [Header("References")]
        public Transform CameraTransform;
        public Transform VisualRoot;

        [SerializeField] private Transform broomPickupSpawn;
        [SerializeField] private GameObject broomPickupEffect;

        [Tooltip("Optional water volumes. Each trigger box's top is the water surface.")]
        [SerializeField] private BoxCollider[] waterVolumes = Array.Empty<BoxCollider>();

        [Tooltip("Guard vision triggers in encounter order, starting with guard 1.")]
        [SerializeField] private MeshCollider[] guardVisionVolumes = Array.Empty<MeshCollider>();

        [SerializeField] private bool respawnAtLevelStartWithoutCheckpoint;

        // Public Read-Only Gameplay State for Animator, Camera, Audio & HUD
        public WitchMoveState State { get; private set; } = WitchMoveState.Idle;
        public float CurrentStamina { get; private set; }
        public float ArcaneGaleRemainingCooldown { get; private set; }
        public float DashRemainingCooldown { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float HorizontalSpeed => new Vector3(Velocity.x, 0f, Velocity.z).magnitude;
        public float VerticalSpeed => Velocity.y;
        public bool IsGrounded { get; private set; }
        public bool IsBroomGliding { get; private set; }
        public bool IsBroomFlying { get; private set; }
        public bool IsOnBroom => IsBroomGliding || IsBroomFlying;
        public bool HasBroom { get; private set; }
        public float FlightSecondsRemaining { get; private set; } = MaxFlightSeconds;
        public bool IsWallRunning { get; private set; }
        public bool IsWallClimbing => false;
        public float WallClimbAnimSpeed => 0f;
        public Vector3 WallNormal => wallNormal;
        public int WallRunSide { get; private set; } // -1 left wall, +1 right wall, 0 none
        public bool IsSliding => slideTimer > 0f;
        public bool IsDashing => dashTimer > 0f;
        public float TurnInputRate { get; private set; }
        public Vector3 SafeRespawnPoint
        {
            get => checkpointPosition ?? (respawnAtLevelStartWithoutCheckpoint ? spawnPosition : lastGroundedPosition);
            set => checkpointPosition = value;
        }

        internal bool TryActivateCheckpoint(int order, Vector3 position)
        {
            if (order <= activeCheckpointOrder) return false;
            activeCheckpointOrder = order;
            SafeRespawnPoint = position;
            return true;
        }

        // Events for Audio, Animator & VFX
        public event Action OnJumped;
        public event Action<float> OnLanded;
        public event Action OnDashTriggered;
        public event Action OnSlideTriggered;
        public event Action OnBroomGlideStarted;
        public event Action OnBroomGlideEnded;
        public event Action OnWallRunStarted;
        public event Action OnArcaneGaleCast;
        public event Action OnFootstep;

        // Optional automated PlayMode test override
        public bool UseTestOverride { get; set; }
        public Vector2 TestMoveInput { get; set; }
        public bool TestSprint { get; set; }
        public bool TestJumpQueued { get; set; }
        public bool TestJumpHeld { get; set; }
        public bool TestDashQueued { get; set; }
        public bool TestGaleQueued { get; set; }
        public bool TestSlideQueued { get; set; }
        public bool TestBroomToggleQueued { get; set; }

        private CharacterController cc;
        private Vector3 horizVel;
        private float vertVel;
        private Vector3 groundNormal = Vector3.up;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float jumpSuppressGroundTimer;
        private float dashTimer;
        private float slideTimer;
        private float stepDistanceAccum;
        private float windUpdraftBonus;
        private float wallRunGraceTimer;
        private float wallRunDuration;
        private Vector3 wallNormal;
        private Vector3 wallRunDir;
        private bool wasGrounded;
        private float prevYaw;
        private float defaultHeight = 1.66f;
        private float defaultCenterY = 0.83f;
        private int solidWorldMask;
        private Vector3? checkpointPosition;
        private int activeCheckpointOrder;
        private bool hitRespawnHazard;
        private Vector3 lastGroundedPosition;
        private float lastGroundedYaw;
        private Vector3 spawnPosition;
        private float spawnYaw;
        private readonly Collider[] guardVisionHits = new Collider[16];
        private Transform broomPickup;
        private Transform broomMountParent;

        private void Start()
        {
            if (HasBroom) return;
            var driver = GetComponentInChildren<WitchAnimatorDriver>(true);
            if (driver == null || driver.MagicBroomTransform == null) return;

            broomPickup = driver.MagicBroomTransform;
            broomMountParent = broomPickup.parent;
            broomPickup.SetParent(null);
            broomPickup.name = "Magic Broom Pickup";
            if (broomPickupSpawn != null)
            {
                broomPickup.SetPositionAndRotation(broomPickupSpawn.position, broomPickupSpawn.rotation);
                return;
            }
            Physics.SyncTransforms();
            Vector3 position = transform.position + transform.forward * 3f + Vector3.up * 0.65f;
            foreach (Vector3 direction in new[] { transform.forward, transform.right, -transform.right, -transform.forward })
            {
                Vector3 origin = transform.position + direction * 3f + Vector3.up * 1.2f;
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit ground, 2.8f, solidWorldMask, QueryTriggerInteraction.Ignore) || ground.normal.y < 0.65f) continue;
                Vector3 candidate = ground.point + Vector3.up * 0.65f;
                if (Physics.CheckSphere(candidate, 0.4f, solidWorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(transform.position + Vector3.up * 0.65f, candidate, solidWorldMask, QueryTriggerInteraction.Ignore)) continue;
                position = candidate;
                break;
            }
            broomPickup.SetPositionAndRotation(position, transform.rotation * Quaternion.Euler(0f, 25f, 0f));
        }

        public void EquipBroomAtSpawn() => HasBroom = true;

        private void OnDestroy()
        {
            if (broomPickup != null) Destroy(broomPickup.gameObject);
        }

        private void Awake()
        {
            cc = GetComponent<CharacterController>();
            defaultHeight = cc.height;
            defaultCenterY = cc.center.y;
            CurrentStamina = MaxStamina;
            spawnPosition = lastGroundedPosition = transform.position;
            spawnYaw = lastGroundedYaw = transform.eulerAngles.y;
            prevYaw = transform.eulerAngles.y;
            solidWorldMask = ~LayerMask.GetMask("Ignore Raycast");
        }

        public void ApplyWindUpdraft(float upwardForce)
        {
            // Strict sane cap so updrafts feel like smooth Genshin Anemo currents, never sky-rocketing!
            windUpdraftBonus = Mathf.Clamp(Mathf.Max(windUpdraftBonus, upwardForce), 0f, 7.2f);
        }

        public void TeleportTo(Vector3 pos, float yawDeg = 0f)
        {
            cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            horizVel = Vector3.zero;
            vertVel = 0f;
            Velocity = Vector3.zero;
            IsBroomGliding = false;
            IsBroomFlying = false;
            IsWallRunning = false;
            WallRunSide = 0;
            wallRunDuration = 0f;
            slideTimer = 0f;
            dashTimer = 0f;
            jumpSuppressGroundTimer = 0f;
            cc.enabled = true;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            ReadInputs(out Vector2 moveIn, out bool walkHeld, out bool sprintHeld,
                out bool jumpPressed, out bool jumpHeld, out bool descendHeld,
                out bool dashPressed, out bool slidePressed, out bool galePressed, out bool broomTogglePressed);

            // Cooldowns
            if (ArcaneGaleRemainingCooldown > 0f) ArcaneGaleRemainingCooldown = Mathf.Max(0f, ArcaneGaleRemainingCooldown - dt);
            if (DashRemainingCooldown > 0f) DashRemainingCooldown = Mathf.Max(0f, DashRemainingCooldown - dt);
            if (wallRunGraceTimer > 0f) wallRunGraceTimer = Mathf.Max(0f, wallRunGraceTimer - dt);
            if (jumpSuppressGroundTimer > 0f) jumpSuppressGroundTimer = Mathf.Max(0f, jumpSuppressGroundTimer - dt);

            // Rock-solid ground detection:
            // Only probe below feet when not right after jumping and not actively ascending in broom flight!
            groundNormal = Vector3.up;
            bool probeGround = false;
            if (jumpSuppressGroundTimer <= 0f && vertVel <= 0.35f && !IsBroomFlying)
            {
                Vector3 sphereStart = transform.position + Vector3.up * (cc.radius + 0.08f);
                if (Physics.SphereCast(sphereStart, cc.radius * 0.82f, Vector3.down, out RaycastHit gHit, 0.16f, solidWorldMask, QueryTriggerInteraction.Ignore))
                {
                    if (gHit.normal.y > 0.55f)
                    {
                        probeGround = true;
                        groundNormal = gHit.normal;
                    }
                }
            }
            IsGrounded = (jumpSuppressGroundTimer <= 0f && !IsBroomFlying) && (cc.isGrounded || probeGround);

            if (IsGrounded)
            {
                if (!wasGrounded)
                {
                    float impact = Mathf.Abs(vertVel);
                    if (impact > 4.0f) OnLanded?.Invoke(impact);
                    if (IsBroomGliding) StopBroomGlide();
                }
                if (!IsOnBroom) FlightSecondsRemaining = MaxFlightSeconds;
                coyoteTimer = 0.14f;
                IsWallRunning = false;
                WallRunSide = 0;
                wallRunDuration = 0f;
                if (vertVel < 0f) vertVel = -2.2f;
            }
            else
            {
                coyoteTimer = Mathf.Max(0f, coyoteTimer - dt);
            }

            if (jumpPressed) jumpBufferTimer = 0.14f;
            else jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);

            // Camera-relative planar movement basis (handles full 360 vertical pitch safely!)
            Vector3 camFwd = CameraTransform != null ? CameraTransform.forward : transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude < 0.01f && CameraTransform != null)
            {
                camFwd = CameraTransform.up;
                camFwd.y = 0f;
            }
            if (camFwd.sqrMagnitude < 1e-4f) camFwd = transform.forward;
            camFwd.y = 0f;
            camFwd.Normalize();
            Vector3 camRight = Vector3.Cross(Vector3.up, camFwd).normalized;
            Vector3 wishDir = camFwd * moveIn.y + camRight * moveIn.x;
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            // [F] Key: Free Magic Broom Mount / Dismount (smooth Kiki-style controllable broom riding!)
            if (broomTogglePressed)
            {
                if (IsBroomFlying || IsBroomGliding)
                {
                    StopAllBroomModes();
                }
                else
                {
                    StartBroomFlight();
                }
                jumpBufferTimer = 0f;
            }

            // [Q] Arcane Gale jump skill removed per user request (clean jump + dash + free broom flight!)

            // Slide [C] or WuWa Dash [Shift / RMB]
            if (!IsBroomFlying)
            {
                if (slidePressed && IsGrounded && slideTimer <= 0f && horizVel.magnitude > 4.2f)
                {
                    slideTimer = 0.65f;
                    Vector3 sdir = wishDir.sqrMagnitude > 0.05f ? wishDir : transform.forward;
                    horizVel = sdir * SlideSpeed;
                    OnSlideTriggered?.Invoke();
                }
                else if (dashPressed && DashRemainingCooldown <= 0f && CurrentStamina >= DashStaminaCost && !IsBroomGliding && !IsWallRunning)
                {
                    DashRemainingCooldown = 0.62f;
                    dashTimer = 0.28f;
                    CurrentStamina = Mathf.Max(0f, CurrentStamina - DashStaminaCost);
                    Vector3 ddir = wishDir.sqrMagnitude > 0.05f ? wishDir : transform.forward;
                    horizVel = ddir * DashSpeed;
                    // Snappy Genshin/WuWa "슈욱!" forward leap-sprint impulse (never somersaults!)
                    if (IsGrounded)
                    {
                        vertVel = 2.6f;
                        jumpSuppressGroundTimer = 0.10f;
                        IsGrounded = false;
                    }
                    slideTimer = 0f;
                    OnDashTriggered?.Invoke();
                }
            }

            // Jump, Spider-Man Diagonal Wall-Kick, Mario Front Wall-Kick, and Mid-Air Magic Broom Gliding [Space]
            if (!IsBroomFlying)
            {
                Vector3 frontWallNorm = Vector3.zero;
                bool frontWallKickReady = !IsGrounded && !IsWallRunning && !IsOnBroom && wallRunGraceTimer <= 0f
                                          && TryProbeMarioFrontWall(out frontWallNorm);

                if (jumpBufferTimer > 0f && IsWallRunning)
                {
                    // SPIDER-MAN / MARIO DIAGONAL WALL-KICK JUMP!
                    // Launches diagonally UP + AWAY from the wall + FORWARD along the wall-run trajectory!
                    Vector3 kickFwd = wallRunDir.sqrMagnitude > 0.01f ? wallRunDir.normalized : transform.forward;
                    IsWallRunning = false;
                    WallRunSide = 0;
                    wallRunDuration = 0f;
                    wallRunGraceTimer = 0.22f;
                    jumpSuppressGroundTimer = 0.16f;
                    vertVel = Mathf.Sqrt(2f * Gravity * JumpHeight * WallKickUpMultiplier);
                    horizVel = wallNormal * WallKickOutSpeed + kickFwd * WallKickForwardSpeed;
                    jumpBufferTimer = 0f;
                    OnJumped?.Invoke();
                }
                else if (jumpBufferTimer > 0f && frontWallKickReady)
                {
                    // MARIO-STYLE FRONT WALL-KICK! Kick diagonally UP & AWAY off any wall you jump into!
                    wallRunGraceTimer = 0.22f;
                    jumpSuppressGroundTimer = 0.16f;
                    vertVel = Mathf.Sqrt(2f * Gravity * JumpHeight * 1.20f);
                    Vector3 tangent = Vector3.ProjectOnPlane(wishDir, frontWallNorm);
                    horizVel = frontWallNorm * (WallKickOutSpeed * 1.05f) + tangent * 4.0f;
                    jumpBufferTimer = 0f;
                    OnJumped?.Invoke();
                }
                else if (jumpPressed && !IsGrounded && coyoteTimer <= 0f && !IsWallRunning && jumpSuppressGroundTimer <= 0f)
                {
                    if (IsBroomGliding)
                    {
                        StopBroomGlide();
                    }
                    else if (CurrentStamina > 5f)
                    {
                        StartBroomGlide();
                    }
                    jumpBufferTimer = 0f;
                }
                else if (jumpBufferTimer > 0f && coyoteTimer > 0f)
                {
                    vertVel = Mathf.Sqrt(2f * Gravity * JumpHeight);
                    coyoteTimer = 0f;
                    jumpBufferTimer = 0f;
                    jumpSuppressGroundTimer = 0.15f;
                    slideTimer = 0f;
                    IsGrounded = false;
                    OnJumped?.Invoke();
                }
            }

            // SPIDER-MAN / MARIO SIDEWAYS WALL-RUNNING (tilted 32 deg sideways, running fast along walls!)
            bool canWallRun = !IsGrounded && !IsOnBroom && !IsSliding && wallRunGraceTimer <= 0f
                              && wallRunDuration < 2.4f && vertVel > -15.0f
                              && (moveIn.sqrMagnitude > 0.04f || wishDir.sqrMagnitude > 0.05f);
            if (canWallRun)
            {
                DetectWallRun(wishDir);
            }
            else if (IsWallRunning)
            {
                IsWallRunning = false;
                WallRunSide = 0;
                wallRunDuration = 0f;
            }

            // =========================================================================
            // HORIZONTAL & VERTICAL VELOCITY INTEGRATION
            // =========================================================================
            if (IsBroomFlying)
            {
                // Controllable Kiki-style Magic Broom Flight!
                bool boosting = sprintHeld && moveIn.sqrMagnitude > 0.05f && CurrentStamina > 2f;
                float targetSpd = boosting ? BroomBoostSpeed : BroomFlySpeed;
                Vector3 targetHoriz = wishDir * targetSpd;
                horizVel = Vector3.MoveTowards(horizVel, targetHoriz, (wishDir.sqrMagnitude > 0.01f ? 22f : 16f) * dt);

                float targetVert = 0f;
                if (jumpHeld && transform.position.y < MaxFlightAltitude)
                    targetVert = BroomVerticalSpeed;
                else if (descendHeld)
                    targetVert = -BroomVerticalSpeed;
                else if (windUpdraftBonus > 0.1f && transform.position.y < MaxFlightAltitude)
                    targetVert = Mathf.Min(windUpdraftBonus * 0.75f, BroomVerticalSpeed);

                vertVel = Mathf.Lerp(vertVel, targetVert, 1f - Mathf.Exp(-8.5f * dt));

                // Softly dismount if player intentionally descends right onto the ground!
                if (descendHeld && cc.isGrounded)
                {
                    StopAllBroomModes();
                }

                if (boosting)
                    CurrentStamina = Mathf.Max(0f, CurrentStamina - BroomBoostStaminaCost * dt);
                else
                    CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + StaminaRegenRate * 0.45f * dt);
            }
            else
            {
                // Ground, Jump, Slide, Spider-Man Sideways Wall-Run, or Mid-Air Broom Glide
                if (dashTimer > 0f)
                {
                    dashTimer -= dt;
                    horizVel = Vector3.MoveTowards(horizVel, horizVel.normalized * SprintSpeed, 14f * dt);
                }
                else if (slideTimer > 0f)
                {
                    slideTimer -= dt;
                    horizVel = Vector3.MoveTowards(horizVel, horizVel.normalized * RunSpeed, 10f * dt);
                }
                else if (IsWallRunning)
                {
                    wallRunDuration += dt;
                    Vector3 wallFwd = Vector3.Cross(wallNormal, Vector3.up);
                    if (wallFwd.sqrMagnitude > 0.001f) wallFwd.Normalize();
                    Vector3 refDir = wallRunDir.sqrMagnitude > 0.01f ? wallRunDir : (wishDir.sqrMagnitude > 0.05f ? wishDir : transform.forward);
                    if (Vector3.Dot(wallFwd, refDir) < 0f) wallFwd = -wallFwd;
                    wallRunDir = wallFwd;
                    float targetWallSpd = (sprintHeld && CurrentStamina > 2f) ? WallRunSprintSpeed : WallRunSpeed;
                    // Run briskly forward along the wall while gently hugging the wall surface!
                    horizVel = Vector3.Lerp(horizVel, wallFwd * targetWallSpd - wallNormal * 1.8f, 12f * dt);
                }
                else
                {
                    wallRunDuration = 0f;
                    bool sprinting = sprintHeld && moveIn.sqrMagnitude > 0.05f && CurrentStamina > 2f && !walkHeld;
                    float targetSpd = IsBroomGliding ? GlideSpeed : (walkHeld ? WalkSpeed : (sprinting ? SprintSpeed : RunSpeed));
                    Vector3 targetHoriz = wishDir * targetSpd;
                    float accel = IsGrounded ? (wishDir.sqrMagnitude > 0.01f ? 30f : 28f) : (IsBroomGliding ? 11f : 14f * AirControl);
                    horizVel = Vector3.MoveTowards(horizVel, targetHoriz, accel * dt);
                }

                // Vertical velocity
                if (IsWallRunning)
                {
                    // Gentle Spider-Man parkour arc along the wall (no brick-drop!)
                    vertVel = Mathf.MoveTowards(vertVel, -0.75f, 4.2f * dt);
                }
                else if (IsBroomGliding)
                {
                    if (windUpdraftBonus > 0.1f && transform.position.y < MaxFlightAltitude)
                        vertVel = Mathf.Lerp(vertVel, Mathf.Min(windUpdraftBonus, 6.5f), 5.5f * dt);
                    else
                        vertVel = Mathf.MoveTowards(vertVel, -GlideFallSpeed, Gravity * 0.50f * dt);

                    CurrentStamina -= GlideStaminaCost * dt;
                    if (CurrentStamina <= 0f)
                    {
                        CurrentStamina = 0f;
                        StopBroomGlide();
                    }
                }
                else
                {
                    if (windUpdraftBonus > 0.1f && transform.position.y < MaxFlightAltitude)
                        vertVel = Mathf.Lerp(vertVel, Mathf.Min(windUpdraftBonus * 0.60f, 5.0f), 4.0f * dt);
                    else
                        vertVel = Mathf.Max(-MaxFallSpeed, vertVel - Gravity * dt);
                }

                // Stamina management
                bool usingSprintStamina = IsGrounded && sprintHeld && horizVel.magnitude > RunSpeed + 0.8f && !IsDashing;
                if (usingSprintStamina)
                    CurrentStamina = Mathf.Max(0f, CurrentStamina - SprintStaminaCost * dt);
                else if (IsGrounded && !IsBroomGliding && !IsDashing)
                    CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + StaminaRegenRate * dt);
            }
            windUpdraftBonus = 0f;

            // Smooth collider height transition for Slide
            float targetH = IsSliding ? 0.96f : defaultHeight;
            float targetCY = IsSliding ? 0.48f : defaultCenterY;
            cc.height = Mathf.Lerp(cc.height, targetH, 16f * dt);
            cc.center = new Vector3(0f, Mathf.Lerp(cc.center.y, targetCY, 16f * dt), 0f);

            // Project ground velocity cleanly onto slopes/stairs for zero staircase stutter!
            Vector3 moveVec = new Vector3(horizVel.x, vertVel, horizVel.z);
            if (IsGrounded && vertVel <= 0f && horizVel.sqrMagnitude > 0.001f)
            {
                Vector3 sloped = Vector3.ProjectOnPlane(horizVel, groundNormal);
                if (sloped.y <= 0.45f * horizVel.magnitude)
                    moveVec = new Vector3(sloped.x, sloped.y - 2.2f, sloped.z);
            }

            Vector3 prevPos = transform.position;
            Vector3 displacement = moveVec * dt;
            if (IsOnBroom && displacement.y > 0f)
            {
                float remainingAltitude = Mathf.Max(0f, MaxFlightAltitude - prevPos.y);
                if (displacement.y > remainingAltitude)
                {
                    displacement.y = remainingAltitude;
                    vertVel = 0f;
                }
            }
            CollisionFlags flags = cc.Move(displacement);

            if (IsOnBroom && !IsTouchingFloor(flags))
            {
                FlightSecondsRemaining = Mathf.Max(0f, FlightSecondsRemaining - Time.deltaTime);
                if (FlightSecondsRemaining <= 0f) StopAllBroomModes();
            }

            // Accurate collision reaction: never stick to ceilings or push into walls!
            if ((flags & CollisionFlags.Above) != 0 && vertVel > 0f)
            {
                vertVel = 0f;
            }
            if ((flags & CollisionFlags.Sides) != 0 && horizVel.sqrMagnitude > 0.05f)
            {
                Vector3 actualDelta = (transform.position - prevPos) / Mathf.Max(dt, 0.0001f);
                Vector3 actualHoriz = new Vector3(actualDelta.x, 0f, actualDelta.z);
                if (actualHoriz.magnitude < horizVel.magnitude * 0.55f)
                    horizVel = Vector3.Lerp(horizVel, actualHoriz, 0.65f);
            }

            if (transform.position.y < -14f)
            {
                Respawn();
                return;
            }

            if (TryGetWaterHoverHeight(out float hoverHeight))
            {
                if (!HasBroom || FlightSecondsRemaining <= 0f)
                {
                    Respawn();
                    return;
                }
                if (!IsBroomFlying) StartBroomFlight();
                cc.Move(Vector3.up * (hoverHeight - transform.position.y));
                vertVel = Mathf.Max(vertVel, 2f);
                IsGrounded = false;
            }

            if (hitRespawnHazard)
            {
                Respawn();
                return;
            }

            int detectingGuard = FindDetectingGuard();
            if (detectingGuard != 0)
            {
                Respawn();

                var quest = FindAnyObjectByType<DeliveryQuestManager>();
                if (quest != null) quest.ShowToast($"병사 {detectingGuard}에게 발각됐습니다!");
                return;
            }

            if (broomPickup != null && (broomPickup.position - transform.position - Vector3.up * 0.65f).sqrMagnitude <= 1.21f)
            {
                broomPickup.SetParent(broomMountParent, false);
                broomPickup.name = "MagicBroomPivot";
                broomPickup = null;
                HasBroom = true;
                if (broomPickupEffect != null) broomPickupEffect.SetActive(false);
                var quest = FindAnyObjectByType<DeliveryQuestManager>();
                if (quest != null) quest.ShowToast("빗자루 획득! F 키로 탑승할 수 있습니다.");
            }

            Velocity = new Vector3(horizVel.x, vertVel, horizVel.z);

            // Smooth anime facing rotation: align cleanly along wall-run tangent while wall-running!
            if (IsWallRunning && wallRunDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(wallRunDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 18f * dt);
            }
            else if (horizVel.sqrMagnitude > 0.12f)
            {
                Quaternion targetRot = Quaternion.LookRotation(new Vector3(horizVel.x, 0f, horizVel.z).normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, TurnSmoothSpeed * dt);
            }

            // Track yaw turn rate for subtle broom banking & hair sway
            float curYaw = transform.eulerAngles.y;
            float dyaw = Mathf.DeltaAngle(prevYaw, curYaw);
            TurnInputRate = Mathf.Lerp(TurnInputRate, Mathf.Clamp(dyaw / Mathf.Max(dt, 0.001f) / 180f, -1f, 1f), 10f * dt);
            prevYaw = curYaw;

            // Footstep cadence events on ground or sideways wall-run
            if ((IsGrounded || IsWallRunning) && !IsSliding && !IsOnBroom && horizVel.magnitude > 1.5f)
            {
                stepDistanceAccum += horizVel.magnitude * dt;
                float stride = IsWallRunning ? 1.80f : (horizVel.magnitude > RunSpeed + 1f ? 2.45f : 1.95f);
                if (stepDistanceAccum >= stride)
                {
                    stepDistanceAccum = 0f;
                    OnFootstep?.Invoke();
                }
            }
            else
            {
                stepDistanceAccum = 1.1f;
            }

            UpdateState(walkHeld, sprintHeld);

            if (!respawnAtLevelStartWithoutCheckpoint && !checkpointPosition.HasValue && !IsOnBroom &&
                jumpSuppressGroundTimer <= 0f && HasFloorBelow())
            {
                lastGroundedPosition = transform.position;
                lastGroundedYaw = transform.eulerAngles.y;
            }

            wasGrounded = IsGrounded;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            hitRespawnHazard |= hit.collider.GetComponentInParent<RespawnHazard>() != null;
        }

        internal void RequestHazardRespawn() => hitRespawnHazard = true;

        private void Respawn()
        {
            hitRespawnHazard = false;
            float yaw = respawnAtLevelStartWithoutCheckpoint ? spawnYaw : lastGroundedYaw;
            if (checkpointPosition.HasValue) yaw = 0f;
            TeleportTo(SafeRespawnPoint + Vector3.up * 0.4f, yaw);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            wallRunGraceTimer = 0f;
            windUpdraftBonus = 0f;
            wasGrounded = false;
            IsGrounded = false;
            State = WitchMoveState.Fall;
        }

        private int FindDetectingGuard()
        {
            if (guardVisionVolumes.Length == 0) return 0;

            Bounds bounds = cc.bounds;
            float radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
            Vector3 halfSegment = Vector3.up * Mathf.Max(0f, bounds.extents.y - radius);
            Vector3 bottom = bounds.center - halfSegment;
            Vector3 top = bounds.center + halfSegment;
            Collider[] hits = guardVisionHits;
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, hits,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            if (count == hits.Length)
            {
                hits = Physics.OverlapCapsule(bottom, top, radius, Physics.AllLayers, QueryTriggerInteraction.Collide);
                count = hits.Length;
            }

            for (int i = 0; i < guardVisionVolumes.Length; i++)
            {
                MeshCollider volume = guardVisionVolumes[i];
                if (volume != null && Array.IndexOf(hits, volume, 0, count) >= 0)
                    return i + 1;
            }

            return 0;
        }

        private bool IsTouchingFloor(CollisionFlags flags) =>
            (flags & CollisionFlags.Below) != 0 || HasFloorBelow();

        private bool HasFloorBelow()
        {
            Bounds bounds = cc.bounds;
            Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + 0.1f, bounds.center.z);
            return Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.1f + cc.skinWidth,
                solidWorldMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.55f;
        }

        private bool TryGetWaterHoverHeight(out float hoverHeight)
        {
            Vector3 position = transform.position;
            // Acropolis uses the original single-height rescue plane.
            hoverHeight = -2.45f;
            if (waterVolumes.Length == 0) return position.y < hoverHeight;

            foreach (var volume in waterVolumes)
            {
                if (volume == null || !volume.enabled || !volume.gameObject.activeInHierarchy) continue;

                Bounds bounds = volume.bounds;
                float surface = bounds.max.y;
                float clearance = surface + 0.8f;
                float contactHeight = IsBroomFlying ? clearance : surface;
                if (position.x < bounds.min.x || position.x > bounds.max.x ||
                    position.z < bounds.min.z || position.z > bounds.max.z ||
                    position.y < bounds.min.y || position.y >= contactHeight) continue;

                hoverHeight = clearance;
                return true;
            }

            return false;
        }

        public void StartBroomFlight()
        {
            if (!HasBroom || FlightSecondsRemaining <= 0f) return;
            bool wasOnBroom = IsOnBroom;
            IsBroomFlying = true;
            IsBroomGliding = false;
            IsWallRunning = false;
            WallRunSide = 0;
            wallRunDuration = 0f;
            slideTimer = 0f;
            dashTimer = 0f;
            // Gentle, controlled 0.65m hover lift off ground (NEVER sky-rockets!)
            if (IsGrounded)
            {
                vertVel = 2.8f;
                jumpSuppressGroundTimer = 0.22f;
                IsGrounded = false;
            }
            else
            {
                vertVel = Mathf.Clamp(vertVel, -1.5f, 3.0f);
            }
            if (!wasOnBroom) OnBroomGlideStarted?.Invoke();
        }

        private void StartBroomGlide()
        {
            if (!HasBroom || FlightSecondsRemaining <= 0f) return;
            IsBroomGliding = true;
            IsBroomFlying = false;
            vertVel = Mathf.Clamp(vertVel, -1.2f, 2.5f);
            if (horizVel.magnitude < 7.0f)
                horizVel = transform.forward * 8.5f;
            OnBroomGlideStarted?.Invoke();
        }

        private void StopBroomGlide()
        {
            if (!IsBroomGliding) return;
            IsBroomGliding = false;
            OnBroomGlideEnded?.Invoke();
        }

        public void StopAllBroomModes()
        {
            bool wasOn = IsOnBroom;
            IsBroomGliding = false;
            IsBroomFlying = false;
            if (wasOn) OnBroomGlideEnded?.Invoke();
        }

        private static readonly string[] NonRunnableWallTokens =
        {
            "lamp", "lantern", "streetlamp", "tree", "trunk", "bollard", "bench",
            "postbox", "shopsign", "sign_", "handcart", "broom_rack",
            "fence", "guardrail", "railing", "barricade", "thorn",
            "rose", "townguard", "clockworkguard", "watchman", "automaton", "pole"
        };

        private static readonly string[] AlwaysRunnableWallTokens =
        {
            "house", "building", "cityhall", "factory",
            "clocktower", "viaduct", "retainingwall", "stonewall", "railwall", "walls"
        };

        private bool IsExcludedWallProp(Collider col)
        {
            if (col == null) return true;
            if (col.GetComponentInParent<RespawnHazard>() != null) return true;

            Transform cur = col.transform;
            for (int depth = 0; depth < 3 && cur != null; depth++)
            {
                string n = cur.name.ToLowerInvariant();
                // Explicit streetlights, lanterns, fences, trees & thin street props always win
                for (int i = 0; i < NonRunnableWallTokens.Length; i++)
                {
                    if (n.Contains(NonRunnableWallTokens[i]))
                        return true;
                }

                // Stop walking up once we hit a confirmed building or wall root
                for (int w = 0; w < AlwaysRunnableWallTokens.Length; w++)
                {
                    if (n.Contains(AlwaysRunnableWallTokens[w]))
                        return false;
                }
                cur = cur.parent;
            }
            return false;
        }

        private bool ProbeWallContinuityAt(Vector3 basePoint, Vector3 flatNormal, Vector3 tangent, float tangentOffset)
        {
            // Cast from 0.70m off the hit surface inward 1.45m so recessed windows/doorways & brick trim still register!
            Vector3 probeOrigin = basePoint + flatNormal * 0.70f + tangent * tangentOffset;
            if (!Physics.Raycast(probeOrigin, -flatNormal, out RaycastHit h, 1.45f, solidWorldMask, QueryTriggerInteraction.Ignore))
                return false;
            if (Mathf.Abs(h.normal.y) >= 0.35f || IsExcludedWallProp(h.collider))
                return false;

            Vector3 hFlatNorm = new Vector3(h.normal.x, 0f, h.normal.z).normalized;
            // Generous 60-deg tolerance handles curved turrets, bay windows, beveled bricks & modular wall joints!
            if (Vector3.Dot(hFlatNorm, flatNormal) < 0.50f)
                return false;

            float planeDist = Mathf.Abs(Vector3.Dot(h.point - basePoint, flatNormal));
            return planeDist < 0.65f;
        }

        private bool HasHorizontalWallSpan(Vector3 basePoint, Vector3 flatNormal, Vector3 tangent)
        {
            // Requires at least ~0.85m-0.90m of horizontal wall span across modular or single meshes:
            // Rejects thin streetlights/poles (<= 0.65m wide) while accepting ALL buildings & modular walls!
            bool plusNear = ProbeWallContinuityAt(basePoint, flatNormal, tangent, 0.45f);
            bool minusNear = ProbeWallContinuityAt(basePoint, flatNormal, tangent, -0.45f);
            if (plusNear && minusNear) return true;
            if (plusNear && ProbeWallContinuityAt(basePoint, flatNormal, tangent, 0.88f)) return true;
            if (minusNear && ProbeWallContinuityAt(basePoint, flatNormal, tangent, -0.88f)) return true;
            return false;
        }

        private bool IsValidRunnableWall(RaycastHit hit)
        {
            if (hit.collider == null || Mathf.Abs(hit.normal.y) >= 0.35f)
                return false;
            if (IsExcludedWallProp(hit.collider))
                return false;

            Vector3 flatNorm = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
            if (flatNorm.sqrMagnitude < 0.01f)
                return false;

            Vector3 tangent = Vector3.Cross(flatNorm, Vector3.up).normalized;

            // Check horizontal continuity at waist height OR upper-chest height
            // (so recessed ground-floor shop doorways/windows or stacked modular tiles never break wall-running!)
            Vector3 midPoint = new Vector3(hit.point.x, transform.position.y + 1.05f, hit.point.z);
            if (HasHorizontalWallSpan(midPoint, flatNorm, tangent))
                return true;

            Vector3 upperPoint = new Vector3(hit.point.x, transform.position.y + 1.65f, hit.point.z);
            return HasHorizontalWallSpan(upperPoint, flatNorm, tangent);
        }

        private bool TryProbeMarioFrontWall(out Vector3 normal)
        {
            normal = Vector3.zero;
            Vector3 origin = transform.position + Vector3.up * 0.95f;
            if (Physics.Raycast(origin, transform.forward, out RaycastHit hit, 0.95f, solidWorldMask, QueryTriggerInteraction.Ignore)
                && IsValidRunnableWall(hit))
            {
                normal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                return normal.sqrMagnitude > 0.01f;
            }
            return false;
        }

        private bool TryProbeWallSide(Vector3 probeDir, out RaycastHit bestHit)
        {
            bestHit = default;
            float reach = IsWallRunning ? 1.32f : 1.15f;

            // Sample 3 vertical heights (0.65m, 1.10m, 1.55m):
            // Requiring any 2 of 3 handles ground-floor shop awnings, cornices, doorways & modular stacked blocks!
            bool hasLow = Physics.Raycast(transform.position + Vector3.up * 0.65f, probeDir, out RaycastHit hitLow, reach, solidWorldMask, QueryTriggerInteraction.Ignore)
                          && Mathf.Abs(hitLow.normal.y) < 0.35f && !IsExcludedWallProp(hitLow.collider);
            bool hasMid = Physics.Raycast(transform.position + Vector3.up * 1.10f, probeDir, out RaycastHit hitMid, reach + 0.25f, solidWorldMask, QueryTriggerInteraction.Ignore)
                          && Mathf.Abs(hitMid.normal.y) < 0.35f && !IsExcludedWallProp(hitMid.collider);
            bool hasHigh = Physics.Raycast(transform.position + Vector3.up * 1.55f, probeDir, out RaycastHit hitHigh, reach + 0.35f, solidWorldMask, QueryTriggerInteraction.Ignore)
                           && Mathf.Abs(hitHigh.normal.y) < 0.35f && !IsExcludedWallProp(hitHigh.collider);

            int hitCount = (hasLow ? 1 : 0) + (hasMid ? 1 : 0) + (hasHigh ? 1 : 0);
            if (hitCount < 2)
                return false;

            if (hasMid && IsValidRunnableWall(hitMid))
            {
                bestHit = hitMid;
                return true;
            }
            if (hasLow && IsValidRunnableWall(hitLow))
            {
                bestHit = hitLow;
                return true;
            }
            if (hasHigh && IsValidRunnableWall(hitHigh))
            {
                bestHit = hitHigh;
                return true;
            }
            return false;
        }

        private void DetectWallRun(Vector3 wishDir)
        {
            // Check pure side + forward-angled side rays so jumping obliquely onto ANY building wall latches effortlessly!
            Vector3 rSide = transform.right;
            Vector3 rDiag = (transform.right + transform.forward * 0.80f).normalized;
            Vector3 lSide = -transform.right;
            Vector3 lDiag = (-transform.right + transform.forward * 0.80f).normalized;

            bool hitR = TryProbeWallSide(rSide, out RaycastHit rHit) || TryProbeWallSide(rDiag, out rHit);
            bool hitL = TryProbeWallSide(lSide, out RaycastHit lHit) || TryProbeWallSide(lDiag, out lHit);

            int chosenSide = 0;
            RaycastHit chosenHit = default;
            if (hitR && hitL)
            {
                chosenSide = rHit.distance <= lHit.distance ? 1 : -1;
                chosenHit = chosenSide == 1 ? rHit : lHit;
            }
            else if (hitR)
            {
                chosenSide = 1;
                chosenHit = rHit;
            }
            else if (hitL)
            {
                chosenSide = -1;
                chosenHit = lHit;
            }

            if (chosenSide != 0)
            {
                bool newlyLatched = !IsWallRunning;
                IsWallRunning = true;
                WallRunSide = chosenSide;
                wallNormal = new Vector3(chosenHit.normal.x, 0f, chosenHit.normal.z).normalized;

                Vector3 fwd = Vector3.Cross(wallNormal, Vector3.up).normalized;
                Vector3 refDir = newlyLatched ? (wishDir.sqrMagnitude > 0.05f ? wishDir : transform.forward) : wallRunDir;
                if (Vector3.Dot(fwd, refDir) < 0f) fwd = -fwd;
                wallRunDir = fwd;

                if (newlyLatched)
                {
                    wallRunDuration = 0f;
                    // Snappy Spider-Man upward/horizontal parkour arc boost on wall latch!
                    vertVel = Mathf.Clamp(Mathf.Max(vertVel, 2.5f), 2.5f, 4.8f);
                    OnWallRunStarted?.Invoke();
                }
            }
            else
            {
                IsWallRunning = false;
                WallRunSide = 0;
                wallRunDuration = 0f;
            }
        }

        private void UpdateState(bool walkHeld, bool sprintHeld)
        {
            if (IsBroomFlying) State = WitchMoveState.BroomFly;
            else if (IsBroomGliding) State = WitchMoveState.BroomGlide;
            else if (IsWallClimbing) State = WitchMoveState.WallClimb;
            else if (IsWallRunning) State = WitchMoveState.WallRun;
            else if (IsSliding) State = WitchMoveState.Slide;
            else if (IsDashing) State = WitchMoveState.Dash;
            else if (!IsGrounded) State = vertVel > 0.5f ? WitchMoveState.Jump : WitchMoveState.Fall;
            else if (horizVel.magnitude < 0.30f) State = WitchMoveState.Idle;
            else if (walkHeld) State = WitchMoveState.Walk;
            else if (sprintHeld && horizVel.magnitude > RunSpeed + 0.8f) State = WitchMoveState.Sprint;
            else State = WitchMoveState.Run;
        }

        private void ReadInputs(out Vector2 move, out bool walkHeld, out bool sprintHeld,
            out bool jumpPressed, out bool jumpHeld, out bool descendHeld,
            out bool dashPressed, out bool slidePressed, out bool galePressed, out bool broomTogglePressed)
        {
            if (UseTestOverride)
            {
                move = Vector2.ClampMagnitude(TestMoveInput, 1f);
                walkHeld = false;
                sprintHeld = TestSprint;
                jumpPressed = TestJumpQueued; TestJumpQueued = false;
                jumpHeld = TestJumpHeld;
                descendHeld = false;
                dashPressed = TestDashQueued; TestDashQueued = false;
                slidePressed = TestSlideQueued; TestSlideQueued = false;
                galePressed = TestGaleQueued; TestGaleQueued = false;
                broomTogglePressed = TestBroomToggleQueued; TestBroomToggleQueued = false;
                return;
            }

            move = Vector2.zero;
            walkHeld = false;
            sprintHeld = false;
            jumpPressed = false;
            jumpHeld = false;
            descendHeld = false;
            dashPressed = false;
            slidePressed = false;
            galePressed = false;
            broomTogglePressed = false;

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;

            if (kb != null)
            {
                move = new Vector2(
                    (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f),
                    (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
                walkHeld = kb.leftCtrlKey.isPressed;
                sprintHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                jumpPressed = kb.spaceKey.wasPressedThisFrame;
                jumpHeld = kb.spaceKey.isPressed;
                descendHeld = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
                dashPressed = kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame;
                slidePressed = kb.cKey.wasPressedThisFrame;
                galePressed = kb.qKey.wasPressedThisFrame;
                broomTogglePressed = kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
            }
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                dashPressed |= mouse.rightButton.wasPressedThisFrame;
                sprintHeld |= mouse.rightButton.isPressed;
            }
            if (pad != null)
            {
                Vector2 ls = pad.leftStick.ReadValue();
                if (ls.sqrMagnitude > move.sqrMagnitude) move = ls;
                jumpPressed |= pad.buttonSouth.wasPressedThisFrame;
                jumpHeld |= pad.buttonSouth.isPressed;
                descendHeld |= pad.leftTrigger.isPressed;
                dashPressed |= pad.rightTrigger.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
                sprintHeld |= pad.rightTrigger.isPressed || pad.buttonEast.isPressed;
                slidePressed |= pad.leftStickButton.wasPressedThisFrame;
                galePressed |= pad.buttonNorth.wasPressedThisFrame;
                broomTogglePressed |= pad.buttonWest.wasPressedThisFrame;
            }
            move = Vector2.ClampMagnitude(move, 1f);
        }
    }
}
