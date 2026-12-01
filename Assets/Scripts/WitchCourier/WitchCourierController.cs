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
        WallRun,
        Slide
    }

    [RequireComponent(typeof(CharacterController))]
    public sealed class WitchCourierController : MonoBehaviour
    {
        [Header("Core Speeds (Genshin / WuWa Feel)")]
        public float WalkSpeed = 3.8f;
        public float RunSpeed = 7.4f;
        public float SprintSpeed = 11.4f;
        public float DashSpeed = 17.5f;
        public float GlideSpeed = 12.6f;
        public float SlideSpeed = 14.5f;
        public float WallRunSpeed = 11.2f;

        [Header("Jump, Gravity & Magic Broom Gliding")]
        public float JumpHeight = 2.65f;
        public float Gravity = 24.0f;
        public float GlideFallSpeed = 1.65f;
        public float AirControl = 0.72f;
        public float TurnSmoothSpeed = 14.0f;

        [Header("Stamina & Skills")]
        public float MaxStamina = 100f;
        public float SprintStaminaCost = 14f;
        public float GlideStaminaCost = 10f;
        public float DashStaminaCost = 18f;
        public float StaminaRegenRate = 28f;
        public float ArcaneGaleCooldown = 5.0f;
        public float ArcaneGaleUpSpeed = 12.8f;

        [Header("References")]
        public Transform CameraTransform;
        public Transform VisualRoot;

        // Public Read-Only Gameplay State for Animator, Camera, Audio & HUD
        public WitchMoveState State { get; private set; } = WitchMoveState.Idle;
        public float CurrentStamina { get; private set; }
        public float ArcaneGaleRemainingCooldown { get; private set; }
        public float DashRemainingCooldown { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float HorizontalSpeed => new Vector3(Velocity.x, 0f, Velocity.z).magnitude;
        public bool IsGrounded { get; private set; }
        public bool IsBroomGliding { get; private set; }
        public bool IsWallRunning { get; private set; }
        public int WallRunSide { get; private set; } // -1 left wall, +1 right wall, 0 none
        public bool IsSliding => slideTimer > 0f;
        public bool IsDashing => dashTimer > 0f;
        public float TurnInputRate { get; private set; }
        public Vector3 SafeRespawnPoint { get; set; }

        // Events for Audio & VFX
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
        public bool TestDashQueued { get; set; }
        public bool TestGaleQueued { get; set; }
        public bool TestSlideQueued { get; set; }

        private CharacterController cc;
        private Vector3 horizVel;
        private float vertVel;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float dashTimer;
        private float slideTimer;
        private float stepDistanceAccum;
        private float windUpdraftBonus;
        private float wallRunGraceTimer;
        private Vector3 wallNormal;
        private bool wasGrounded;
        private float prevYaw;
        private float defaultHeight = 1.65f;
        private float defaultCenterY = 0.825f;

        private void Awake()
        {
            cc = GetComponent<CharacterController>();
            defaultHeight = cc.height;
            defaultCenterY = cc.center.y;
            CurrentStamina = MaxStamina;
            SafeRespawnPoint = transform.position;
            prevYaw = transform.eulerAngles.y;
        }

        public void ApplyWindUpdraft(float upwardForce)
        {
            windUpdraftBonus = Mathf.Max(windUpdraftBonus, upwardForce);
        }

        public void TeleportTo(Vector3 pos, float yawDeg = 0f)
        {
            cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            horizVel = Vector3.zero;
            vertVel = 0f;
            IsBroomGliding = false;
            IsWallRunning = false;
            slideTimer = 0f;
            dashTimer = 0f;
            cc.enabled = true;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            ReadInputs(out Vector2 moveIn, out bool walkHeld, out bool sprintHeld,
                out bool jumpPressed, out bool dashPressed, out bool slidePressed, out bool galePressed);

            // Cooldowns
            if (ArcaneGaleRemainingCooldown > 0f) ArcaneGaleRemainingCooldown = Mathf.Max(0f, ArcaneGaleRemainingCooldown - dt);
            if (DashRemainingCooldown > 0f) DashRemainingCooldown = Mathf.Max(0f, DashRemainingCooldown - dt);
            if (wallRunGraceTimer > 0f) wallRunGraceTimer = Mathf.Max(0f, wallRunGraceTimer - dt);

            // Grounded check with small stability ray
            IsGrounded = cc.isGrounded || Physics.SphereCast(transform.position + Vector3.up * 0.35f, 0.28f, Vector3.down, out _, 0.20f, ~LayerMask.GetMask("Ignore Raycast"), QueryTriggerInteraction.Ignore);

            if (IsGrounded)
            {
                if (!wasGrounded)
                {
                    float impact = Mathf.Abs(vertVel);
                    if (impact > 3.5f) OnLanded?.Invoke(impact);
                    if (IsBroomGliding) StopBroomGlide();
                }
                coyoteTimer = 0.15f;
                IsWallRunning = false;
                WallRunSide = 0;
                if (vertVel < 0f) vertVel = -2.2f;
            }
            else
            {
                coyoteTimer = Mathf.Max(0f, coyoteTimer - dt);
            }

            if (jumpPressed) jumpBufferTimer = 0.15f;
            else jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);

            // Camera-relative planar basis
            Vector3 camFwd = CameraTransform != null ? CameraTransform.forward : transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude < 1e-4f) camFwd = Vector3.forward;
            camFwd.Normalize();
            Vector3 camRight = Vector3.Cross(Vector3.up, camFwd).normalized;
            Vector3 wishDir = (camFwd * moveIn.y + camRight * moveIn.x);
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            // Skill [Q]: Arcane Gale Boost (Genshin Kazuha-style vertical updraft leap!)
            if (galePressed && ArcaneGaleRemainingCooldown <= 0f)
            {
                ArcaneGaleRemainingCooldown = ArcaneGaleCooldown;
                vertVel = ArcaneGaleUpSpeed;
                IsGrounded = false;
                coyoteTimer = 0f;
                slideTimer = 0f;
                if (wishDir.sqrMagnitude > 0.05f)
                    horizVel = wishDir * SprintSpeed;
                OnArcaneGaleCast?.Invoke();
            }

            // WuWa Dash (Tap Shift while moving) or Slide (C key or Shift while moving fast + grounded)
            if (slidePressed && IsGrounded && slideTimer <= 0f && horizVel.magnitude > 4.5f)
            {
                slideTimer = 0.72f;
                Vector3 sdir = wishDir.sqrMagnitude > 0.05f ? wishDir : transform.forward;
                horizVel = sdir * SlideSpeed;
                OnSlideTriggered?.Invoke();
            }
            else if (dashPressed && DashRemainingCooldown <= 0f && CurrentStamina >= DashStaminaCost && !IsBroomGliding)
            {
                DashRemainingCooldown = 0.65f;
                dashTimer = 0.24f;
                CurrentStamina = Mathf.Max(0f, CurrentStamina - DashStaminaCost);
                Vector3 ddir = wishDir.sqrMagnitude > 0.05f ? wishDir : transform.forward;
                horizVel = ddir * DashSpeed;
                slideTimer = 0f;
                OnDashTriggered?.Invoke();
            }

            // Jump, Wall-Jump, and Mid-Air Magic Broom Gliding (Space)!
            if (jumpPressed && !IsGrounded && coyoteTimer <= 0f && !IsWallRunning)
            {
                // Toggle Magic Broom Gliding in mid-air (Genshin Wind Glider + Kiki Broom!)
                if (IsBroomGliding)
                {
                    StopBroomGlide();
                }
                else if (CurrentStamina > 6f)
                {
                    StartBroomGlide();
                }
                jumpBufferTimer = 0f;
            }
            else if (jumpBufferTimer > 0f)
            {
                if (IsWallRunning)
                {
                    // Explosive WuWa Wall-Jump diagonally away from wall!
                    IsWallRunning = false;
                    wallRunGraceTimer = 0.28f;
                    vertVel = Mathf.Sqrt(2f * Gravity * JumpHeight * 1.15f);
                    horizVel = (wallNormal * 7.5f + transform.forward * 9.5f);
                    WallRunSide = 0;
                    jumpBufferTimer = 0f;
                    OnJumped?.Invoke();
                }
                else if (coyoteTimer > 0f)
                {
                    vertVel = Mathf.Sqrt(2f * Gravity * JumpHeight);
                    coyoteTimer = 0f;
                    jumpBufferTimer = 0f;
                    slideTimer = 0f;
                    IsGrounded = false;
                    OnJumped?.Invoke();
                }
            }

            // WuWa Wall-Run Detection (auto-attach along Gothic walls & Viaduct arches when airborne!)
            if (!IsGrounded && !IsBroomGliding && wallRunGraceTimer <= 0f && horizVel.magnitude > 5.0f && vertVel > -8.5f && moveIn.y > 0.2f)
            {
                DetectWallRun();
            }
            else if (IsWallRunning && (IsGrounded || moveIn.y <= 0.1f || horizVel.magnitude < 3.5f))
            {
                IsWallRunning = false;
                WallRunSide = 0;
            }

            // Horizontal movement update
            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                horizVel = Vector3.MoveTowards(horizVel, horizVel.normalized * SprintSpeed, 14f * dt);
            }
            else if (slideTimer > 0f)
            {
                slideTimer -= dt;
                horizVel = Vector3.MoveTowards(horizVel, horizVel.normalized * RunSpeed, 9.5f * dt);
            }
            else if (IsWallRunning)
            {
                Vector3 wallFwd = Vector3.Cross(wallNormal, Vector3.up);
                if (Vector3.Dot(wallFwd, transform.forward) < 0f) wallFwd = -wallFwd;
                horizVel = Vector3.Lerp(horizVel, wallFwd * WallRunSpeed, 10f * dt);
            }
            else
            {
                bool sprinting = sprintHeld && moveIn.sqrMagnitude > 0.05f && CurrentStamina > 2f && !walkHeld;
                float targetSpd = IsBroomGliding ? GlideSpeed : (walkHeld ? WalkSpeed : (sprinting ? SprintSpeed : RunSpeed));
                Vector3 targetHoriz = wishDir * targetSpd;
                float accel = IsGrounded ? (wishDir.sqrMagnitude > 0.01f ? 32f : 26f) : (IsBroomGliding ? 10f : 14f * AirControl);
                horizVel = Vector3.MoveTowards(horizVel, targetHoriz, accel * dt);
            }

            // Vertical movement & Genshin Anemo Wind Updraft boost!
            if (IsWallRunning)
            {
                vertVel = Mathf.MoveTowards(vertVel, -0.5f, Gravity * 0.45f * dt);
            }
            else if (IsBroomGliding)
            {
                if (windUpdraftBonus > 0.1f)
                {
                    vertVel = Mathf.Lerp(vertVel, windUpdraftBonus, 6.5f * dt);
                }
                else
                {
                    vertVel = Mathf.MoveTowards(vertVel, -GlideFallSpeed, Gravity * 0.55f * dt);
                }
                CurrentStamina -= GlideStaminaCost * dt;
                if (CurrentStamina <= 0f)
                {
                    CurrentStamina = 0f;
                    StopBroomGlide();
                }
            }
            else
            {
                if (windUpdraftBonus > 0.1f)
                    vertVel = Mathf.Lerp(vertVel, windUpdraftBonus * 0.65f, 4.5f * dt);
                else
                    vertVel -= Gravity * dt;
            }
            windUpdraftBonus = 0f;

            // Stamina consumption / regeneration
            bool usingSprintStamina = IsGrounded && sprintHeld && horizVel.magnitude > RunSpeed + 0.8f && !IsDashing;
            if (usingSprintStamina)
                CurrentStamina = Mathf.Max(0f, CurrentStamina - SprintStaminaCost * dt);
            else if (IsGrounded && !IsBroomGliding && !IsDashing)
                CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + StaminaRegenRate * dt);

            // Collider height adjustment during Slide
            float targetH = IsSliding ? 0.95f : defaultHeight;
            float targetCY = IsSliding ? 0.475f : defaultCenterY;
            cc.height = Mathf.Lerp(cc.height, targetH, 16f * dt);
            cc.center = new Vector3(0f, Mathf.Lerp(cc.center.y, targetCY, 16f * dt), 0f);

            // Apply motion
            Velocity = new Vector3(horizVel.x, vertVel, horizVel.z);
            cc.Move(Velocity * dt);

            // Smooth anime facing rotation toward horizontal travel direction
            if (horizVel.sqrMagnitude > 0.12f)
            {
                Quaternion targetRot = Quaternion.LookRotation(new Vector3(horizVel.x, 0f, horizVel.z).normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, TurnSmoothSpeed * dt);
            }

            // Track turn rate for subtle broom banking
            float curYaw = transform.eulerAngles.y;
            float dyaw = Mathf.DeltaAngle(prevYaw, curYaw);
            TurnInputRate = Mathf.Lerp(TurnInputRate, Mathf.Clamp(dyaw / Mathf.Max(dt, 0.001f) / 180f, -1f, 1f), 10f * dt);
            prevYaw = curYaw;

            // Footstep cadence events on ground or wall-run
            if ((IsGrounded || IsWallRunning) && !IsSliding && horizVel.magnitude > 1.8f)
            {
                stepDistanceAccum += horizVel.magnitude * dt;
                float stride = horizVel.magnitude > RunSpeed + 1f ? 2.55f : 2.05f;
                if (stepDistanceAccum >= stride)
                {
                    stepDistanceAccum = 0f;
                    OnFootstep?.Invoke();
                }
            }
            else
            {
                stepDistanceAccum = 1.2f;
            }

            // Update high-level state enum
            UpdateState(walkHeld, sprintHeld);

            // Safe respawn if ever falling off world bounds
            if (transform.position.y < -14f)
            {
                TeleportTo(SafeRespawnPoint + Vector3.up * 0.5f, 0f);
            }

            wasGrounded = IsGrounded;
        }

        private void StartBroomGlide()
        {
            IsBroomGliding = true;
            if (vertVel < -2f) vertVel = -1.2f;
            if (horizVel.magnitude < 7.5f)
                horizVel = transform.forward * 9.5f;
            OnBroomGlideStarted?.Invoke();
        }

        private void StopBroomGlide()
        {
            if (!IsBroomGliding) return;
            IsBroomGliding = false;
            OnBroomGlideEnded?.Invoke();
        }

        private void DetectWallRun()
        {
            Vector3 origin = transform.position + Vector3.up * 0.95f;
            int mask = ~LayerMask.GetMask("Ignore Raycast");
            bool hitRight = Physics.Raycast(origin, transform.right, out RaycastHit rHit, 0.85f, mask, QueryTriggerInteraction.Ignore);
            bool hitLeft = Physics.Raycast(origin, -transform.right, out RaycastHit lHit, 0.85f, mask, QueryTriggerInteraction.Ignore);

            if (hitRight && Mathf.Abs(rHit.normal.y) < 0.25f)
            {
                if (!IsWallRunning) OnWallRunStarted?.Invoke();
                IsWallRunning = true;
                WallRunSide = 1;
                wallNormal = rHit.normal;
            }
            else if (hitLeft && Mathf.Abs(lHit.normal.y) < 0.25f)
            {
                if (!IsWallRunning) OnWallRunStarted?.Invoke();
                IsWallRunning = true;
                WallRunSide = -1;
                wallNormal = lHit.normal;
            }
            else
            {
                IsWallRunning = false;
                WallRunSide = 0;
            }
        }

        private void UpdateState(bool walkHeld, bool sprintHeld)
        {
            if (IsBroomGliding) State = WitchMoveState.BroomGlide;
            else if (IsWallRunning) State = WitchMoveState.WallRun;
            else if (IsSliding) State = WitchMoveState.Slide;
            else if (IsDashing) State = WitchMoveState.Dash;
            else if (!IsGrounded) State = vertVel > 0.5f ? WitchMoveState.Jump : WitchMoveState.Fall;
            else if (horizVel.magnitude < 0.35f) State = WitchMoveState.Idle;
            else if (walkHeld) State = WitchMoveState.Walk;
            else if (sprintHeld && horizVel.magnitude > RunSpeed + 0.8f) State = WitchMoveState.Sprint;
            else State = WitchMoveState.Run;
        }

        private void ReadInputs(out Vector2 move, out bool walkHeld, out bool sprintHeld,
            out bool jumpPressed, out bool dashPressed, out bool slidePressed, out bool galePressed)
        {
            if (UseTestOverride)
            {
                move = Vector2.ClampMagnitude(TestMoveInput, 1f);
                walkHeld = false;
                sprintHeld = TestSprint;
                jumpPressed = TestJumpQueued; TestJumpQueued = false;
                dashPressed = TestDashQueued; TestDashQueued = false;
                slidePressed = TestSlideQueued; TestSlideQueued = false;
                galePressed = TestGaleQueued; TestGaleQueued = false;
                return;
            }

            move = Vector2.zero;
            walkHeld = false;
            sprintHeld = false;
            jumpPressed = false;
            dashPressed = false;
            slidePressed = false;
            galePressed = false;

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
                dashPressed = kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame;
                slidePressed = kb.cKey.wasPressedThisFrame;
                galePressed = kb.qKey.wasPressedThisFrame;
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
                dashPressed |= pad.rightTrigger.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
                sprintHeld |= pad.rightTrigger.isPressed || pad.buttonEast.isPressed;
                slidePressed |= pad.leftStickButton.wasPressedThisFrame;
                galePressed |= pad.buttonNorth.wasPressedThisFrame;
            }
            move = Vector2.ClampMagnitude(move, 1f);
        }
    }
}
