using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WitchCourier
{
    public sealed class DeliveryQuestManager : MonoBehaviour
    {
        public WitchCourierController Player;
        public DeliveryParcel[] Parcels;
        public Transform FinalGoalBeacon;
        public float GoalRadius = 4.2f;
        public string DistrictName = "아크로폴리스";
        public string FinalGoalName = "중앙 광장 분수대";

        [SerializeField] private BoxCollider mailboxClickTarget;

        public int CollectedCount { get; private set; }
        public int TotalCount => Parcels != null ? Parcels.Length : 0;
        public bool AllParcelsCollected => TotalCount > 0 && CollectedCount >= TotalCount;
        public bool RequiresMailboxClick => mailboxClickTarget != null;
        public bool IsAtDeliveryGoal => FinalGoalBeacon != null && Player != null &&
            (Player.transform.position - FinalGoalBeacon.position).sqrMagnitude <= GoalRadius * GoalRadius;
        public bool MissionCompleted { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public string LatestToast { get; private set; }
        public float ToastTimer { get; private set; } = 5.5f;

        public event Action<DeliveryParcel, int, int> OnParcelPickedUp;
        public event Action<float> OnMissionComplete;

        private void Start()
        {
            ShowToast($"{DistrictName} 야간 특급 배달 시작! 빛나는 황금 우편물을 수거하세요.", 5.5f);
            if (Parcels == null) return;
            foreach (var p in Parcels)
            {
                if (p != null) p.OnCollected += HandleParcelCollected;
            }
            if (FinalGoalBeacon != null) FinalGoalBeacon.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!MissionCompleted)
                ElapsedSeconds += Time.deltaTime;

            if (ToastTimer > 0f)
                ToastTimer = Mathf.Max(0f, ToastTimer - Time.deltaTime);

            if (MissionCompleted || !AllParcelsCollected) return;
            if (FinalGoalBeacon != null && !IsAtDeliveryGoal) return;
            if (RequiresMailboxClick && !WasMailboxClicked()) return;

            MissionCompleted = true;
            ShowToast(FinalGoalBeacon == null
                ? $"모든 우편물({CollectedCount}/{TotalCount}) 수거 완료!"
                : $"특급 배달 임무 완수! 클리어 타임: {ElapsedSeconds:F1}초", 8f);
            OnMissionComplete?.Invoke(ElapsedSeconds);
        }

        private bool WasMailboxClicked()
        {
            var mouse = Mouse.current;
            if (!IsAtDeliveryGoal || Time.timeScale <= 0f || mouse?.leftButton.wasPressedThisFrame != true) return false;

            var camera = Camera.main;
            if (camera == null) return false;

            Ray ray = Cursor.lockState == CursorLockMode.Locked
                ? camera.ViewportPointToRay(new Vector3(0.5f, 0.5f))
                : camera.ScreenPointToRay(mouse.position.ReadValue());
            if (!mailboxClickTarget.Raycast(ray, out RaycastHit target, camera.farClipPlane)) return false;

            return !Physics.Raycast(ray, target.distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public DeliveryParcel GetNearestUncollectedParcel(Vector3 fromPos, out float distance)
        {
            distance = 0f;
            if (Parcels == null) return null;
            DeliveryParcel best = null;
            float bestSq = float.MaxValue;
            foreach (var p in Parcels)
            {
                if (p == null || p.Collected) continue;
                float sq = (p.transform.position - fromPos).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = p; }
            }
            if (best != null) distance = Mathf.Sqrt(bestSq);
            return best;
        }

        public void ShowToast(string msg, float duration = 4.0f)
        {
            LatestToast = msg;
            ToastTimer = duration;
        }

        private void HandleParcelCollected(DeliveryParcel parcel)
        {
            CollectedCount++;
            if (AllParcelsCollected && FinalGoalBeacon != null)
            {
                FinalGoalBeacon.gameObject.SetActive(true);
                ShowToast($"모든 우편물({CollectedCount}/{TotalCount}) 수거 완료! {FinalGoalName} 배달 지점으로 이동하세요!", 6f);
            }
            else
            {
                ShowToast($"우편물 수거 [{CollectedCount}/{TotalCount}] — {parcel.LandmarkName}", 3.8f);
            }
            OnParcelPickedUp?.Invoke(parcel, CollectedCount, TotalCount);
        }
    }
}
