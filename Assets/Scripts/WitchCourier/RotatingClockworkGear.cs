using UnityEngine;

namespace WitchCourier
{
    public sealed class RotatingClockworkGear : MonoBehaviour
    {
        public Vector3 LocalAxis = Vector3.forward;
        public float DegreesPerSecond = 26f;

        private void Update()
        {
            transform.Rotate(LocalAxis, DegreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
