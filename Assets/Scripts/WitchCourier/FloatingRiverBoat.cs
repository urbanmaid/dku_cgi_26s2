using System;
using UnityEngine;

namespace WitchCourier
{
    /// <summary>
    /// Smoothly glides vintage lantern canal boats along the Acropolis Grand River & East Canal
    /// with gentle wave bobbing and graceful pitch/roll sway.
    /// </summary>
    public sealed class FloatingRiverBoat : MonoBehaviour
    {
        public Vector3 PointA;
        public Vector3 PointB;
        public float Speed = 2.6f;
        public float BobAmplitude = 0.09f;
        public float BobFrequency = 1.6f;
        public float RollDegrees = 2.8f;

        private const float RespawnDelay = 2f;
        private float phaseOffset;
        private float respawnAt;
        private bool waitingToRespawn;
        private Vector3 basePos;
        private Quaternion heading;
        private Renderer[] hullRenderers;
        private Light[] lanterns;
        private Collider[] hullColliders;

        private void Start()
        {
            phaseOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            hullRenderers = Array.FindAll(GetComponentsInChildren<Renderer>(true), renderer => !renderer.forceRenderingOff);
            lanterns = Array.FindAll(GetComponentsInChildren<Light>(true), light => light.enabled);
            hullColliders = Array.FindAll(GetComponentsInChildren<Collider>(true), collider => collider.enabled);

            Vector3 direction = PointB - PointA;
            direction.y = 0f;
            heading = direction.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(direction, Vector3.up)
                : transform.rotation;
            basePos = PointA;
            ApplyPose();
        }

        private void Update()
        {
            if (waitingToRespawn)
            {
                if (Time.time < respawnAt) return;

                basePos = PointA;
                ApplyPose();
                SetBoatPresent(true);
                waitingToRespawn = false;
                return;
            }

            basePos = Vector3.MoveTowards(basePos, PointB, Speed * Time.deltaTime);
            ApplyPose();

            if (!basePos.Equals(PointB)) return;

            SetBoatPresent(false);
            waitingToRespawn = true;
            respawnAt = Time.time + RespawnDelay;
        }

        private void ApplyPose()
        {
            float t = Time.time * BobFrequency + phaseOffset;
            float bob = Mathf.Sin(t) * BobAmplitude;
            Quaternion sway = Quaternion.Euler(Mathf.Sin(t * 0.75f) * 1.4f, 0f, Mathf.Cos(t) * RollDegrees);
            transform.SetPositionAndRotation(basePos + Vector3.up * bob, heading * sway);
        }

        private void SetBoatPresent(bool present)
        {
            foreach (Renderer renderer in hullRenderers) renderer.forceRenderingOff = !present;
            foreach (Light lantern in lanterns) lantern.enabled = present;
            foreach (Collider collider in hullColliders) collider.enabled = present;
        }
    }
}
