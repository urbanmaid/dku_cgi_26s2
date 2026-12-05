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

        private float progress = 0.42f;
        private bool whistledThisPass;

        private void Update()
        {
            float dist = Vector3.Distance(StartPoint, EndPoint);
            if (dist < 0.1f) return;

            progress += (Speed / dist) * Time.deltaTime;
            if (progress >= 1f)
            {
                progress = 0f;
                whistledThisPass = false;
            }

            transform.position = Vector3.Lerp(StartPoint, EndPoint, progress);

            if (!whistledThisPass && progress > 0.32f && progress < 0.36f)
            {
                whistledThisPass = true;
                if (WhistleSource != null && WhistleClip != null)
                    WhistleSource.PlayOneShot(WhistleClip, 0.72f * WitchAudioSettings.ReadVolume(WitchAudioSettings.SfxKey));
            }
        }
    }
}
