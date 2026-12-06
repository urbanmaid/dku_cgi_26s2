using System;
using UnityEngine;

namespace WitchCourier
{
    public sealed class DeliveryParcel : MonoBehaviour
    {
        public string LandmarkName = "아크로폴리스 우편물";
        public Transform VisualFloatingRoot;
        public GameObject PillarBeam;
        public ParticleSystem CollectBurst;
        [SerializeField] private bool useAsRespawnPoint = true;
        public bool Collected { get; private set; }

        public event Action<DeliveryParcel> OnCollected;

        private Vector3 baseLocalPos;

        private void Start()
        {
            if (VisualFloatingRoot != null) baseLocalPos = VisualFloatingRoot.localPosition;
        }

        private void Update()
        {
            if (Collected || VisualFloatingRoot == null) return;
            VisualFloatingRoot.localPosition = baseLocalPos + Vector3.up * (Mathf.Sin(Time.time * 2.6f) * 0.24f);
            VisualFloatingRoot.Rotate(Vector3.up, 62f * Time.deltaTime, Space.Self);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Collected) return;
            var witch = other.GetComponent<WitchCourierController>();
            if (witch == null) return;
            Collect(witch);
        }

        public void Collect(WitchCourierController witch)
        {
            if (Collected) return;
            Collected = true;
            if (witch != null && useAsRespawnPoint) witch.SafeRespawnPoint = transform.position + Vector3.up * 0.4f;
            if (VisualFloatingRoot != null) VisualFloatingRoot.gameObject.SetActive(false);
            if (PillarBeam != null) PillarBeam.SetActive(false);
            if (CollectBurst != null) CollectBurst.Play();
            OnCollected?.Invoke(this);
        }
    }
}
