using UnityEngine;

namespace WitchCourier
{
    public sealed class MovingOldTram : MonoBehaviour
    {
        public Vector3 PointA = new Vector3(0f, 0.56f, -20f);
        public Vector3 PointB = new Vector3(0f, 0.56f, 52f);
        public float Speed = 6.8f;
        public float PauseAtEnds = 2.4f;
        public bool KeepHeading;
        public AudioSource BellSource;
        public AudioClip BellClip;

        private float t = 0.35f;
        private int dir = 1;
        private float pauseTimer;

        private void Update()
        {
            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                if (pauseTimer <= 0f && BellSource != null && BellClip != null)
                    BellSource.PlayOneShot(BellClip, 0.65f);
                return;
            }

            float dist = Vector3.Distance(PointA, PointB);
            if (dist < 0.1f) return;

            t += dir * (Speed / dist) * Time.deltaTime;
            if (t >= 1f) { t = 1f; dir = -1; pauseTimer = PauseAtEnds; }
            else if (t <= 0f) { t = 0f; dir = 1; pauseTimer = PauseAtEnds; }

            transform.position = Vector3.Lerp(PointA, PointB, t);
            if (KeepHeading) return;

            Vector3 fwd = (dir > 0 ? (PointB - PointA) : (PointA - PointB)).normalized;
            if (fwd.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fwd, Vector3.up), 8f * Time.deltaTime);
        }
    }
}
