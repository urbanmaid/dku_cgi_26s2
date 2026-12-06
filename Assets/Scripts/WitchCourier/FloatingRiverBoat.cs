using System.Linq;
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
        [Min(0f)] public float RespawnDelayAtEnd;

        private float phaseOffset;
        private bool goingToB = true;
        private Vector3 basePos;
        private float respawnTimer;
        private Renderer[] boatRenderers;
        private Light[] boatLights;
        private Collider[] boatColliders;

        private void Start()
        {
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            basePos = transform.position;
            if (RespawnDelayAtEnd > 0f)
            {
                boatRenderers = GetComponentsInChildren<Renderer>(true).Where(r => !r.forceRenderingOff).ToArray();
                boatLights = GetComponentsInChildren<Light>(true).Where(l => l.enabled).ToArray();
                boatColliders = GetComponentsInChildren<Collider>(true).Where(c => c.enabled).ToArray();
            }
        }

        private void Update()
        {
            if (respawnTimer > 0f)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer > 0f) return;

                basePos = PointA;
                Vector3 heading = Vector3.ProjectOnPlane(PointB - PointA, Vector3.up);
                transform.position = PointA;
                if (heading.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(heading, Vector3.up);
                SetBoatVisible(true);
                return;
            }

            Vector3 target = goingToB ? PointB : PointA;
            Vector3 flatTarget = new Vector3(target.x, basePos.y, target.z);
            basePos = Vector3.MoveTowards(basePos, flatTarget, Speed * Time.deltaTime);

            Vector3 dir = flatTarget - basePos;
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(dir.normalized, Vector3.up);
                float t = Time.time * BobFrequency + phaseOffset;
                Quaternion sway = Quaternion.Euler(Mathf.Sin(t * 0.75f) * 1.4f, 0f, Mathf.Cos(t) * RollDegrees);
                transform.rotation = Quaternion.Slerp(transform.rotation, look * sway, 3.0f * Time.deltaTime);
            }

            float bob = Mathf.Sin(Time.time * BobFrequency + phaseOffset) * BobAmplitude;
            transform.position = new Vector3(basePos.x, target.y + bob, basePos.z);

            if (RespawnDelayAtEnd > 0f && (basePos - flatTarget).sqrMagnitude < 0.0001f)
            {
                respawnTimer = RespawnDelayAtEnd;
                SetBoatVisible(false);
            }
            else if (RespawnDelayAtEnd <= 0f && (basePos - flatTarget).sqrMagnitude < 0.64f)
                goingToB = !goingToB;
        }

        private void SetBoatVisible(bool visible)
        {
            foreach (var renderer in boatRenderers) renderer.forceRenderingOff = !visible;
            foreach (var light in boatLights) light.enabled = visible;
            foreach (var collider in boatColliders) collider.enabled = visible;
        }
    }
}
