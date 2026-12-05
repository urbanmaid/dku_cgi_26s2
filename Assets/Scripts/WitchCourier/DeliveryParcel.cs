using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchCourier
{
    public sealed class DeliveryParcel : MonoBehaviour
    {
        public string LandmarkName = "아크로폴리스 우편물";
        public Transform VisualFloatingRoot;
        public GameObject PillarBeam;
        public ParticleSystem CollectBurst;
        public bool Collected { get; private set; }

        public event Action<DeliveryParcel> OnCollected;

        private Vector3 baseLocalPos;
        private Material outlineMaterial;

        private void Start()
        {
            if (VisualFloatingRoot == null) return;

            baseLocalPos = VisualFloatingRoot.localPosition;
            AddGoldenOutline();
        }

        private void AddGoldenOutline()
        {
            if (VisualFloatingRoot.childCount == 0) return;
            var envelope = VisualFloatingRoot.GetChild(0);
            var body = envelope.GetComponent<MeshFilter>();
            var surface = envelope.GetComponent<MeshRenderer>();
            if (body == null || body.sharedMesh == null || surface == null || surface.sharedMaterial == null) return;

            outlineMaterial = new Material(surface.sharedMaterial.shader) { name = "Parcel Gold Outline" };
            var gold = new Color(1f, 0.78f, 0.40f);
            outlineMaterial.SetColor("_BaseColor", gold);
            outlineMaterial.SetColor("_EmissionColor", gold * 0.9f);
            outlineMaterial.EnableKeyword("_EMISSION");

            var bounds = body.sharedMesh.bounds;
            Vector3 min = envelope.localPosition + Vector3.Scale(bounds.min, envelope.localScale);
            Vector3 max = envelope.localPosition + Vector3.Scale(bounds.max, envelope.localScale);
            AddOutlineFace("Gold Outline Front", min, max, max.z + 0.004f);
            AddOutlineFace("Gold Outline Back", min, max, min.z - 0.004f);
        }

        private void AddOutlineFace(string objectName, Vector3 min, Vector3 max, float z)
        {
            var edge = new GameObject(objectName).AddComponent<LineRenderer>();
            edge.transform.SetParent(VisualFloatingRoot, false);
            edge.sharedMaterial = outlineMaterial;
            edge.useWorldSpace = false;
            edge.loop = true;
            edge.widthMultiplier = 0.016f;
            edge.numCornerVertices = 3;
            edge.shadowCastingMode = ShadowCastingMode.Off;
            edge.receiveShadows = false;
            edge.positionCount = 4;
            edge.SetPositions(new[]
            {
                new Vector3(min.x, min.y, z), new Vector3(max.x, min.y, z),
                new Vector3(max.x, max.y, z), new Vector3(min.x, max.y, z)
            });
        }

        private void OnDestroy()
        {
            if (outlineMaterial != null) Destroy(outlineMaterial);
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
            if (witch != null) witch.SafeRespawnPoint = transform.position + Vector3.up * 0.4f;
            if (VisualFloatingRoot != null) VisualFloatingRoot.gameObject.SetActive(false);
            if (PillarBeam != null) PillarBeam.SetActive(false);
            if (CollectBurst != null) CollectBurst.Play();
            OnCollected?.Invoke(this);
        }
    }
}
