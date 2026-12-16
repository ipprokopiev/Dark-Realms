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
        private float stride, blend, breathPhase;
        private Transform jaw, sash;
        private Vector3 jawRest, sashRest;
        private Quaternion jawRotation, sashRotation;
        private float hitTime = float.NegativeInfinity;

        internal void Flinch() => hitTime = Time.time;

        // Only offset the rendered pose, leaving navigation and attack timing intact.
        private float Recoil()
        {
            float t = Mathf.Clamp01((Time.time - hitTime) / .24f);
            return 6.75f * t * (1f - t) * (1f - t);
        }

        private static void Detail(Transform source, string label, Vector3 position, Vector3 scale, float tilt)
        {
            if (!source || !source.TryGetComponent<MeshFilter>(out var mesh) ||
                !source.TryGetComponent<MeshRenderer>(out var surface) || source.parent.Find(label))
                return;
            var part = new GameObject(label) { layer = source.gameObject.layer };
            part.transform.SetParent(source.parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(0, 0, tilt);
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface.sharedMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Start()
        {
            breathPhase = Mathf.Repeat(transform.position.x * .73f + transform.position.z, 6.283185f);
            if (quadrupedHead)
            {
                jaw = quadrupedHead.Find("Lower jaw");
                if (!jaw) return;
                jawRest = jaw.localPosition;
                jawRotation = jaw.localRotation;
                var brow = quadrupedHead.Find("Tapered muzzle");
                for (int side = -1; side <= 1; side += 2)
                    Detail(brow, "Brow ridge " + side, new Vector3(side * .128f, .107f, .158f),
                        new Vector3(.116f, .045f, .134f), side * 22f);
            }
            else if (playerMotor)
            {
                sash = body.Find("Field sash");
                if (sash)
                {
                    sashRest = sash.localPosition;
                    sashRotation = sash.localRotation;
                }
                var clasp = body.Find("Belt clasp");
                if (clasp)
                    for (int side = -1; side <= 1; side += 2)
                        Detail(clasp, "Brass belt stud " + side, clasp.localPosition + Vector3.right * (.117f * side),
                            clasp.localScale * .43f, 0f);
            }
        }

        private static void Pivot(Transform part, Vector3 rest, Quaternion rotation, Vector3 hinge, Quaternion delta)
        {
            part.localPosition = hinge + delta * (rest - hinge);
            part.localRotation = delta * rotation;
        }
        private float attackStarted, attackDuration;
        private float finisherWindup, dodgeStarted = float.NegativeInfinity;
        private Vector3 dodgeOffset;
        private HeroClass finisherClass;
        private bool fallen, casting, reverseSwing, finishing, unarmed;
        private EnemyMotion enemyMotion;
        private float enemyWindup;
        private PlayerMotor playerMotor;
        internal Transform VisualRig => body;

        internal enum EnemyMotion
        {
            None, Claw, Cleave, GuardBash, Thrust, Bow, Hammer, Bell, Hooks, Crosscut,
            EmberCast, Revenant, Pounce, Maul, BossSweep, BossCast, BossDrive, RoyalSweep, RoyalCast, RoyalDrive
        }

        private readonly struct AttackFrame
        {
            public readonly Vector3 Torso, Left, Right, Shift;

            public AttackFrame(Vector3 torso, Vector3 left, Vector3 right, float height, float forward)
            {
                Torso = torso;
                Left = left;
                Right = right;
                Shift = new Vector3(0f, height, forward);
            }

            public static AttackFrame Blend(AttackFrame from, AttackFrame to, float t)
            {
                var shift = Vector3.Lerp(from.Shift, to.Shift, t);
                return new AttackFrame(Vector3.Lerp(from.Torso, to.Torso, t),
                    Vector3.Lerp(from.Left, to.Left, t), Vector3.Lerp(from.Right, to.Right, t), shift.y, shift.z);
            }
        }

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

        private void Awake()
        {
            restPosition = body.localPosition;
            TryGetComponent(out playerMotor);
        }

        public void PlayAttack(float duration, bool cast = false, bool reverse = false, bool withBareHands = false)
        {
            attackStarted = Time.time;
            attackDuration = duration;
            enemyWindup = duration * .65f;
            casting = cast;
            reverseSwing = reverse;
            unarmed = withBareHands;
            finishing = false;
            enemyMotion = EnemyMotion.None;
        }

        internal void PlayEnemyAttack(EnemyMotion motion, float windup)
        {
            float recovery = motion >= EnemyMotion.BossSweep ? .38f : .26f;
            PlayAttack(windup + recovery);
            enemyMotion = motion;
            enemyWindup = windup;
        }

        private static (AttackFrame Load, AttackFrame Hit) EnemyFrames(EnemyMotion motion) => motion switch
        {
            EnemyMotion.Claw => (new(new(-12, -32, 12), new(-38, 0, -46), new(-23, 0, 62), -.06f, -.06f),
                new(new(31, 26, -8), new(-95, 0, 14), new(-76, 0, -25), -.12f, .20f)),
            EnemyMotion.Cleave => (new(new(-23, -42, 9), new(-29, 0, -20), new(-129, 0, 30), -.09f, -.08f),
                new(new(37, 31, -10), new(-52, 0, 17), new(15, 0, -43), -.17f, .16f)),
            EnemyMotion.GuardBash => (new(new(-13, 30, -19), new(-26, 0, -20), new(-43, 0, 25), -.16f, -.11f),
                new(new(29, -26, 10), new(-94, 0, 8), new(12, 0, 38), -.18f, .23f)),
            EnemyMotion.Thrust => (new(new(-7, -39, 0), new(-23, 0, -28), new(33, 0, 21), -.15f, -.10f),
                new(new(22, 14, -5), new(18, 0, -36), new(-99, 0, 9), -.15f, .26f)),
            EnemyMotion.Bow => (new(new(-5, 65, 0), new(-84, -34, -35), new(-77, 42, 67), -.04f, -.04f),
                new(new(-9, 53, -4), new(-87, -32, -31), new(-59, 48, 96), -.02f, -.07f)),
            EnemyMotion.Hammer => (new(new(-32, -11, 0), new(-140, 0, 15), new(-154, 0, -10), .06f, -.12f),
                new(new(47, 7, 0), new(3, 0, 10), new(19, 0, -11), -.23f, .12f)),
            EnemyMotion.Bell => (new(new(-18, -52, -13), new(-38, 0, -38), new(-98, 0, 51), -.11f, -.09f),
                new(new(13, 57, 14), new(-54, 0, -55), new(-67, 0, -66), -.12f, .12f)),
            EnemyMotion.Hooks => (new(new(27, 21, -19), new(-121, 0, -58), new(18, 0, 39), -.23f, -.13f),
                new(new(36, -39, 14), new(-18, 0, 33), new(-113, 0, -22), -.22f, .28f)),
            EnemyMotion.Crosscut => (new(new(-11, 59, -12), new(-99, 0, -72), new(-72, 0, -77), -.08f, -.13f),
                new(new(25, -53, 12), new(-54, 0, 70), new(-48, 0, 39), -.10f, .19f)),
            EnemyMotion.EmberCast => (new(new(13, -17, 7), new(-62, 0, 27), new(-42, 0, -14), -.11f, -.07f),
                new(new(-12, 13, -9), new(-116, 0, -38), new(-97, 0, 21), .11f, .12f)),
            EnemyMotion.Revenant => (new(new(-22, -66, 0), new(-44, 0, -52), new(-82, 0, 91), -.16f, -.12f),
                new(new(19, 73, 0), new(-49, 0, -44), new(-75, 0, -87), -.16f, .21f)),
            EnemyMotion.BossSweep => (new(new(-25, -71, -9), new(-108, 0, -61), new(-114, 0, 74), -.18f, -.13f),
                new(new(22, 82, 12), new(-60, 0, 60), new(-73, 0, -79), -.15f, .18f)),
            EnemyMotion.BossCast => (new(new(-22, 11, 0), new(-144, 0, -39), new(-141, 0, 39), .09f, -.14f),
                new(new(38, -7, 0), new(-50, 0, -41), new(-62, 0, 34), -.24f, .14f)),
            EnemyMotion.BossDrive => (new(new(-32, -25, 16), new(-54, 0, -24), new(-153, 0, 44), -.17f, -.17f),
                new(new(46, 22, -16), new(22, 0, -32), new(-11, 0, -28), -.24f, .29f)),
            EnemyMotion.RoyalSweep => (new(new(-12, 78, -13), new(-51, 0, -74), new(-73, 0, -91), .13f, -.12f),
                new(new(15, -81, 13), new(-59, 0, 73), new(-83, 0, 79), -.08f, .22f)),
            EnemyMotion.RoyalCast => (new(new(-14, 31, -13), new(-162, 0, -29), new(-55, 0, 62), .18f, -.10f),
                new(new(24, -23, 12), new(-99, 0, 19), new(-17, 0, 67), -.07f, .11f)),
            EnemyMotion.RoyalDrive => (new(new(-18, -56, 9), new(-61, 0, -51), new(28, 0, 31), .08f, -.15f),
                new(new(34, 16, -12), new(23, 0, -51), new(-102, 0, -6), -.12f, .31f)),
            _ => default
        };

        private void EnemyTiming(float elapsed, out float load, out float release, out float recovery)
        {
            float windup = Mathf.Clamp01(elapsed / Mathf.Max(.001f, enemyWindup));
            load = Mathf.SmoothStep(0f, 1f, windup / .69f);
            release = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.82f, 1f, windup));
            recovery = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(enemyWindup, attackDuration, elapsed));
        }

        public void PlayFinisher(HeroClass hero, float windup, bool withBareHands = false)
        {
            PlayAttack(windup + .24f, hero != HeroClass.Warrior, withBareHands: withBareHands);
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
            hitTime = float.NegativeInfinity;
            if (jaw) jaw.SetLocalPositionAndRotation(jawRest, jawRotation);
            if (sash) sash.SetLocalPositionAndRotation(sashRest, sashRotation);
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

            float speed = Mathf.Max(agent.velocity.magnitude, playerMotor ? playerMotor.StickSpeed : 0f);
            float speedFraction = agent.enabled && agent.speed > 0f ? Mathf.Clamp01(speed / agent.speed) : 0f;
            blend = Mathf.MoveTowards(blend, speedFraction, Time.deltaTime * 5f);
            stride += Time.deltaTime * Mathf.Lerp(4f, 13f, blend);
            float swing = Mathf.Sin(stride) * 31f * blend;
            float elapsed = Time.time - attackStarted;
            float progress = attackDuration > 0f ? Mathf.Clamp01(elapsed / attackDuration) : 1f;
            float strike = progress < 1f ? Mathf.Sin(Mathf.PI * progress) : 0f;
            if (quadrupedHead)
            {
                UpdateQuadruped(swing, elapsed, progress < 1f);
                return;
            }
            float direction = reverseSwing ? -1f : 1f;
            var torso = new Vector3(0f, casting ? 0f : direction * strike * Mathf.Lerp(-37f, 48f, progress), 0f);
            var left = new Vector3(-swing * .65f - (casting ? strike * 72f : 0f), 0f, 0f);
            var right = new Vector3(swing * .65f - strike * (casting ? 95f : 44f), 0f,
                casting ? -strike * 14f : direction * strike * Mathf.Lerp(62f, -69f, progress));
            float lift = 0f;
            float forward = 0f;
            if (playerMotor && !casting && !unarmed && progress < 1f)
            {
                torso.x += strike * Mathf.Lerp(-9f, 16f, progress);
                lift = -.045f * strike;
                forward = strike * Mathf.Lerp(-.045f, .14f, progress);
            }
            if (unarmed && progress < 1f)
            {
                float punch = strike * Mathf.SmoothStep(0f, 1f, progress * 2.5f);
                torso = new Vector3(15f * punch, direction * Mathf.Lerp(-28f, 31f, progress) * strike, 0f);
                left = new Vector3(-swing * .65f - strike * 43f - (reverseSwing ? punch * 49f : 0f), 0f, -strike * 13f);
                right = new Vector3(swing * .65f - strike * 43f - (reverseSwing ? 0f : punch * 49f), 0f, strike * 13f);
                forward = punch * .16f;
            }
            if (enemyMotion != EnemyMotion.None && progress < 1f)
            {
                EnemyTiming(elapsed, out float load, out float release, out float recovery);
                var (anticipation, impact) = EnemyFrames(enemyMotion);
                var frame = AttackFrame.Blend(default, anticipation, load);
                frame = AttackFrame.Blend(frame, impact, release);
                frame = AttackFrame.Blend(frame, default, recovery);
                torso = frame.Torso;
                left = frame.Left + Vector3.left * (swing * .65f);
                right = frame.Right + Vector3.right * (swing * .65f);
                lift = frame.Shift.y;
                forward = frame.Shift.z;
            }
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
                        right += unarmed ? new Vector3(Mathf.Lerp(34f, -46f, release), 0f, 12f) * weight :
                            new Vector3(Mathf.Lerp(-95f, 53f, release), 0f, Mathf.Lerp(25f, -48f, release)) * weight;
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
            float recoil = Recoil();
            float gait = Mathf.Sin(stride) * blend * (1f - strike) * (1f - crouch);
            torso += new Vector3(-9f * recoil, 4f * gait, -2.5f * gait);
            forward -= .065f * recoil;
            if (sash)
                Pivot(sash, sashRest, sashRotation, sashRest + Vector3.up * .136f,
                    Quaternion.Euler(-12f * blend - 9f * crouch, 0, 8f * gait + 4f * strike));
            float bob = Mathf.Lerp(Mathf.Sin(Time.time * 2.8f + breathPhase) * .022f, Mathf.Abs(Mathf.Cos(stride)) * .095f, blend);
            body.localPosition = restPosition + shift + new Vector3(0f, bob + lift - crouch * .21f, forward);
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

        private void UpdateQuadruped(float swing, float elapsed, bool attacking)
        {
            float crouch = 0f, leap = 0f;
            if (attacking)
            {
                EnemyTiming(elapsed, out float load, out float release, out float recovery);
                crouch = load * (1f - release);
                leap = release * (1f - recovery);
            }
            bool maul = enemyMotion == EnemyMotion.Maul;
            float lunge = -.16f * crouch + (maul ? .30f : .42f) * leap;
            float recoil = Recoil();
            lunge -= recoil * .085f;
            float idle = attacking ? 0f : 1f - blend;
            float breath = Mathf.Sin(Time.time * 2.4f + breathPhase);
            if (jaw)
                Pivot(jaw, jawRest, jawRotation, jawRest - Vector3.forward * .12f,
                    Quaternion.Euler(18f * crouch - 8f * leap + 3f * idle * breath, 0, 0));
            float stepBounce = Mathf.Abs(Mathf.Cos(stride)) * blend * .052f;
            float height = -.19f * crouch + (maul ? -.08f : .22f) * leap;
            body.localPosition = restPosition + new Vector3(0f, .012f * breath + stepBounce + height, lunge);
            body.localRotation = Quaternion.Euler(-14f * crouch + (maul ? 21f : 8f) * leap, 0f, swing * .11f);
            leftLeg.localRotation = Quaternion.Euler(swing - 27f * crouch + 22f * leap, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing - 27f * crouch + 22f * leap, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-swing + 26f * crouch - 52f * leap, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(swing + 26f * crouch - (maul ? 22f : 52f) * leap, 0f, 0f);
            quadrupedHead.localRotation = Quaternion.Euler(13f * crouch + 27f * leap - 12f * recoil, idle * breath * 5f + swing * .1f + (maul ? 32f * leap : 0f), 0f);
            quadrupedTail.localRotation = Quaternion.Euler(0f, Mathf.Sin(stride - .45f + breathPhase * idle) * (4f + 13f * blend), 0f);
        }
    }
}
