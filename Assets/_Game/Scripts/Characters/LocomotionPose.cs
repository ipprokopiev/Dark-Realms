using UnityEngine;

namespace DarkRealms
{
    public sealed class LocomotionPose : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Transform body, leftLeg, rightLeg, leftArm, rightArm;
        private Vector3 restPosition;
        private float stride, blend;

        public void Configure(PlayerMotor player, Transform rig, Transform legL, Transform legR,
            Transform armL, Transform armR)
        {
            motor = player;
            body = rig;
            leftLeg = legL;
            rightLeg = legR;
            leftArm = armL;
            rightArm = armR;
        }

        private void Awake() => restPosition = body.localPosition;

        private void LateUpdate()
        {
            blend = Mathf.MoveTowards(blend, motor.SpeedFraction, Time.deltaTime * 5f);
            stride += Time.deltaTime * Mathf.Lerp(4f, 13f, blend);
            float swing = Mathf.Sin(stride) * 31f * blend;
            body.localPosition = restPosition + Vector3.up *
                Mathf.Lerp(Mathf.Sin(Time.time * 2.8f) * .022f, Mathf.Abs(Mathf.Cos(stride)) * .095f, blend);
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-swing * .65f, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(swing * .65f, 0f, 0f);
        }
    }
}
