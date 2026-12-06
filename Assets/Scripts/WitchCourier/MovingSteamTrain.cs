using UnityEngine;

namespace WitchCourier
{
    public sealed class MovingSteamTrain : MonoBehaviour
    {
        public Vector3 StartPoint = new Vector3(-64f, 8.95f, 32f);
        public Vector3 EndPoint = new Vector3(78f, 8.95f, 32f);
        public float Speed = 12.5f;
        public AudioSource WhistleSource;
        public AudioClip WhistleClip;

        [SerializeField, Range(0f, 1f)] private float initialProgress = 0.42f;

        private double startedAt;
        private float previousProgress;
        private bool whistledThisPass;

        private void Awake()
        {
            startedAt = Time.timeAsDouble;
            previousProgress = Mathf.Repeat(initialProgress, 1f);
            transform.position = Vector3.Lerp(StartPoint, EndPoint, previousProgress);
        }

        private void Update()
        {
            float dist = Vector3.Distance(StartPoint, EndPoint);
            if (dist < 0.1f) return;

            double passes = initialProgress + (Time.timeAsDouble - startedAt) * (Speed / dist);
            float progress = (float)(passes - System.Math.Floor(passes));
            if (progress < previousProgress) whistledThisPass = false;
            previousProgress = progress;

            transform.position = Vector3.Lerp(StartPoint, EndPoint, progress);

            if (!whistledThisPass && progress > 0.32f && progress < 0.36f)
            {
                whistledThisPass = true;
                if (WhistleSource != null && WhistleClip != null)
                    WhistleSource.PlayOneShot(WhistleClip, 0.72f);
            }
        }
    }
}
