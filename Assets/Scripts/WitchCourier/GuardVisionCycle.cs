using System;
using UnityEngine;

namespace WitchCourier
{
    [DefaultExecutionOrder(-100)]
    public sealed class GuardVisionCycle : MonoBehaviour
    {
        private const float ActiveSeconds = 10f;
        private const float InactiveSeconds = 4f;
        private const float WarningStartSeconds = 8f;
        private const int WarningFlashes = 3;

        [SerializeField] private MeshCollider[] visionVolumes = Array.Empty<MeshCollider>();

        private Renderer[] visionRenderers;
        private double startedAt;

        private void Awake()
        {
            visionRenderers = new Renderer[visionVolumes.Length];
            for (int i = 0; i < visionVolumes.Length; i++)
                if (visionVolumes[i] != null)
                    visionRenderers[i] = visionVolumes[i].GetComponent<Renderer>();

            startedAt = Time.timeAsDouble;
            ApplyVisionState(true, true);
        }

        private void Update()
        {
            double phase = (Time.timeAsDouble - startedAt) % (ActiveSeconds + InactiveSeconds);
            bool active = phase < ActiveSeconds;
            bool visible = active;
            if (active && phase >= WarningStartSeconds)
            {
                double halfFlashDuration = (ActiveSeconds - WarningStartSeconds) / (2.0 * WarningFlashes);
                int halfFlash = (int)((phase - WarningStartSeconds) / halfFlashDuration);
                visible = halfFlash % 2 == 1;
            }

            ApplyVisionState(active, visible);
        }

        private void ApplyVisionState(bool active, bool visible)
        {
            for (int i = 0; i < visionVolumes.Length; i++)
            {
                if (visionVolumes[i] != null && visionVolumes[i].enabled != active)
                    visionVolumes[i].enabled = active;
                if (visionRenderers[i] != null && visionRenderers[i].enabled != visible)
                    visionRenderers[i].enabled = visible;
            }
        }
    }
}
