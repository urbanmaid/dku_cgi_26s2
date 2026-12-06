using UnityEngine;
using UnityEngine.InputSystem;

namespace WitchCourier
{
    /// <summary>
    /// Silky Genshin Impact / Wuthering Waves 3rd-person orbit action camera with
    /// COMPLETELY UNRESTRICTED 360-degree horizontal AND 360-degree vertical orbit (zero hard pitch/yaw walls!),
    /// scroll zoom, Dynamic FOV punch on Dash/Sprint/Broom Flight, soft wall-run roll,
    /// 2-stage landing spring, and damped SphereCast obstacle avoidance.
    /// </summary>
    public sealed class WitchThirdPersonCamera : MonoBehaviour
    {
        public WitchCourierController Target;
        public Vector3 PivotOffset = new Vector3(0f, 1.42f, 0f);
        public float Distance = 4.3f;
        public float MinDistance = 2.4f;
        public float MaxDistance = 9.0f;
        public float MouseSensitivity = 0.14f;

        [Header("Dynamic Genshin/WuWa Feel")]
        public float BaseFov = 58f;
        public float SprintFov = 65f;
        public float GlideFov = 70f;
        public float WallRunRollDeg = 5.0f;

        private Camera cam;
        private WitchPauseMenu pauseMenu;
        private float yaw;
        private float pitch = 13f;
        private float currentRoll;
        private float targetLandingDip;
        private float currentLandingDip;
        private float landingDipVel;
        private float smoothDist;
        private Vector3 smoothPivot;
        private bool initialized;
        private int solidMask;

        public float CurrentYaw => yaw;
        public float CurrentPitch => pitch;

        public void SetLook(float newYaw, float newPitch, float newDist = -1f)
        {
            yaw = newYaw;
            pitch = newPitch;
            if (newDist > 0f) Distance = Mathf.Clamp(newDist, MinDistance, MaxDistance);
            SnapImmediate();
        }

        public void AddLookDelta(float dYaw, float dPitch)
        {
            yaw = Mathf.Repeat(yaw + dYaw, 360f);
            pitch = Mathf.Repeat(pitch + dPitch + 180f, 360f) - 180f;
        }

        public void SnapImmediate()
        {
            if (Target == null) return;
            smoothPivot = Target.transform.position + PivotOffset;
            smoothDist = Distance;
            initialized = true;
            ApplyCameraTransform(1f, immediate: true);
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            pauseMenu = FindAnyObjectByType<WitchPauseMenu>();
            solidMask = ~LayerMask.GetMask("Ignore Raycast");
        }

        private void OnEnable()
        {
            if (Target != null)
            {
                Target.OnLanded += HandleLanded;
                yaw = Target.transform.eulerAngles.y;
                SnapImmediate();
            }
        }

        private void OnDisable()
        {
            if (Target != null) Target.OnLanded -= HandleLanded;
        }

        private void HandleLanded(float impactSpeed)
        {
            targetLandingDip = Mathf.Clamp((impactSpeed - 4f) * 0.022f, 0.02f, 0.15f);
        }

        private void LateUpdate()
        {
            if (Target == null || Time.timeScale <= 0f || (pauseMenu != null && pauseMenu.IsPaused)) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!initialized) SnapImmediate();

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (!Target.UseTestOverride && kb != null &&
                (kb.tabKey.wasPressedThisFrame || (pauseMenu == null && kb.escapeKey.wasPressedThisFrame)))
            {
                bool unlocking = Cursor.lockState == CursorLockMode.Locked;
                Cursor.lockState = unlocking ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = unlocking;
            }
            if (!Target.UseTestOverride && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // Unrestricted 360 horizontal & 360 vertical free orbit!
            if (!Target.UseTestOverride && mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                AddLookDelta(delta.x * MouseSensitivity, -delta.y * MouseSensitivity);
            }
            if (!Target.UseTestOverride && mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    Distance = Mathf.Clamp(Distance - scroll * 0.004f, MinDistance, MaxDistance);
            }

            targetLandingDip = Mathf.MoveTowards(targetLandingDip, 0f, dt * 1.2f);
            currentLandingDip = Mathf.SmoothDamp(currentLandingDip, targetLandingDip, ref landingDipVel, 0.08f, Mathf.Infinity, dt);

            Vector3 desiredPivot = Target.transform.position + PivotOffset + Vector3.down * currentLandingDip;
            float followT = 1f - Mathf.Exp(-22f * dt);
            smoothPivot = Vector3.Lerp(smoothPivot, desiredPivot, followT);

            if (cam != null)
            {
                float targetFov = Target.IsDashing
                    ? GlideFov + 3.5f
                    : (Target.IsOnBroom
                        ? GlideFov
                        : Mathf.Lerp(BaseFov, SprintFov, Mathf.InverseLerp(5.5f, 11.2f, Target.HorizontalSpeed)));
                float fovRate = Target.IsDashing ? 12.5f : 6.5f;
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-fovRate * dt));
            }
            float targetRoll = Target.IsWallRunning ? Target.WallRunSide * WallRunRollDeg : 0f;
            currentRoll = Mathf.Lerp(currentRoll, targetRoll, 1f - Mathf.Exp(-8f * dt));

            ApplyCameraTransform(dt, immediate: false);
        }

        private void ApplyCameraTransform(float dt, bool immediate)
        {
            // Quaternion angle-axis composition avoids Euler gimbal lock across full 360 vertical pitch!
            Quaternion orbit = Quaternion.AngleAxis(yaw, Vector3.up)
                             * Quaternion.AngleAxis(pitch, Vector3.right)
                             * Quaternion.AngleAxis(currentRoll, Vector3.forward);
            Vector3 dir = orbit * Vector3.back;
            float desiredDist = Distance + (Target.IsOnBroom ? 0.75f : 0f);

            if (Physics.SphereCast(smoothPivot, 0.24f, dir, out RaycastHit hit, desiredDist, solidMask, QueryTriggerInteraction.Ignore))
            {
                desiredDist = Mathf.Clamp(hit.distance - 0.14f, 1.25f, desiredDist);
            }

            if (immediate || desiredDist < smoothDist)
                smoothDist = immediate ? desiredDist : Mathf.Lerp(smoothDist, desiredDist, 1f - Mathf.Exp(-24f * dt));
            else
                smoothDist = Mathf.Lerp(smoothDist, desiredDist, 1f - Mathf.Exp(-8f * dt));

            transform.position = smoothPivot + dir * smoothDist;
            transform.rotation = orbit;
        }
    }
}
