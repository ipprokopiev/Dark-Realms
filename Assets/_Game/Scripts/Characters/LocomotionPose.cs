using UnityEngine;
using UnityEngine.AI;

namespace DarkRealms
{
    public sealed class LocomotionPose : MonoBehaviour
    {
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Transform body, leftLeg, rightLeg, leftArm, rightArm;
        [SerializeField] private Transform quadrupedHead, quadrupedTail;
        private Vector3 restPosition;
        private float stride, blend;
        private float attackStarted, attackDuration;
        private float finisherWindup, dodgeStarted = float.NegativeInfinity;
        private Vector3 dodgeOffset;
        private HeroClass finisherClass;
        private bool fallen, casting, reverseSwing, finishing;
        internal Transform VisualRig => body;

        internal bool IsLimbPivot(Transform part) =>
            part == leftLeg || part == rightLeg || part == leftArm || part == rightArm;

        public void Configure(NavMeshAgent locomotion, Transform rig, Transform legL, Transform legR,
            Transform armL, Transform armR)
        {
            agent = locomotion;
            body = rig;
            leftLeg = legL;
            rightLeg = legR;
            leftArm = armL;
            rightArm = armR;
            quadrupedHead = quadrupedTail = null;
        }

        public void ConfigureQuadruped(NavMeshAgent locomotion, Transform rig, Transform rearL, Transform rearR,
            Transform frontL, Transform frontR, Transform head, Transform tail)
        {
            Configure(locomotion, rig, rearL, rearR, frontL, frontR);
            quadrupedHead = head;
            quadrupedTail = tail;
        }

        private void Awake() => restPosition = body.localPosition;

        public void PlayAttack(float duration, bool cast = false, bool reverse = false)
        {
            attackStarted = Time.time;
            attackDuration = duration;
            casting = cast;
            reverseSwing = reverse;
            finishing = false;
        }

        public void PlayFinisher(HeroClass hero, float windup)
        {
            PlayAttack(windup + .24f, hero != HeroClass.Warrior);
            finisherClass = hero;
            finisherWindup = windup;
            finishing = true;
        }

        public void PlayDodge(Vector3 from)
        {
            CancelAttack();
            dodgeStarted = Time.time;
            dodgeOffset = from - transform.position;
        }

        public void CancelAttack() => attackDuration = 0f;

        public void SetFallen(bool value)
        {
            fallen = value;
            attackDuration = 0f;
            dodgeStarted = float.NegativeInfinity;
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
            float elapsed = Time.time - attackStarted;
            float progress = attackDuration > 0f ? Mathf.Clamp01(elapsed / attackDuration) : 1f;
            float strike = Mathf.Sin(Mathf.PI * progress);
            if (quadrupedHead)
            {
                UpdateQuadruped(swing, strike, progress);
                return;
            }
            float direction = reverseSwing ? -1f : 1f;
            var torso = new Vector3(0f, casting ? 0f : direction * strike * Mathf.Lerp(-37f, 48f, progress), 0f);
            var left = new Vector3(-swing * .65f - (casting ? strike * 72f : 0f), 0f, 0f);
            var right = new Vector3(swing * .65f - strike * (casting ? 95f : 44f), 0f,
                casting ? -strike * 14f : direction * strike * Mathf.Lerp(62f, -69f, progress));
            float lift = 0f;
            if (finishing && progress < 1f)
            {
                float load = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / finisherWindup));
                float follow = Mathf.Clamp01((elapsed - finisherWindup) / .24f);
                float release = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(follow * 5f));
                float weight = load * (1f - follow);
                switch (finisherClass)
                {
                    case HeroClass.Warrior:
                        torso += new Vector3(Mathf.Lerp(-19f, 35f, release), Mathf.Lerp(-30f, 38f, release), 0f) * weight;
                        right += new Vector3(Mathf.Lerp(-95f, 53f, release), 0f, Mathf.Lerp(25f, -48f, release)) * weight;
                        lift = -.16f * weight;
                        break;
                    case HeroClass.Sorcerer:
                        left += new Vector3(-34f, 0f, Mathf.Lerp(-15f, -74f, release)) * weight;
                        right += new Vector3(-26f, 0f, Mathf.Lerp(15f, 74f, release)) * weight;
                        lift = .21f * weight;
                        break;
                    case HeroClass.Necromancer:
                        torso += new Vector3(Mathf.Lerp(28f, -14f, release), -24f, 9f) * weight;
                        left += new Vector3(Mathf.Lerp(-46f, 46f, release), 0f, -30f) * weight;
                        right += new Vector3(Mathf.Lerp(15f, 72f, release), 0f, 12f) * weight;
                        lift = -.19f * weight;
                        break;
                }
            }

            float dodge = Mathf.Clamp01((Time.time - dodgeStarted) / .18f);
            float crouch = Mathf.Sin(Mathf.PI * dodge);
            var shift = body.parent.InverseTransformVector(dodgeOffset) * (1f - Mathf.SmoothStep(0f, 1f, dodge));
            float bob = Mathf.Lerp(Mathf.Sin(Time.time * 2.8f) * .022f, Mathf.Abs(Mathf.Cos(stride)) * .095f, blend);
            body.localPosition = restPosition + shift + Vector3.up * (bob + lift - crouch * .21f);
            torso.x += crouch * 44f;
            left.x -= crouch * 26f;
            right.x += crouch * 25f;
            float response = 1f - Mathf.Exp(-24f * Time.deltaTime);
            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(torso), response);
            leftLeg.localRotation = Quaternion.Euler(swing + crouch * 34f, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing - crouch * 42f, 0f, 0f);
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(left), response);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(right), response);
        }

        private void UpdateQuadruped(float swing, float strike, float progress)
        {
            float lunge = strike * Mathf.Lerp(-.09f, .22f, progress);
            float stepBounce = Mathf.Abs(Mathf.Cos(stride)) * blend * .052f;
            body.localPosition = restPosition + new Vector3(0f, .012f * Mathf.Sin(Time.time * 2.4f) + stepBounce, lunge);
            body.localRotation = Quaternion.Euler(strike * Mathf.Lerp(-12f, 19f, progress), 0f, swing * .11f);
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-swing - strike * 17f, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(swing - strike * 17f, 0f, 0f);
            quadrupedHead.localRotation = Quaternion.Euler(strike * Mathf.Lerp(-17f, 28f, progress), swing * .1f, 0f);
            quadrupedTail.localRotation = Quaternion.Euler(0f, Mathf.Sin(stride) * (4f + 13f * blend), 0f);
        }
    }
}
