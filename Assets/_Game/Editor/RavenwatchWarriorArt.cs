using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        public static void RefineWarriorArt()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var actor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
            var rig = actor.transform.Find("Pose");
            DetailWarrior(rig, rig.Find("Warrior uncovered head"));
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The warrior art could not be saved.");
        }

        private static void DetailWarrior(Transform rig, Transform head)
        {
            if (head.Find("Veteran face details"))
                return;
            var face = head.Find("Sculpted face");
            var mesh = CreatureMesh("Ravenwatch Veteran Head", geometry => geometry.Lathed(new (float, float, float, float)[]
            {
                (-.048f, .072f, .075f, .038f), (-.025f, .116f, .106f, .032f),
                (.018f, .143f, .120f, .026f), (.066f, .158f, .126f, .018f),
                (.121f, .168f, .133f, .012f), (.162f, .164f, .137f, .007f),
                (.202f, .162f, .140f, -.004f), (.243f, .155f, .133f, -.015f),
                (.279f, .133f, .118f, -.024f), (.311f, .089f, .089f, -.031f),
                (.331f, .027f, .038f, -.035f)
            }, 32, point => new Vector3(point.x * (point.x < 0 ? 1.012f : .988f), point.y, point.z)), HeroMeshes);
            face.GetComponent<MeshFilter>().sharedMesh = mesh;
            var hair = MaterialAt("Veilmarked Dark Hair", "#392820");
            var streak = MaterialAt("Veteran Grey Brown", "#82705c");
            var beard = MaterialAt("Veteran Beard", "#49362e");
            var scar = MaterialAt("Veteran Healed Scar", "#cf9c88");
            var wolfWool = MaterialAt("Veteran Indigo Twill", "#405369");
            var binding = MaterialAt("Veteran Twill Binding", "#6a8394");
            var details = Group("Veteran face details", head, Vector3.zero);

            var oldBeard = head.Find("Short beard");
            if (oldBeard)
                oldBeard.gameObject.SetActive(false);
            MeshPart("Squared beard", details, Vector3.zero, Vector3.one,
                CreatureMesh("Veteran Beard Mesh", geometry => geometry.Lathed(new (float, float, float, float)[]
                {
                    (-.065f, .054f, .051f, .072f), (-.046f, .101f, .082f, .073f),
                    (-.015f, .127f, .112f, .058f), (.023f, .144f, .111f, .054f),
                    (.063f, .122f, .083f, .038f)
                }, 24, point => point), HeroMeshes), beard);
            for (int side = -1; side <= 1; side += 2)
            {
                Bar("Tapered sideburn", details, new Vector3(side * .151f, .162f, .064f),
                    new Vector3(side * .142f, .051f, .101f), .031f, hair);
                for (int lockIndex = 0; lockIndex < 4; lockIndex++)
                {
                    float x = side * (.086f + .019f * lockIndex);
                    Bar("Temple hair strand", details, new Vector3(x, .271f - .008f * lockIndex, .104f),
                        new Vector3(x - side * .023f, .289f - .008f * lockIndex, .048f), .012f,
                        lockIndex % 2 == 0 ? streak : hair);
                }
                for (int tuft = 0; tuft < 3; tuft++)
                    Bar("Beard strand", details, new Vector3(side * (.028f + tuft * .026f), .029f, .164f - .01f * tuft),
                        new Vector3(side * (.024f + tuft * .023f), -.025f, .177f - .014f * tuft), .009f,
                        tuft == 2 ? streak : hair);
            }
            Bar("Broken brow scar", details, new Vector3(-.109f, .238f, .13f),
                new Vector3(-.08f, .199f, .164f), .011f, scar);

            foreach (Transform limb in rig)
            {
                if (limb.name != "Arm pivot")
                    continue;
                var shoulder = Group("Warrior padded shoulder", limb, Vector3.zero);
                float side = Mathf.Sign(limb.localPosition.x);
                Part("Indigo shoulder cap", shoulder, new Vector3(side * .03f, -.045f, .033f),
                    new Vector3(.35f, .26f, .39f), wolfWool, PrimitiveType.Sphere);
                for (int i = 0; i < 4; i++)
                {
                    float z = -.078f + i * .075f;
                    Bar("Shoulder quilting", shoulder, new Vector3(side * .11f, .036f, z),
                        new Vector3(side * .172f, -.068f, z), .017f, binding);
                }
            }
        }
    }
}
