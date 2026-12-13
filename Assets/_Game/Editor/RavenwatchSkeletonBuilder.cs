using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private const string SkeletonMeshes = Root + "/Art/Skeletons";

        private static bool UsesSkeletonAnatomy(string name) => name is
            "Restless Dead" or "Crypt Sentry" or "Fallen Watchman" or "Crypt Castellan" or "Grave Warden" or "Tomb Archer";

        public static void UpdateSkeletonModels()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var enemy in UnityEngine.Object.FindObjectsByType<RavenwatchEnemy>(FindObjectsInactive.Include))
                if (UsesSkeletonAnatomy(enemy.name))
                    ApplySkeletonAnatomy(enemy.transform.Find("Enemy Pose"));
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The detailed skeleton scene could not be saved.");
        }

        private static void ApplySkeletonAnatomy(Transform rig)
        {
            if (rig.Find("Skeletal torso"))
                return;

            var bone = MaterialAt("Weathered Skeleton Ivory", "#c5b99d");
            var enamel = MaterialAt("Skeleton Tooth Enamel", "#ddd0b0");
            var hollow = MaterialAt("Skeleton Orbital Shadow", "#242327");
            var ember = MaterialAt("Skeleton Faint Ember", "#c47746", "#c47746");
            var rag = MaterialAt("Burial Cloth", "#453743");
            var skull = LoadSkeletonMesh("Sculpted Skeleton Cranium", BuildSkeletonCranium);
            var torso = LoadSkeletonMesh("Skeleton Rib Cage and Pelvis", BuildSkeletonTorso);
            var jaw = LoadSkeletonMesh("Skeleton Mandible", BuildSkeletonJaw);
            var teeth = LoadSkeletonMesh("Skeleton Teeth", BuildSkeletonTeeth);
            var arm = LoadSkeletonMesh("Skeleton Arm and Hand", BuildSkeletonArm);
            var leg = LoadSkeletonMesh("Skeleton Leg and Foot", BuildSkeletonLeg);

            RemoveSkeletonParts(rig, "Spine", "Pelvis", "Rib", "Skull", "Jaw", "Eye socket", "Hollow eye");
            MeshPart("Skeletal torso", rig, Vector3.zero, Vector3.one, torso, bone);
            var head = Group("Skeletal head", rig, new Vector3(0, 1.635f, .013f));
            MeshPart("Cranium", head, Vector3.zero, Vector3.one, skull, bone);
            MeshPart("Mandible", head, Vector3.zero, Vector3.one, jaw, bone);
            MeshPart("Individual teeth", head, Vector3.zero, Vector3.one, teeth, enamel);
            Part("Nasopharyngeal recess", head, new Vector3(0, -.048f, .171f),
                new Vector3(.054f, .079f, .039f), hollow, PrimitiveType.Sphere);
            foreach (float side in new[] { -1f, 1f })
            {
                var recess = Part("Recessed eye socket", head, new Vector3(side * .075f, .024f, .156f),
                    new Vector3(.085f, .072f, .045f), hollow, PrimitiveType.Sphere);
                recess.transform.localRotation = Quaternion.Euler(0, side * 13f, side * -11f);
                Part("Faint ember deep in orbit", head, new Vector3(side * .072f, .023f, .177f),
                    new Vector3(.018f, .015f, .014f), ember, PrimitiveType.Sphere);
            }
            if (!rig.Find("Watchman cuirass"))
            {
                var cloth = PanelMesh("Torn Burial Wrap", new[] {
                    new Vector2(-.49f, .35f), new Vector2(-.33f, -.44f), new Vector2(-.09f, -.29f),
                    new Vector2(.07f, -.59f), new Vector2(.21f, -.23f), new Vector2(.42f, -.37f),
                    new Vector2(.50f, .38f)
                });
                MeshPart("Torn burial wrap", rig, new Vector3(-.133f, .714f, .102f),
                    new Vector3(.27f, .25f, .17f), cloth, rag).transform.localRotation = Quaternion.Euler(-14f, -16f, -9f);
            }

            foreach (Transform limb in rig)
            {
                // Keep the existing animated pivots and weapon attachment points.
                float mirror = limb.localPosition.x > 0f ? -1f : 1f;
                var scale = new Vector3(mirror, 1f, 1f);
                if (limb.name == "Leg pivot")
                {
                    RemoveSkeletonParts(limb, "Femur", "Shin", "Foot");
                    MeshPart("Femur, tibia, fibula and toes", limb, Vector3.zero, scale, leg, bone);
                }
                else if (limb.name == "Arm pivot")
                {
                    RemoveSkeletonParts(limb, "Arm", "Hand");
                    if (!rig.Find("Watchman cuirass"))
                        RemoveSkeletonParts(limb, "Shoulder");
                    MeshPart("Humerus, radius, ulna and phalanges", limb, Vector3.zero, scale, arm, bone);
                }
            }
        }

        private static void RemoveSkeletonParts(Transform parent, params string[] labels)
        {
            foreach (var child in parent.Cast<Transform>().Where(child => labels.Contains(child.name)).ToArray())
                UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        private static Mesh LoadSkeletonMesh(string name, Action<BoneGeometry> build)
        {
            string path = SkeletonMeshes + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh)
                return mesh;
            Directory.CreateDirectory(SkeletonMeshes);
            var geometry = new BoneGeometry();
            build(geometry);
            mesh = geometry.Create(name);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void BuildSkeletonTorso(BoneGeometry mesh)
        {
            for (int i = 0; i < 13; i++)
            {
                float y = .81f + .062f * i;
                float z = -.127f + .035f * Mathf.Cos(i * .37f);
                mesh.Ellipsoid(new Vector3(0, y, z), new Vector3(.063f - .002f * i, .033f, .064f));
                mesh.Tube(Vector3.right, (new Vector3(0, y, z), .025f),
                    (new Vector3(0, y - .021f, z - .078f), .015f));
            }

            // The rib arcs wrap around open space from the spine toward the sternum.
            float[] widths = { .187f, .223f, .248f, .259f, .255f, .238f, .219f };
            foreach (float side in new[] { -1f, 1f })
            {
                for (int rib = 0; rib < widths.Length; rib++)
                {
                    float height = 1.42f - .063f * rib;
                    var path = new (Vector3 Point, float Radius)[13];
                    float sweep = rib < 5 ? 2.98f : 2.49f - .17f * (rib - 5);
                    for (int i = 0; i < path.Length; i++)
                    {
                        float t = i / (path.Length - 1f);
                        float a = t * sweep;
                        float x = side * (.024f + widths[rib] * Mathf.Sin(a));
                        float y = height - .064f * Mathf.Sin(a) - .052f * t;
                        float z = -.010f - (.148f + .007f * rib) * Mathf.Cos(a);
                        path[i] = (new Vector3(x, y, z), Mathf.Lerp(.025f, .0105f, t));
                    }
                    mesh.Tube(Vector3.up, path);
                }

                mesh.Tube(Vector3.up, (new Vector3(side * .032f, 1.42f, .164f), .022f),
                    (new Vector3(side * .119f, 1.46f, .124f), .028f),
                    (new Vector3(side * .207f, 1.465f, .056f), .026f),
                    (new Vector3(side * .285f, 1.386f, -.016f), .035f));
                mesh.Ellipsoid(new Vector3(side * .153f, 1.282f, -.153f), new Vector3(.097f, .153f, .037f));

                // The thin lower branches leave an opening in each side of the pelvis.
                mesh.Ellipsoid(new Vector3(side * .145f, .865f, -.079f), new Vector3(.121f, .096f, .073f));
                mesh.Tube(Vector3.forward, (new Vector3(side * .225f, .864f, -.075f), .038f),
                    (new Vector3(side * .19f, .77f, -.049f), .044f),
                    (new Vector3(side * .148f, .711f, .008f), .035f),
                    (new Vector3(side * .076f, .703f, .037f), .027f),
                    (new Vector3(side * .026f, .755f, .053f), .025f),
                    (new Vector3(side * .129f, .815f, .023f), .027f));
            }
            mesh.Tube(Vector3.right, (new Vector3(0, 1.435f, .167f), .041f),
                (new Vector3(0, 1.34f, .173f), .036f),
                (new Vector3(0, 1.226f, .184f), .027f),
                (new Vector3(0, 1.15f, .163f), .011f));
            mesh.Ellipsoid(new Vector3(0, .808f, -.107f), new Vector3(.112f, .12f, .075f));
        }

        private static void BuildSkeletonCranium(BoneGeometry mesh)
        {
            mesh.Lathed(new (float Y, float Width, float Depth, float Z)[]
            {
                (-.109f, .072f, .066f, .082f), (-.089f, .104f, .101f, .056f),
                (-.061f, .126f, .125f, .037f), (-.034f, .166f, .145f, .026f),
                (-.004f, .168f, .155f, .016f), (.025f, .164f, .158f, .016f),
                (.051f, .162f, .16f, .014f), (.081f, .167f, .155f, .012f),
                (.115f, .168f, .146f, .003f), (.149f, .154f, .134f, -.007f),
                (.18f, .12f, .109f, -.017f), (.202f, .079f, .076f, -.023f),
                (.216f, .018f, .020f, -.026f)
            }, 32, point =>
            {
                if (point.z > .10f)
                {
                    float orbit = new Vector2((Mathf.Abs(point.x) - .075f) / .064f, (point.y - .024f) / .052f).magnitude;
                    float nose = new Vector2(point.x / .033f, (point.y + .048f) / .044f).magnitude;
                    point.z -= Mathf.Max(.067f * Mathf.SmoothStep(0f, 1f, 1f - orbit),
                        .043f * Mathf.SmoothStep(0f, 1f, 1f - nose));
                }
                return point;
            });
            foreach (float side in new[] { -1f, 1f })
                mesh.Tube(Vector3.up, (new Vector3(side * .06f, -.049f, .16f), .02f),
                    (new Vector3(side * .115f, -.037f, .147f), .028f),
                    (new Vector3(side * .148f, -.021f, .093f), .02f));
        }

        private static void BuildSkeletonJaw(BoneGeometry mesh)
        {
            foreach (float side in new[] { -1f, 1f })
                mesh.Tube(Vector3.right, (new Vector3(side * .126f, -.024f, -.013f), .024f),
                    (new Vector3(side * .121f, -.122f, .017f), .026f),
                    (new Vector3(side * .083f, -.177f, .087f), .029f),
                    (new Vector3(side * .045f, -.19f, .144f), .026f),
                    (new Vector3(0f, -.179f, .158f), .027f));
        }

        private static void BuildSkeletonTeeth(BoneGeometry mesh)
        {
            for (int i = -4; i <= 4; i++)
            {
                float x = i * .0175f;
                float z = .176f - i * i * .0024f;
                if (i != -3)
                    mesh.Ellipsoid(new Vector3(x, -.113f - Mathf.Abs(i) * .0017f, z),
                        new Vector3(.009f, .017f, .012f), 5, 6);
                if (i != 2)
                    mesh.Ellipsoid(new Vector3(x * .92f, -.155f, z - .002f),
                        new Vector3(.0085f, .014f, .011f), 5, 6);
            }
        }

        private static void BuildSkeletonArm(BoneGeometry mesh)
        {
            mesh.Ellipsoid(new Vector3(0, -.022f, 0), new Vector3(.065f, .063f, .065f));
            mesh.Tube(Vector3.forward, (Vector3.zero, .051f), (new Vector3(-.018f, -.098f, -.011f), .038f),
                (new Vector3(-.014f, -.201f, .003f), .027f), (new Vector3(0, -.246f, .018f), .044f));
            mesh.Ellipsoid(new Vector3(0, -.254f, .017f), new Vector3(.044f, .043f, .049f));
            foreach (float side in new[] { -1f, 1f })
                mesh.Tube(Vector3.forward, (new Vector3(side * .029f, -.258f, .018f), .024f),
                    (new Vector3(side * .031f, -.342f, .044f), .016f),
                    (new Vector3(side * .022f, -.434f, .082f), .019f));
            for (int i = 0; i < 4; i++)
            {
                float x = -.04f + i * .024f;
                float tip = .136f + .005f * (1f - Mathf.Abs(1.5f - i));
                mesh.Tube(Vector3.forward, (new Vector3(x * .55f, -.438f, .083f), .013f),
                    (new Vector3(x, -.494f, .111f), .013f),
                    (new Vector3(x, -.532f, tip), .009f),
                    (new Vector3(x * .91f, -.524f, tip + .033f), .007f));
            }
            mesh.Tube(Vector3.forward, (new Vector3(.026f, -.45f, .094f), .018f),
                (new Vector3(.064f, -.469f, .128f), .014f), (new Vector3(.061f, -.491f, .15f), .010f));
        }

        private static void BuildSkeletonLeg(BoneGeometry mesh)
        {
            mesh.Ellipsoid(new Vector3(.028f, -.018f, 0), new Vector3(.066f, .065f, .056f));
            mesh.Tube(Vector3.forward, (new Vector3(.017f, -.012f, 0), .053f),
                (new Vector3(-.034f, -.095f, -.015f), .049f),
                (new Vector3(-.016f, -.258f, -.017f), .034f),
                (new Vector3(.005f, -.384f, .019f), .056f));
            mesh.Ellipsoid(new Vector3(.003f, -.392f, .058f), new Vector3(.058f, .055f, .032f));
            mesh.Tube(Vector3.forward, (new Vector3(.012f, -.411f, .017f), .045f),
                (new Vector3(.009f, -.54f, .022f), .031f),
                (new Vector3(.005f, -.713f, .033f), .041f));
            mesh.Tube(Vector3.forward, (new Vector3(-.039f, -.416f, -.001f), .026f),
                (new Vector3(-.054f, -.548f, -.011f), .017f),
                (new Vector3(-.039f, -.721f, .03f), .025f));
            mesh.Ellipsoid(new Vector3(0f, -.747f, .049f), new Vector3(.058f, .044f, .092f));
            for (int i = 0; i < 5; i++)
            {
                float x = .059f - i * .026f;
                mesh.Tube(Vector3.up, (new Vector3(x * .55f, -.749f, .084f), .017f),
                    (new Vector3(x, -.756f, .151f), .015f),
                    (new Vector3(x * 1.08f, -.764f, .206f - i * .014f), .011f));
            }
        }

        private sealed class BoneGeometry
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<int> triangles = new();

            public Mesh Create(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }

            public void Tube(Vector3 up, params (Vector3 Point, float Radius)[] path)
            {
                const int sides = 8;
                int start = vertices.Count;
                for (int row = 0; row < path.Length; row++)
                {
                    var (point, radius) = path[row];
                    var tangent = (path[Mathf.Min(row + 1, path.Length - 1)].Point -
                        path[Mathf.Max(row - 1, 0)].Point).normalized;
                    var x = Vector3.Cross(up, tangent).normalized;
                    var y = Vector3.Cross(tangent, x);
                    for (int i = 0; i < sides; i++)
                    {
                        float angle = 2f * Mathf.PI * i / sides;
                        vertices.Add(point + radius * (Mathf.Cos(angle) * x + Mathf.Sin(angle) * y));
                    }
                }
                ConnectRings(start, path.Length, sides, path[0].Point, path[^1].Point);
            }

            public void Ellipsoid(Vector3 center, Vector3 radii, int rows = 7, int sides = 10)
            {
                var rings = new (float Y, float Width, float Depth, float Z)[rows];
                for (int row = 0; row < rows; row++)
                {
                    float angle = Mathf.Lerp(-1.535f, 1.535f, row / (rows - 1f));
                    rings[row] = (center.y + Mathf.Sin(angle) * radii.y,
                        Mathf.Cos(angle) * radii.x, Mathf.Cos(angle) * radii.z, center.z);
                }
                Lathed(rings, sides, point => point + Vector3.right * center.x, center.x);
            }

            public void Lathed((float Y, float Width, float Depth, float Z)[] rings, int sides,
                Func<Vector3, Vector3> shape, float centerX = 0f)
            {
                int start = vertices.Count;
                foreach (var ring in rings)
                    for (int i = 0; i < sides; i++)
                    {
                        float angle = 2f * Mathf.PI * i / sides;
                        vertices.Add(shape(new Vector3(Mathf.Sin(angle) * ring.Width,
                            ring.Y, ring.Z + Mathf.Cos(angle) * ring.Depth)));
                    }
                ConnectRings(start, rings.Length, sides,
                    new Vector3(centerX, rings[0].Y, rings[0].Z), new Vector3(centerX, rings[^1].Y, rings[^1].Z));
            }

            private void ConnectRings(int start, int rows, int sides, Vector3 bottom, Vector3 top)
            {
                int bottomCenter = vertices.Count;
                vertices.Add(bottom);
                int topCenter = vertices.Count;
                vertices.Add(top);
                int lastRing = start + (rows - 1) * sides;
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    triangles.AddRange(new[] { bottomCenter, start + next, start + i, topCenter, lastRing + i, lastRing + next });
                    for (int row = 0; row < rows - 1; row++)
                    {
                        int first = start + row * sides;
                        int a = first + i, b = first + next;
                        triangles.AddRange(new[] { a, b, b + sides, a, b + sides, a + sides });
                    }
                }
            }
        }
    }
}
