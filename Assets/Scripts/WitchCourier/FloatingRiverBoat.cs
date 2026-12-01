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

        private float phaseOffset;
        private bool goingToB = true;
        private Vector3 basePos;

        private void Start()
        {
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            basePos = transform.position;
        }

        private void Update()
        {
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

            if (Vector3.Distance(new Vector3(basePos.x, 0f, basePos.z), new Vector3(target.x, 0f, target.z)) < 0.8f)
                goingToB = !goingToB;
        }
    }
}
