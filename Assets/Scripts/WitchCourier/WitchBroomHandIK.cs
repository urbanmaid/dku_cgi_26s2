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
            // Pure Side-Saddle Pose: Torso turned sideways (+X), so RIGHT hand sits on the FRONT broom shaft
            // in front of her hips, and LEFT hand sits on the REAR broom shaft behind her hips!
            if (BroomGripFront != null)
            {
                anim.SetIKPositionWeight(AvatarIKGoal.RightHand, w);
                anim.SetIKRotationWeight(AvatarIKGoal.RightHand, w * 0.65f);
                if (w > 0.01f)
                {
                    anim.SetIKPosition(AvatarIKGoal.RightHand, BroomGripFront.position);
                    anim.SetIKRotation(AvatarIKGoal.RightHand, BroomGripFront.rotation);
                }
            }
            if (BroomGripRear != null)
            {
                anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, w);
                anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, w * 0.65f);
                if (w > 0.01f)
                {
                    anim.SetIKPosition(AvatarIKGoal.LeftHand, BroomGripRear.position);
                    anim.SetIKRotation(AvatarIKGoal.LeftHand, BroomGripRear.rotation);
                }
            }
            // ONLY turn her HEAD cleanly forward toward the flight path (very low bodyWeight=0.04 preserves pure side-saddle torso!)
            if (LookTarget != null && w > 0.05f)
            {
                anim.SetLookAtWeight(w * 0.78f, 0.04f, 0.94f, 0.85f, 0.40f);
                anim.SetLookAtPosition(LookTarget.position);
            }
            else
            {
                anim.SetLookAtWeight(0f);
            }
        }
    }
}
