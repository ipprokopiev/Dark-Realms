using UnityEngine;
using UnityEngine.AI;

namespace DarkRealms
{
    public sealed class LocomotionPose : MonoBehaviour
    {
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Transform body, leftLeg, rightLeg, leftArm, rightArm;
        private Vector3 restPosition;
        private float stride, blend;
        private float attackStarted, attackDuration;
        private bool fallen, casting, reverseSwing;

        public void Configure(NavMeshAgent locomotion, Transform rig, Transform legL, Transform legR,
            Transform armL, Transform armR)
        {
            agent = locomotion;
            body = rig;
            leftLeg = legL;
            rightLeg = legR;
            leftArm = armL;
            rightArm = armR;
        }

        private void Awake() => restPosition = body.localPosition;

        public void PlayAttack(float duration, bool cast = false, bool reverse = false)
        {
            attackStarted = Time.time;
            attackDuration = duration;
            casting = cast;
            reverseSwing = reverse;
        }

        public void CancelAttack() => attackDuration = 0f;

        public void SetFallen(bool value)
        {
            fallen = value;
            attackDuration = 0f;
            blend = 0f;
            if (!fallen)
            {
                body.localPosition = restPosition;
                body.localRotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            if (fallen)
            {
                body.localRotation = Quaternion.RotateTowards(body.localRotation, Quaternion.Euler(0, 0, 88f), Time.deltaTime * 420f);
                body.localPosition = Vector3.MoveTowards(body.localPosition, restPosition + Vector3.up * .32f, Time.deltaTime * 2f);
                return;
            }

            float speedFraction = agent.enabled ? Mathf.Clamp01(agent.velocity.magnitude / agent.speed) : 0f;
            blend = Mathf.MoveTowards(blend, speedFraction, Time.deltaTime * 5f);
            stride += Time.deltaTime * Mathf.Lerp(4f, 13f, blend);
            float swing = Mathf.Sin(stride) * 31f * blend;
            float progress = attackDuration > 0f ? Mathf.Clamp01((Time.time - attackStarted) / attackDuration) : 1f;
            float strike = Mathf.Sin(Mathf.PI * progress);
            body.localPosition = restPosition + Vector3.up *
                Mathf.Lerp(Mathf.Sin(Time.time * 2.8f) * .022f, Mathf.Abs(Mathf.Cos(stride)) * .095f, blend);
            float direction = reverseSwing ? -1f : 1f;
            body.localRotation = Quaternion.Euler(0, casting ? 0f : direction * strike * Mathf.Lerp(-37f, 48f, progress), 0);
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-swing * .65f - (casting ? strike * 72f : 0f), 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(swing * .65f - strike * (casting ? 95f : 44f), 0f,
                casting ? -strike * 14f : direction * strike * Mathf.Lerp(62f, -69f, progress));
        }
    }
}
