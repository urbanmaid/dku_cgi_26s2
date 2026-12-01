using UnityEngine;
using UnityEngine.InputSystem;

namespace WitchCourier
{
    /// <summary>
    /// Silky Genshin Impact / Wuthering Waves 3rd-person orbit action camera:
    /// smooth spring pivot, mouse orbit + scroll zoom, Dynamic FOV on Sprint/Glide/Dash,
    /// soft wall-run roll, 2-stage smooth landing spring, and SphereCast wall-collision avoidance.
    /// </summary>
    public sealed class WitchThirdPersonCamera : MonoBehaviour
    {
        public WitchCourierController Target;
        public Vector3 PivotOffset = new Vector3(0f, 1.48f, 0f);
        public float Distance = 4.6f;
        public float MinDistance = 2.8f;
        public float MaxDistance = 8.2f;
        public float MouseSensitivity = 0.14f;
        public float MinPitch = -22f;
        public float MaxPitch = 68f;

        [Header("Dynamic Genshin/WuWa Feel")]
        public float BaseFov = 60f;
        public float SprintFov = 67f;
        public float GlideFov = 73f;
        public float WallRunRollDeg = 5.5f;

        private Camera cam;
        private float yaw;
        private float pitch = 14f;
        private float currentRoll;
        private float targetLandingDip;
        private float currentLandingDip;
        private float landingDipVel;
        private Vector3 smoothPivot;
        private bool initialized;

        public void SetLook(float newYaw, float newPitch, float newDist = -1f)
        {
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, MinPitch, MaxPitch);
            if (newDist > 0f) Distance = Mathf.Clamp(newDist, MinDistance, MaxDistance);
            SnapImmediate();
        }

        public void SnapImmediate()
        {
            if (Target == null) return;
            smoothPivot = Target.transform.position + PivotOffset;
            initialized = true;
            ApplyCameraTransform(1f);
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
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
            targetLandingDip = Mathf.Clamp((impactSpeed - 4f) * 0.025f, 0.03f, 0.18f);
        }

        private void LateUpdate()
        {
            if (Target == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!initialized) SnapImmediate();

            // Cursor lock/unlock like Genshin (click to lock, Tab or Esc to free cursor)
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (!Target.UseTestOverride && kb != null && (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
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

            // Orbit input
            if (!Target.UseTestOverride && mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * MouseSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * MouseSensitivity, MinPitch, MaxPitch);
            }
            if (!Target.UseTestOverride && mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    Distance = Mathf.Clamp(Distance - scroll * 0.004f, MinDistance, MaxDistance);
            }

            // Two-stage smooth landing spring (zero 1-frame snap!)
            targetLandingDip = Mathf.MoveTowards(targetLandingDip, 0f, dt * 1.15f);
            currentLandingDip = Mathf.SmoothDamp(currentLandingDip, targetLandingDip, ref landingDipVel, 0.08f, Mathf.Infinity, dt);

            // Smooth pivot follow
            Vector3 desiredPivot = Target.transform.position + PivotOffset + Vector3.down * currentLandingDip;
            smoothPivot = Vector3.Lerp(smoothPivot, desiredPivot, 1f - Mathf.Exp(-18f * dt));

            // Dynamic FOV & subtle wall-run roll
            if (cam != null)
            {
                float targetFov = Target.IsBroomGliding || Target.IsDashing
                    ? GlideFov
                    : Mathf.Lerp(BaseFov, SprintFov, Mathf.InverseLerp(6f, 11.4f, Target.HorizontalSpeed));
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-6.5f * dt));
            }
            float targetRoll = Target.IsWallRunning ? Target.WallRunSide * WallRunRollDeg : 0f;
            currentRoll = Mathf.Lerp(currentRoll, targetRoll, 1f - Mathf.Exp(-8f * dt));

            ApplyCameraTransform(dt);
        }

        private void ApplyCameraTransform(float dt)
        {
            Quaternion orbit = Quaternion.Euler(pitch, yaw, currentRoll);
            Vector3 dir = orbit * Vector3.back;
            float dist = Distance + (Target.IsBroomGliding ? 0.85f : 0f);

            int mask = ~LayerMask.GetMask("Ignore Raycast");
            if (Physics.SphereCast(smoothPivot, 0.28f, dir, out RaycastHit hit, dist, mask, QueryTriggerInteraction.Ignore))
            {
                dist = Mathf.Clamp(hit.distance - 0.12f, 1.1f, dist);
            }

            transform.position = smoothPivot + dir * dist;
            transform.rotation = orbit;
        }
    }
}
