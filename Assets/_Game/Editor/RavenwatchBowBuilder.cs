using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DarkRealms.Editor
{
    public static partial class RavenwatchSceneBuilder
    {
        public static void AddHuntingBow()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            RegisterHuntingBow(UnityEngine.Object.FindAnyObjectByType<WorldJourney>());
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The hunting bow could not be saved.");
        }

        private static void RegisterHuntingBow(WorldJourney world)
        {
            const string title = "Ravenwatch Hunting Bow";
            var wood = MaterialAt("Camp Wood", "#574135");
            var linen = MaterialAt("Camp Canvas", "#766d50");
            var bow = CreateItem("ravenwatch_hunting_bow", title, EquipmentSlot.Weapon,
                new Vector2Int(1, 3), new ItemBonuses { Damage = 8 }, wood, Vector3.one);
            string path = EquipmentPrefabs + "/" + title + ".prefab";
            var model = AssetDatabase.LoadAssetAtPath<EquipmentModel>(path);
            if (!model)
            {
                var grip = new GameObject(title).transform;
                var center = Vector3.zero;
                foreach (float side in new[] { -1f, 1f })
                {
                    var elbow = new Vector3(0, side * .34f, -.11f);
                    var tip = new Vector3(0, side * .62f, .12f);
                    CreatureRod("Bow limb", grip, center, elbow, .066f, wood);
                    CreatureRod("Recurved tip", grip, elbow, tip, .043f, wood);
                }
                CreatureRod("Bowstring", grip, new Vector3(0, -.62f, .12f), new Vector3(0, .62f, .12f), .015f, linen);
                model = SaveEquipmentPrefab(grip, path, Array.Empty<MeshRenderer>(), Array.Empty<GameObject>());
            }
            var item = new SerializedObject(bow);
            Field(item, nameof(ItemDefinition.BowRange)).floatValue = 9f;
            Field(item, nameof(ItemDefinition.Model)).objectReferenceValue = model;
            string portraitPath = MerchantPortraits + "/" + title + ".png";
            var portrait = AssetDatabase.LoadAssetAtPath<Texture2D>(portraitPath);
            if (!portrait && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                portrait = RenderMerchantPortrait(bow, model, portraitPath);
            Field(item, nameof(ItemDefinition.Portrait)).objectReferenceValue = portrait;
            item.ApplyModifiedPropertiesWithoutUndo();

            var sceneData = new SerializedObject(world);
            var catalog = sceneData.FindProperty("items");
            for (int i = 0; i < catalog.arraySize; i++)
                if (catalog.GetArrayElementAtIndex(i).objectReferenceValue == bow)
                    return;
            catalog.GetArrayElementAtIndex(catalog.arraySize++).objectReferenceValue = bow;
            sceneData.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
