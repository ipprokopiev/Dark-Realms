using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static CombatEncounter CreateCombat(PlayerMotor player, Transform parent)
        {
            var slash = CreateAttack("Ironborn Slash", 26, 2.05f, 0, 0, .20f, .29f);
            var burst = CreateAttack("Veil Burst", 39, 9.5f, 2.7f, 20, .22f, .72f);
            var raking = CreateAttack("Grave Slash", 13, 1.65f, 0, 0, .56f, .83f);
            var cleave = CreateAttack("Rust Cleave", 22, 2.1f, 0, 0, .86f, 1.12f);
            var ironborn = CreateProfile("Ironborn Combat", 120, 60, 6, 2, 0, 0, 5.2f, slash, burst);
            var skeleton = CreateProfile("Restless Dead", 58, 0, 0, 0, 6.7f, 14f, 3.25f, raking);
            var knight = CreateProfile("Fallen Watchman", 93, 0, 0, 0, 7.1f, 15f, 2.9f, cleave);

            var group = Group("Watchstone Encounter", parent, Vector3.zero);
            var encounter = group.gameObject.AddComponent<CombatEncounter>();
            var effects = Group("Combat Feedback", group, Vector3.zero);
            effects.gameObject.AddComponent<AudioSource>().playOnAwake = false;
            var feedback = effects.gameObject.AddComponent<CombatFeedback>();
            feedback.Configure(MaterialAt("Steel Flash", "#fff2ca", "#fff2ca"),
                MaterialAt("Blood Warning", "#ed7358", "#ed7358"),
                MaterialAt("Veil Burst", "#89e7fa", "#89e7fa"),
                MaterialAt("Impact Flash", "#fac19b", "#fac19b"));

            var hero = player.gameObject.AddComponent<CombatVitals>();
            hero.Configure(ironborn);
            player.gameObject.AddComponent<HeroStats>();
            player.gameObject.AddComponent<PlayerCombat>().Configure(feedback, encounter, CombatObstacles);
            encounter.Configure(new[]
            {
                CreateEnemy("Restless Dead", group, new Vector3(-4.4f, .04f, 8.8f), skeleton, hero, feedback, false),
                CreateEnemy("Restless Dead", group, new Vector3(4.5f, .04f, 12.15f), skeleton, hero, feedback, false),
                CreateEnemy("Fallen Watchman", group, new Vector3(.9f, .04f, 16.4f), knight, hero, feedback, true)
            });
            return encounter;
        }

        private static RavenwatchEnemy CreateEnemy(string label, Transform parent, Vector3 position,
            CombatProfile profile, CombatVitals hero, CombatFeedback feedback, bool armored)
        {
            var root = Group(label, parent, position);
            root.gameObject.layer = EnemyLayer;
            root.localRotation = Quaternion.Euler(0, 180f, 0);
            var hitbox = root.gameObject.AddComponent<CapsuleCollider>();
            hitbox.center = Vector3.up;
            hitbox.height = 2.05f;
            hitbox.radius = armored ? .52f : .45f;
            var agent = root.gameObject.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.radius = .41f;
            agent.height = 1.9f;
            agent.acceleration = 22f;
            agent.angularSpeed = 640f;
            agent.stoppingDistance = profile.Primary.Range * .78f;

            var bones = MaterialAt("Old Bone", "#9d9277");
            var rust = MaterialAt("Grave Iron", "#55484a");
            var rag = MaterialAt("Burial Cloth", "#453743");
            var bronze = MaterialAt("Watchman Rust", "#926044");
            var gaze = MaterialAt("Hollow Gaze", "#ed8958", "#ed8958");
            var rig = Group("Enemy Pose", root, Vector3.zero);
            if (armored)
                rig.localScale = Vector3.one * 1.1f;
            Part("Spine", rig, new Vector3(0, 1.08f, -.06f), new Vector3(.14f, .66f, .17f), bones);
            Part("Pelvis", rig, new Vector3(0, .81f, -.04f), new Vector3(.48f, .27f, .32f), rag, PrimitiveType.Sphere);
            for (int rib = 0; rib < 4; rib++)
                Part("Rib", rig, new Vector3(0, 1.05f + .11f * rib, .03f),
                    new Vector3(.48f + .035f * rib, .055f, .35f), bones, PrimitiveType.Sphere);
            Part("Skull", rig, new Vector3(0, 1.63f, .02f), new Vector3(.36f, .38f, .34f), bones, PrimitiveType.Sphere);
            Part("Jaw", rig, new Vector3(0, 1.49f, .11f), new Vector3(.25f, .13f, .21f), bones);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Eye socket", rig, new Vector3(.086f * side, 1.65f, .155f),
                    new Vector3(.11f, .073f, .055f), rust, PrimitiveType.Sphere);
                Part("Hollow eye", rig, new Vector3(.086f * side, 1.65f, .182f),
                    new Vector3(.055f, .039f, .024f), gaze, PrimitiveType.Sphere);
            }
            if (armored)
            {
                Part("Watchman cuirass", rig, new Vector3(0, 1.21f, .09f), new Vector3(.65f, .51f, .35f), rust);
                Part("Watchman helm", rig, new Vector3(0, 1.78f, .005f), new Vector3(.47f, .26f, .39f), rust, PrimitiveType.Sphere);
                Part("Helm crest", rig, new Vector3(0, 1.9f, -.032f), new Vector3(.06f, .12f, .35f), bronze);
            }

            var leftLeg = Leg(-.16f);
            var rightLeg = Leg(.16f);
            var leftArm = Arm(-.31f);
            var rightArm = Arm(.31f);
            var weapon = Group("Rusty blade", rightArm, new Vector3(.035f, -.45f, .17f));
            weapon.localRotation = Quaternion.Euler(-14, 0, -21);
            Part("Blade", weapon, Vector3.down * .3f, new Vector3(armored ? .18f : .105f, .68f, .065f), bronze);
            Part("Guard", weapon, Vector3.down * .04f, new Vector3(.28f, .062f, .09f), rust);
            if (armored)
                Part("Watchman's shield", leftArm, new Vector3(-.14f, -.26f, .18f), new Vector3(.45f, .61f, .15f), rust, PrimitiveType.Sphere);

            root.gameObject.AddComponent<LocomotionPose>().Configure(agent, rig, leftLeg, rightLeg, leftArm, rightArm);
            if (UsesSkeletonAnatomy(label))
            {
                ApplySkeletonAnatomy(rig);
                DressArmoredSkeleton(label, rig);
            }
            root.gameObject.AddComponent<CombatVitals>().Configure(profile);
            var enemy = root.gameObject.AddComponent<RavenwatchEnemy>();
            enemy.Configure(hero, feedback, hitbox, CombatObstacles);
            return enemy;

            Transform Leg(float x)
            {
                var leg = Group("Leg pivot", rig, new Vector3(x, .8f, 0));
                Part("Femur", leg, new Vector3(0, -.2f, 0), new Vector3(.12f, .46f, .13f), bones);
                Part("Shin", leg, new Vector3(0, -.57f, .035f), new Vector3(.13f, .42f, .13f), armored ? rust : bones);
                Part("Foot", leg, new Vector3(0, -.75f, .08f), new Vector3(.17f, .1f, .3f), rag);
                return leg;
            }

            Transform Arm(float x)
            {
                var arm = Group("Arm pivot", rig, new Vector3(x, 1.34f, 0));
                Part("Shoulder", arm, Vector3.zero, new Vector3(.23f, .21f, .23f), armored ? rust : bones, PrimitiveType.Sphere);
                Part("Arm", arm, new Vector3(0, -.23f, .04f), new Vector3(.115f, .53f, .136f), bones);
                Part("Hand", arm, new Vector3(0, -.49f, .09f), new Vector3(.15f, .15f, .16f), bones);
                return arm;
            }
        }

        private static AttackDefinition CreateAttack(string name, int damage, float range, float radius,
            int manaCost, float windup, float recovery)
        {
            string path = Settings + "/" + name + ".asset";
            var attack = AssetDatabase.LoadAssetAtPath<AttackDefinition>(path);
            if (attack)
                return attack;

            attack = LoadOrCreate<AttackDefinition>(path);
            var data = new SerializedObject(attack);
            Field(data, nameof(AttackDefinition.DisplayName)).stringValue = name;
            Field(data, nameof(AttackDefinition.Damage)).intValue = damage;
            Field(data, nameof(AttackDefinition.Range)).floatValue = range;
            Field(data, nameof(AttackDefinition.Radius)).floatValue = radius;
            Field(data, nameof(AttackDefinition.ManaCost)).intValue = manaCost;
            Field(data, nameof(AttackDefinition.Windup)).floatValue = windup;
            Field(data, nameof(AttackDefinition.Recovery)).floatValue = recovery;
            data.ApplyModifiedPropertiesWithoutUndo();
            return attack;
        }

        private static CombatProfile CreateProfile(string name, int health, int mana, float regeneration,
            float regenerationDelay, float detection, float leash, float speed, AttackDefinition primary,
            AttackDefinition skill = null)
        {
            string path = Settings + "/" + name + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<CombatProfile>(path);
            if (profile)
                return profile;

            profile = LoadOrCreate<CombatProfile>(path);
            var data = new SerializedObject(profile);
            Field(data, nameof(CombatProfile.Health)).intValue = health;
            Field(data, nameof(CombatProfile.Mana)).intValue = mana;
            Field(data, nameof(CombatProfile.ManaPerSecond)).floatValue = regeneration;
            Field(data, nameof(CombatProfile.ManaRecoveryDelay)).floatValue = regenerationDelay;
            Field(data, nameof(CombatProfile.DetectionRange)).floatValue = detection;
            Field(data, nameof(CombatProfile.LeashRange)).floatValue = leash;
            Field(data, nameof(CombatProfile.MoveSpeed)).floatValue = speed;
            Field(data, nameof(CombatProfile.Primary)).objectReferenceValue = primary;
            Field(data, nameof(CombatProfile.Skill)).objectReferenceValue = skill;
            data.ApplyModifiedPropertiesWithoutUndo();
            return profile;
        }

        private static SerializedProperty Field(SerializedObject data, string member) =>
            data.FindProperty($"<{member}>k__BackingField");
    }
}
