using UnityEngine;

namespace WitchCourier
{
    /// <summary>
    /// Attached directly to the VRoid Humanoid Animator GameObject (WitchVisualRig) so Unity invokes OnAnimatorIK!
    /// Locks BOTH of Victoria's hands cleanly onto the wooden Baroque Magic Broom handle markers
    /// (BroomGripFront & BroomGripRear) whenever she rides or glides on her broom!
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class WitchBroomHandIK : MonoBehaviour
    {
        public Transform BroomGripFront;
        public Transform BroomGripRear;
        public Transform LookTarget;

        [Range(0f, 1f)]
        public float BroomIKWeight;

        private Animator anim;

        private void Awake()
        {
            anim = GetComponent<Animator>();
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (anim == null || !anim.isHuman) return;

            float w = Mathf.Clamp01(BroomIKWeight);
            if (BroomGripFront != null)
            {
                anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, w);
                anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, w * 0.85f);
                if (w > 0.01f)
                {
                    anim.SetIKPosition(AvatarIKGoal.LeftHand, BroomGripFront.position);
                    anim.SetIKRotation(AvatarIKGoal.LeftHand, BroomGripFront.rotation);
                }
            }
            if (BroomGripRear != null)
            {
                anim.SetIKPositionWeight(AvatarIKGoal.RightHand, w);
                anim.SetIKRotationWeight(AvatarIKGoal.RightHand, w * 0.85f);
                if (w > 0.01f)
                {
                    anim.SetIKPosition(AvatarIKGoal.RightHand, BroomGripRear.position);
                    anim.SetIKRotation(AvatarIKGoal.RightHand, BroomGripRear.rotation);
                }
            }
            if (LookTarget != null && w > 0.05f)
            {
                anim.SetLookAtWeight(w * 0.45f, 0.15f, 0.65f, 0.5f, 0.5f);
                anim.SetLookAtPosition(LookTarget.position);
            }
            else
            {
                anim.SetLookAtWeight(0f);
            }
        }
    }
}
