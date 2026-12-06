using UnityEngine;

namespace WitchCourier
{
    public sealed class RespawnHazard : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other) => MarkPlayerContact(other);

        private void OnTriggerStay(Collider other) => MarkPlayerContact(other);

        private static void MarkPlayerContact(Collider other)
        {
            if (other.TryGetComponent<WitchCourierController>(out var player))
                player.RequestHazardRespawn();
        }
    }
}
