using UnityEngine;

namespace WitchCourier
{
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class WitchCheckpoint : MonoBehaviour
    {
        [SerializeField, Min(1)] private int order = 1;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent<WitchCourierController>(out var witch) ||
                !witch.TryActivateCheckpoint(order, transform.position)) return;

            var quest = FindAnyObjectByType<DeliveryQuestManager>();
            if (quest != null) quest.ShowToast("체크포인트에 도착했습니다!");
        }
    }
}
