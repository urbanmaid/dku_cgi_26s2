using UnityEngine;

namespace WitchCourier
{
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class ArcaneWindCurrent : MonoBehaviour
    {
        public float UpdraftStrength = 10.5f;

        private void OnTriggerStay(Collider other)
        {
            var witch = other.GetComponent<WitchCourierController>();
            if (witch != null)
                witch.ApplyWindUpdraft(UpdraftStrength);
        }
    }
}
