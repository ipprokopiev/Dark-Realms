using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string CreatureMeshes = Root + "/Art/Enemies";

        private enum CreatureLook { Monk, Bellkeeper, Stalker, Marauder, Acolyte, Revenant }

        public static void UpdateCreatureModels()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var enemy in UnityEngine.Object.FindObjectsByType<RavenwatchEnemy>(FindObjectsInactive.Include))
            {
                if (enemy.name == "Queen Elara")
                    BuildQueenRig(enemy, MaterialAt("Elara Mourning", "#39283f"), MaterialAt("Elara Mantle", "#63506c"),
                        MaterialAt("Elara Silver", "#b3a5bf"), MaterialAt("Royal Aged Gold", "#946e49"),
                        MaterialAt("Royal Violet", "#bda2ff", "#bda2ff"));
                else if (UsesSkeletonAnatomy(enemy.name))
                    DressArmoredSkeleton(enemy.name, enemy.transform.Find("Enemy Pose"));
                else
                    BuildExpeditionCreature(enemy);
            }
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The detailed creature scene could not be saved.");
        }

        private static bool BuildExpeditionCreature(RavenwatchEnemy enemy)
        {
            var rig = enemy.transform.Find("Enemy Pose");
            if (enemy.name is "Ash Hound" or "Cinder Hound")
            {
                if (!rig.Find("Hound chest and flanks"))
                    BuildHound(enemy, rig, enemy.name == "Cinder Hound");
                return true;
            }

            var design = enemy.name switch
            {
                "Penitent Monk" => (CreatureLook.Monk, "#746045", "#a48d62", "#9d8b72"),
                "Bellkeeper" => (CreatureLook.Bellkeeper, "#543237", "#9e7851", "#877977"),
                "Blight Stalker" => (CreatureLook.Stalker, "#465942", "#829465", "#929673"),
                "Hollow Marauder" => (CreatureLook.Marauder, "#5c4540", "#ac684b", "#9a8072"),
                "Cinder Acolyte" => (CreatureLook.Acolyte, "#723f37", "#ae6750", "#8d695e"),
                "Ember Revenant" => (CreatureLook.Revenant, "#34333a", "#97584b", "#665254"),
                _ => (CreatureLook.Monk, null, null, null)
            };
            if (design.Item2 == null)
                return false;
            if (!rig.Find("Layered enemy torso"))
                BuildExpeditionHumanoid(enemy.name, rig, design.Item1, design.Item2, design.Item3, design.Item4);
            return true;
        }

        private static void BuildHound(RavenwatchEnemy enemy, Transform rig, bool cinder)
        {
            ClearCreatureParts(rig);
            rig.localScale = Vector3.one;
            var coat = MaterialAt(cinder ? "Cinder Hound Soot Hide" : "Ash Hound Grey Hide", cinder ? "#342d36" : "#767b7d");
            var upper = MaterialAt(cinder ? "Cinder Hound Charred Ridge" : "Ash Hound Slate Ridge", cinder ? "#543530" : "#515965");
            var muzzle = MaterialAt("Hound Dark Muzzle", "#322e35");
            var teeth = MaterialAt("Skeleton Tooth Enamel", "#ddd0b0");
            var fire = MaterialAt(cinder ? "Cinder Hound Coals" : "Ash Hound Eyes", cinder ? "#ef7245" : "#dbbd75",
                cinder ? "#ef7245" : "#dbbd75");
            var bodyMesh = CreatureMesh("Hound Ribcage and Hips", mesh => mesh.Lathed(new (float, float, float, float)[]
            {
                (-.81f, .073f, .10f, -.80f), (-.68f, .175f, .19f, -.79f), (-.47f, .219f, .203f, -.79f),
                (-.25f, .169f, .177f, -.77f), (.02f, .205f, .236f, -.81f), (.27f, .249f, .267f, -.86f),
                (.48f, .222f, .235f, -.93f), (.65f, .124f, .162f, -1.02f)
            }, 20, point => new Vector3(point.x, -point.z, point.y)));
            MeshPart("Hound chest and flanks", rig, Vector3.zero, Vector3.one, bodyMesh, coat);
            Part("Muscular neck", rig, new Vector3(0, .978f, .53f), new Vector3(.35f, .26f, .45f), upper, PrimitiveType.Sphere)
                .transform.localRotation = Quaternion.Euler(-27f, 0f, 0f);

            var head = Group("Hound head pivot", rig, new Vector3(0, 1.055f, .682f));
            Part("Hound skull", head, new Vector3(0, .066f, .043f), new Vector3(.339f, .283f, .393f), coat, PrimitiveType.Sphere);
            Part("Tapered muzzle", head, new Vector3(0, -.017f, .224f), new Vector3(.237f, .142f, .326f), upper, PrimitiveType.Sphere);
            Part("Nose", head, new Vector3(0, -.026f, .377f), new Vector3(.145f, .088f, .077f), muzzle, PrimitiveType.Sphere);
            Part("Open mouth", head, new Vector3(0, -.092f, .238f), new Vector3(.208f, .071f, .242f), muzzle, PrimitiveType.Sphere);
            Part("Lower jaw", head, new Vector3(0, -.145f, .21f), new Vector3(.198f, .093f, .275f), coat, PrimitiveType.Sphere);
            var ear = EquipmentMesh("Hound Pointed Ear", new[]
            {
                new Vector2(-.42f, -.41f), new Vector2(.42f, -.41f), new Vector2(.28f, .14f), new Vector2(0f, .57f)
            });
            for (int side = -1; side <= 1; side += 2)
            {
                MeshPart("Pricked ear", head, new Vector3(side * .115f, .243f, -.063f),
                    new Vector3(.171f, .253f, .24f), ear, upper).transform.localRotation = Quaternion.Euler(-12f, side * 19f, -side * 14f);
                Part("Eye socket", head, new Vector3(side * .128f, .068f, .17f),
                    new Vector3(.075f, .057f, .052f), muzzle, PrimitiveType.Sphere);
                Part("Alert eye", head, new Vector3(side * .152f, .071f, .186f),
                    new Vector3(.042f, .026f, .027f), fire, PrimitiveType.Sphere);
                for (int i = 0; i < 3; i++)
                    Part("Visible fang", head, new Vector3(side * (.087f - i * .008f), -.104f, .18f + i * .054f),
                        new Vector3(.025f, .052f - i * .006f, .028f), teeth, PrimitiveType.Capsule);
                Part("Shoulder muscle", rig, new Vector3(side * .146f, .83f, .369f),
                    new Vector3(.24f, .41f, .31f), coat, PrimitiveType.Sphere);
            }

            var tail = Group("Hound tail pivot", rig, new Vector3(0, .832f, -.728f));
            var tailMesh = CreatureMesh("Hound Tapered Tail", mesh => mesh.Tube(Vector3.right,
                (Vector3.zero, .092f), (new Vector3(.035f, -.07f, -.22f), .076f),
                (new Vector3(.08f, -.23f, -.41f), .065f), (new Vector3(.130f, -.345f, -.59f), .034f),
                (new Vector3(.159f, -.298f, -.72f), .012f)));
            MeshPart("Tapered tail", tail, Vector3.zero, Vector3.one, tailMesh, upper);
            for (int i = 0; i < 5; i++)
            {
                float z = .29f - .17f * i;
                var tuft = MeshPart("Raised hackle", rig, new Vector3(0, 1.107f - i * .035f, z),
                    new Vector3(.124f, .161f - i * .011f, .221f), ear, upper);
                tuft.transform.localRotation = Quaternion.Euler(-21f, 0, 0);
                if (cinder)
                    Part("Coal in the ridge", rig, new Vector3(.017f, 1.121f - i * .034f, z + .032f),
                        new Vector3(.073f, .035f, .118f), fire, PrimitiveType.Sphere);
            }

            var rearLeft = Leg(-.191f, false);
            var rearRight = Leg(.191f, false);
            var frontLeft = Leg(-.185f, true);
            var frontRight = Leg(.185f, true);
            enemy.GetComponent<LocomotionPose>().ConfigureQuadruped(enemy.GetComponent<NavMeshAgent>(),
                rig, rearLeft, rearRight, frontLeft, frontRight, head, tail);

            Transform Leg(float side, bool front)
            {
                var joint = Group(front ? "Front leg pivot" : "Hind leg pivot", rig,
                    new Vector3(side, front ? .862f : .802f, front ? .407f : -.527f));
                var legMesh = CreatureMesh(front ? "Hound Foreleg" : "Hound Hind Leg", mesh =>
                {
                    if (front)
                        mesh.Tube(Vector3.right, (Vector3.zero, .111f), (new Vector3(0, -.268f, -.078f), .078f),
                            (new Vector3(0, -.469f, -.026f), .066f), (new Vector3(0, -.745f, .027f), .045f));
                    else
                        mesh.Tube(Vector3.right, (Vector3.zero, .138f), (new Vector3(0, -.246f, .128f), .106f),
                            (new Vector3(0, -.469f, -.09f), .067f), (new Vector3(0, -.693f, .018f), .048f));
                });
                MeshPart("Shaped leg", joint, Vector3.zero, Vector3.one, legMesh, coat);
                float foot = front ? -.797f : -.738f;
                Part("Padded paw", joint, new Vector3(0, foot, .073f), new Vector3(.144f, .113f, .211f), upper, PrimitiveType.Sphere);
                for (int i = -1; i <= 1; i++)
                    Part("Claw", joint, new Vector3(i * .037f, foot - .018f, .162f), new Vector3(.031f, .028f, .073f), muzzle, PrimitiveType.Sphere);
                return joint;
            }
        }

        private static void BuildExpeditionHumanoid(string name, Transform rig, CreatureLook look, string textileColor,
            string accentColor, string skinColor)
        {
            var limbs = rig.Cast<Transform>().Where(child => child.name is "Leg pivot" or "Arm pivot").ToArray();
            foreach (var child in rig.Cast<Transform>().Except(limbs).ToArray())
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            foreach (var limb in limbs)
                ClearCreatureParts(limb);

            var textile = MaterialAt(name + " Textile", textileColor);
            var accent = MaterialAt(name + " Armory Trim", accentColor);
            var skin = MaterialAt(name + " Weathered Skin", skinColor);
            var iron = MaterialAt("Grave Iron", "#55484a");
            var bronze = MaterialAt("Watchman Rust", "#926044");
            var ash = MaterialAt("Enemy Blackened Hide", "#30282e");
            var light = MaterialAt("Cinder Fissures", "#e36b48", "#e36b48");
            var plate = EquipmentMesh("Tapered Enemy Harness", new[]
            {
                new Vector2(-.29f, -.44f), new Vector2(.29f, -.44f), new Vector2(.49f, .21f),
                new Vector2(.35f, .46f), new Vector2(-.35f, .46f), new Vector2(-.49f, .21f)
            });
            bool plated = look is CreatureLook.Bellkeeper or CreatureLook.Marauder or CreatureLook.Revenant;
            bool robed = look is CreatureLook.Monk or CreatureLook.Acolyte or CreatureLook.Bellkeeper;
            var torso = CreatureMesh("Tailored Enemy Torso", mesh => mesh.Lathed(new (float, float, float, float)[]
            {
                (.75f, .19f, .14f, -.01f), (.85f, .222f, .165f, -.012f), (.98f, .198f, .145f, 0f),
                (1.13f, .229f, .179f, .025f), (1.29f, .298f, .188f, .01f),
                (1.405f, .244f, .151f, -.013f), (1.48f, .134f, .117f, -.012f)
            }, 20, point => point));
            MeshPart("Layered enemy torso", rig, Vector3.zero, Vector3.one, torso, textile);
            Part("Leather waist belt", rig, new Vector3(0, .925f, .015f), new Vector3(.46f, .073f, .35f), ash, PrimitiveType.Cylinder);
            MeshPart("Forged belt clasp", rig, new Vector3(0, .927f, .222f), new Vector3(.105f, .116f, .10f), Ornament(), bronze);

            if (robed)
                MeshPart("Folded and torn vestments", rig, new Vector3(0, .805f, -.043f), new Vector3(.76f, .74f, .61f),
                    CreatureSkirt(), textile);
            else
                MeshPart("Split leather tabard", rig, new Vector3(.095f, .804f, .158f), new Vector3(.34f, .38f, .13f), plate, accent);
            if (plated)
                MeshPart("Forged cuirass", rig, new Vector3(0, 1.158f, .126f), new Vector3(.63f, .544f, .45f), plate, iron);
            for (int i = 0; i < 3; i++)
            {
                float y = .991f + i * .105f;
                foreach (float side in new[] { -1f, 1f })
                {
                    CreatureRod("Riveted garment seam", rig, new Vector3(side * .098f, y, .225f),
                        new Vector3(side * .202f, y + .064f, .175f), .026f, accent);
                    Part("Harness rivet", rig, new Vector3(side * .107f, y + .007f, .242f),
                        Vector3.one * .042f, bronze, PrimitiveType.Sphere);
                }
            }
            if (look == CreatureLook.Revenant)
            {
                MeshPart("Glowing coal in the breastplate", rig, new Vector3(0, 1.22f, .289f),
                    new Vector3(.145f, .207f, .075f), Ornament(), light);
                foreach (float side in new[] { -1f, 1f })
                    CreatureRod("Fracture in the breastplate", rig, new Vector3(side * .029f, 1.20f, .281f),
                        new Vector3(side * .171f, 1.32f, .256f), .022f, light);
            }

            var head = Group("Sculpted enemy head", rig, new Vector3(0, 1.49f, .008f));
            AddCreatureFace(head, skin, ash, look == CreatureLook.Revenant || look == CreatureLook.Acolyte ? light : accent);
            if (look != CreatureLook.Revenant)
                MeshPart("Open cowl", head, Vector3.zero, new Vector3(plated ? 1.12f : 1f, 1.02f, 1.08f),
                    CreatureHood(), look == CreatureLook.Marauder ? iron : textile);
            else
                Part("Charred crown band", head, new Vector3(0, .266f, -.018f), new Vector3(.40f, .034f, .34f), iron, PrimitiveType.Cylinder);
            if (look is CreatureLook.Bellkeeper or CreatureLook.Revenant)
                foreach (float side in new[] { -1f, 1f })
                    MeshPart("Forked crest", head, new Vector3(side * .152f, .333f, -.037f),
                        new Vector3(.13f, .29f, .27f), Ornament(), accent).transform.localRotation = Quaternion.Euler(0, 0, -side * 19f);

            foreach (var limb in limbs)
            {
                if (limb.name == "Leg pivot")
                {
                    CreatureRod("Cloth-covered leg", limb, Vector3.zero, new Vector3(0, -.49f, .006f), .213f, textile);
                    MeshPart("Leather greave", limb, new Vector3(0, -.29f, .086f), new Vector3(.242f, .312f, .23f), plate, plated ? iron : ash);
                    Part("Weathered boot", limb, new Vector3(0, -.693f, .093f), new Vector3(.209f, .237f, .318f), ash, PrimitiveType.Sphere);
                    Part("Rolled boot cuff", limb, new Vector3(0, -.488f, .015f), new Vector3(.228f, .038f, .251f), accent, PrimitiveType.Cylinder);
                }
                else
                {
                    CreatureRod("Tailored upper sleeve", limb, new Vector3(0, .006f, 0), new Vector3(0, -.275f, .048f), .198f, textile);
                    if (plated)
                        MeshPart("Hammered shoulder guard", limb, new Vector3(0, .009f, .033f),
                            new Vector3(.303f, .266f, .285f), plate, accent);
                    CreatureRod("Wrapped forearm", limb, new Vector3(0, -.226f, .039f), new Vector3(0, -.443f, .093f), .135f, plated ? iron : ash);
                    Part("Knuckled hand", limb, new Vector3(0, -.485f, .115f), new Vector3(.144f, .159f, .142f), skin, PrimitiveType.Sphere);
                    for (int i = -1; i <= 1; i++)
                        Part("Finger", limb, new Vector3(i * .039f, -.531f, .151f),
                            new Vector3(.038f, .098f, .046f), skin, PrimitiveType.Capsule);
                    if (limb.localPosition.x > 0f)
                        AddExpeditionWeapon(limb, look, iron, bronze, ash, light);
                }
            }
        }

        private static void AddExpeditionWeapon(Transform arm, CreatureLook look, Material iron, Material bronze,
            Material handle, Material light)
        {
            var grip = Group("Character weapon", arm, new Vector3(.027f, -.484f, .157f));
            grip.localRotation = Quaternion.Euler(-14f, 0f, -25f);
            if (look is CreatureLook.Monk or CreatureLook.Bellkeeper or CreatureLook.Acolyte)
            {
                bool bell = look == CreatureLook.Bellkeeper;
                CreatureRod("Weathered staff haft", grip, new Vector3(0, .26f, 0), new Vector3(0, -.73f, 0), .076f, handle);
                if (bell)
                {
                    var bellMesh = CreatureMesh("Foundry Bell Flare", mesh =>
                        mesh.Lathed(new (float, float, float, float)[]
                        {
                            (-.32f, .16f, .16f, 0f), (-.286f, .154f, .154f, 0f), (-.26f, .13f, .13f, 0f),
                            (-.14f, .11f, .11f, 0f), (-.036f, .077f, .077f, 0f), (.005f, .033f, .033f, 0f)
                        }, 20, point => point));
                    MeshPart("Bronze bell head", grip, new Vector3(0f, -.519f, 0), Vector3.one, bellMesh, bronze);
                    Part("Bell clapper", grip, new Vector3(0, -.84f, 0), Vector3.one * .069f, iron, PrimitiveType.Sphere);
                }
                else
                {
                    Part("Staff metal head", grip, new Vector3(0, -.631f, 0),
                        new Vector3(.212f, .232f, .212f), bronze, PrimitiveType.Cylinder);
                    if (look == CreatureLook.Acolyte)
                        MeshPart("Cinder lantern", grip, new Vector3(0, -.76f, 0), new Vector3(.19f, .24f, .19f), Ornament(), light);
                }
                return;
            }

            var blade = EquipmentMesh("Notched Expedition Blade", new[]
            {
                new Vector2(-.36f, -.43f), new Vector2(.10f, -.56f), new Vector2(.48f, -.39f),
                new Vector2(.42f, -.16f), new Vector2(.50f, -.05f), new Vector2(.28f, .48f), new Vector2(-.30f, .48f)
            });
            float length = look == CreatureLook.Revenant ? .97f : look == CreatureLook.Stalker ? .48f : .66f;
            var bladeAt = new Vector3(0, -.09f - length * .43f, 0);
            var bladeSize = new Vector3(look == CreatureLook.Stalker ? .18f : .28f, length, .22f);
            MeshPart("Chipped metal blade", grip, bladeAt, bladeSize, blade, iron);
            CreatureRod("Blade fuller", grip, bladeAt + new Vector3(0, length * .35f, .052f),
                bladeAt + new Vector3(.024f, -length * .26f, .056f), .026f, look == CreatureLook.Revenant ? light : bronze);
            CreatureRod("Crossguard", grip, new Vector3(-.12f, -.103f, 0f), new Vector3(.12f, -.103f, 0f), .053f, bronze);
            CreatureRod("Wrapped grip", grip, new Vector3(0, -.090f, 0f), new Vector3(0, .118f, 0f), .072f, handle);
        }

        private static void DressArmoredSkeleton(string name, Transform rig)
        {
            if (!rig || !rig.Find("Watchman cuirass") || rig.Find("Fitted grave armor"))
                return;

            bool archer = name == "Tomb Archer";
            bool castellan = name == "Crypt Castellan";
            var iron = MaterialAt("Grave Iron", "#55484a");
            var rust = MaterialAt("Watchman Rust", "#926044");
            var ash = MaterialAt("Enemy Blackened Hide", "#30282e");
            var dull = MaterialAt("Grave Armor Edges", "#a39177");
            var breastplate = EquipmentMesh("Grave Armor Breastplate", new[]
            {
                new Vector2(-.29f, -.46f), new Vector2(.39f, -.36f), new Vector2(.52f, .33f),
                new Vector2(.28f, .49f), new Vector2(-.26f, .48f), new Vector2(-.47f, .23f)
            });
            RemoveSkeletonParts(rig, "Watchman cuirass", "Watchman helm", "Helm crest", "Expedition insignia");
            MeshPart("Fitted grave armor", rig, new Vector3(0, 1.18f, .127f),
                new Vector3(archer ? .46f : .66f, .54f, .49f), breastplate, archer ? ash : iron);
            var brow = CreatureMesh("Grave Helmet Shell", mesh => mesh.Lathed(new (float, float, float, float)[]
            {
                (.021f, .25f, .222f, -.015f), (.058f, .236f, .218f, -.013f), (.17f, .204f, .181f, -.021f),
                (.228f, .127f, .119f, -.025f), (.257f, .025f, .040f, -.016f)
            }, 20, point => point));
            MeshPart("Battered open helmet", rig, new Vector3(0, 1.615f, 0),
                new Vector3(archer ? .85f : 1f, archer ? .82f : 1f, 1f), brow, iron);
            Part("Rolled bronze helmet rim", rig, new Vector3(0, 1.65f, -.008f),
                new Vector3(.501f, .034f, .45f), rust, PrimitiveType.Cylinder);
            if (castellan)
                CreatureRod("Castellan nasal guard", rig, new Vector3(0, 1.698f, .219f),
                    new Vector3(0, 1.478f, .23f), .059f, dull);
            else if (!archer)
                MeshPart("Watch crest", rig, new Vector3(0f, 1.892f, -.021f),
                    new Vector3(.118f, .19f, .249f), Ornament(), rust);
            for (int i = 0; i < 3; i++)
            {
                float height = .899f + .094f * i;
                MeshPart("Overlapping waist lame", rig, new Vector3(0, height, .195f),
                    new Vector3(.39f + .052f * i, .148f, .19f), breastplate, i % 2 == 0 ? iron : rust);
            }
            foreach (Transform limb in rig)
            {
                if (limb.name != "Arm pivot")
                    continue;
                if (archer)
                {
                    RemoveSkeletonParts(limb, "Watchman's shield", "Rusty blade");
                    if (limb.localPosition.x < 0f)
                        AddTombBow(limb, rust, ash);
                    continue;
                }
                var shield = limb.Find("Watchman's shield");
                if (!shield)
                    continue;
                Vector3 anchor = shield.localPosition;
                UnityEngine.Object.DestroyImmediate(shield.gameObject);
                var kite = MeshPart("Layered grave shield", limb, anchor, new Vector3(.57f, .65f, .39f),
                    EquipmentMesh("Grave Shield Rim", new[]
                    {
                        new Vector2(0f, -.56f), new Vector2(.44f, -.05f), new Vector2(.48f, .42f),
                        new Vector2(-.48f, .42f), new Vector2(-.44f, -.05f)
                    }), rust).transform;
                Part("Dented shield boss", kite, new Vector3(0, .05f, .18f),
                    new Vector3(.32f, .25f, .18f), iron, PrimitiveType.Sphere);
            }
        }

        private static void AddTombBow(Transform arm, Material wood, Material stringMaterial)
        {
            var bow = Group("Tomb archer bow", arm, new Vector3(-.013f, -.485f, .13f));
            bow.localRotation = Quaternion.Euler(-13f, 0, -22f);
            var bowMesh = CreatureMesh("Recurved Tomb Bow", mesh => mesh.Tube(Vector3.right,
                (new Vector3(0, -.59f, .045f), .017f), (new Vector3(0, -.381f, .139f), .032f),
                (new Vector3(0, -.168f, .057f), .041f), (Vector3.zero, .05f),
                (new Vector3(0, .162f, .058f), .041f), (new Vector3(0, .392f, .144f), .032f),
                (new Vector3(0, .595f, .043f), .017f)));
            MeshPart("Recurved bow limbs", bow, Vector3.zero, Vector3.one, bowMesh, wood);
            CreatureRod("Bowstring", bow, new Vector3(0, -.588f, .045f), new Vector3(0, .592f, .043f), .012f, stringMaterial);
        }

        private static void AddCreatureFace(Transform head, Material skin, Material shadow, Material iris)
        {
            MeshPart("Sculpted face", head, Vector3.zero, Vector3.one, KaelHeadMesh(), skin);
            Part("Tapered nose bridge", head, new Vector3(0, .145f, .169f),
                new Vector3(.084f, .113f, .127f), skin, PrimitiveType.Sphere);
            Part("Mouth", head, new Vector3(0, .069f, .145f), new Vector3(.096f, .024f, .048f), shadow, PrimitiveType.Sphere);
            foreach (float side in new[] { -1f, 1f })
            {
                Part("Shadowed eye socket", head, new Vector3(side * .073f, .178f, .144f),
                    new Vector3(.07f, .046f, .045f), shadow, PrimitiveType.Sphere);
                Part("Narrow iris", head, new Vector3(side * .071f, .18f, .167f),
                    new Vector3(.038f, .017f, .022f), iris, PrimitiveType.Sphere);
                Part("Ear and temple", head, new Vector3(side * .166f, .129f, .013f),
                    new Vector3(.059f, .102f, .075f), skin, PrimitiveType.Sphere);
                CreatureRod("Heavy brow", head, new Vector3(side * .035f, .207f, .157f),
                    new Vector3(side * .105f, .216f, .147f), .029f, skin);
            }
        }

        private static Mesh CreatureSkirt() => CreatureMesh("Folded Enemy Vestments", mesh =>
            mesh.Lathed(new (float, float, float, float)[]
            {
                (-.85f, .57f, .39f, .0f), (-.66f, .53f, .35f, .0f), (-.39f, .39f, .29f, -.016f),
                (-.13f, .32f, .245f, -.013f), (.16f, .27f, .22f, -.014f)
            }, 32, point =>
            {
                float angle = Mathf.Atan2(point.x, point.z);
                float fold = 1f + .09f * Mathf.Cos(10f * angle);
                point.x *= fold;
                point.z *= fold;
                if (point.y < -.65f)
                    point.y += Mathf.Sin(7f * angle) * .052f;
                return point;
            }));

        private static Mesh CreatureHood()
        {
            const string name = "Open Hood Drapery";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(HeroMeshes + "/" + name + ".asset");
            if (existing)
                return existing;
            var points = new List<Vector3>();
            var triangles = new List<int>();
            const int columns = 22, rows = 10;
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < columns; i++)
                {
                    var a = Point(i, j);
                    var b = Point(i + 1, j);
                    var c = Point(i + 1, j + 1);
                    var d = Point(i, j + 1);
                    AddQuad(points, triangles, a, b, c, d);
                    AddQuad(points, triangles, d, c, b, a);
                }
            return SaveHeroMesh(name, points, triangles);

            static Vector3 Point(int column, int row)
            {
                float t = row / (float)rows;
                float opening = Mathf.Lerp(.86f, .075f, Mathf.InverseLerp(.58f, 1f, t));
                float angle = Mathf.Lerp(opening, 2f * Mathf.PI - opening, column / (float)columns);
                float radius = Mathf.Lerp(.238f, .026f, t * t * t);
                float folds = 1f + .05f * Mathf.Cos(9f * angle);
                return new Vector3(Mathf.Sin(angle) * radius * folds,
                    -.098f + .462f * t + Mathf.Cos(angle) * .027f * (1f - t),
                    -.018f + Mathf.Cos(angle) * radius * folds);
            }
        }

        private static Mesh CreatureMesh(string name, Action<BoneGeometry> build, string folder = CreatureMeshes)
        {
            string path = folder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh)
                return mesh;
            Directory.CreateDirectory(folder);
            var geometry = new BoneGeometry();
            build(geometry);
            mesh = geometry.Create(name);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void CreatureRod(string name, Transform parent, Vector3 from, Vector3 to, float diameter, Material material)
        {
            var difference = to - from;
            Part(name, parent, (from + to) * .5f, new Vector3(diameter, difference.magnitude * .5f, diameter),
                material, PrimitiveType.Cylinder).transform.localRotation = Quaternion.FromToRotation(Vector3.up, difference);
        }

        private static void ClearCreatureParts(Transform group)
        {
            foreach (var child in group.Cast<Transform>().ToArray())
                UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
    }
}
