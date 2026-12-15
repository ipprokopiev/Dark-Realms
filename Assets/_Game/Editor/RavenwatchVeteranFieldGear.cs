using UnityEditor;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        private static void FitVeteranFieldGear(Transform rig, GearAppearance appearance)
        {
            if (rig.Find("Veteran field mantle"))
                return;
            var mantle = Group("Veteran field mantle", rig, Vector3.zero);
            var cloth = MaterialAt("Veteran Charcoal Wool", "#29272b");
            var facing = MaterialAt("Veteran Mantle Facing", "#51483c");
            var bronze = HeroMetal("Veteran Tarnished Bronze", "#ac8450", .32f);
            var coat = MaterialAt("Veteran Indigo Twill", "#405369");
            var braid = MaterialAt("Veteran Aged Stitch", "#8d795f");
            var folds = CreatureMesh("Veteran Draped Field Mantle", geometry => geometry.Lathed(new (float, float, float, float)[]
            {
                (1.025f,.38f,.20f,-.062f), (1.15f,.41f,.24f,-.042f),
                (1.29f,.42f,.25f,-.017f), (1.39f,.39f,.24f,.004f),
                (1.47f,.29f,.172f,.017f), (1.52f,.14f,.105f,.019f)
            }, 33, point =>
            {
                float drop = Mathf.Clamp01((1.51f - point.y) / .48f);
                float front = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.06f, .20f, point.z));
                point.y += drop * (front * .30f + Mathf.Max(0, point.x) * .28f);
                point.z += Mathf.Cos(point.x * 23f + point.y * 13f) * .021f * drop;
                return point;
            }), HeroMeshes);
            MeshPart("Asymmetric wool mantle", mantle, Vector3.zero, Vector3.one, folds, cloth);
            Bar("Mantle front braid", mantle, new Vector3(-.25f, 1.37f, .18f),
                new Vector3(.175f, 1.38f, .225f), .023f, facing);
            var clasp = Part("Bronze raven clasp", mantle, new Vector3(.144f, 1.39f, .246f),
                new Vector3(.096f, .096f, .026f), bronze, PrimitiveType.Sphere);
            clasp.transform.localRotation = Quaternion.Euler(0, 13, 0);
            var emblem = Ornament();
            MeshPart("Clasp inset", mantle, new Vector3(.142f, 1.393f, .265f), new Vector3(.048f, .045f, .015f), emblem, facing);

            var skirtPanel = PanelMesh("Veteran Long Split Coat", new[]
            {
                new Vector2(-.49f,.5f), new Vector2(.42f,.5f), new Vector2(.52f,-.38f),
                new Vector2(.20f,-.5f), new Vector2(-.45f,-.48f)
            });
            foreach (Transform limb in rig)
            {
                var trousers = limb.Find("Veteran tailored trousers");
                if (!trousers)
                    continue;
                var old = trousers.Find("Split indigo coat skirt");
                old.gameObject.SetActive(false);
                trousers.Find("Coat skirt hem").gameObject.SetActive(false);
                float side = Mathf.Sign(limb.localPosition.x);
                var panel = Group("Veteran long coat panel", trousers, new Vector3(side * .015f, -.205f, .12f));
                panel.localRotation = Quaternion.Euler(-9, side * 12f, side * 5f);
                MeshPart("Bound split coat skirt", panel, Vector3.zero, new Vector3(.258f, .50f, .19f), skirtPanel, coat);
                Bar("Worn coat hem", panel, new Vector3(-.094f, -.228f, .022f),
                    new Vector3(.085f, -.218f, .026f), .013f, braid);
                for (int seam = 0; seam < 3; seam++)
                {
                    float x = -.063f + seam * .063f;
                    Bar("Vertical quilting", panel, new Vector3(x, .164f, .04f),
                        new Vector3(x + side * .017f, -.193f, .044f), .009f, facing);
                }
            }

            var head = rig.Find("Warrior uncovered head");
            foreach (Transform part in head)
            {
                if (part.name == "Eye")
                    part.localScale = Vector3.Scale(part.localScale, new Vector3(.91f, .65f, 1));
                else if (part.name == "Swept hair lock")
                    part.localScale = Vector3.Scale(part.localScale, new Vector3(.90f, .70f, 1));
            }
            appearance.ConfigureVeteranMantle(mantle.gameObject);
            EditorUtility.SetDirty(appearance);
        }
    }
}
