using System;
using System.Linq;
using FirefighterVR.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEngine;

namespace FirefighterVR.EditorTools
{
    public static class CalloutAssetSetup
    {
        private const string Root = "Assets/_Project/Callout/";

        [MenuItem("Last Dispatch/Подключить материалы Last Callout")]
        public static void Connect()
        {
            var scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath);
            var root = UnityEngine.Object.FindAnyObjectByType<SceneAutoInitializer>();
            var obj = new SerializedObject(root);
            var pack = obj.FindProperty("callout");
            Set(pack, "catalog", "FinalLayout/MissionCatalog.json");
            SetArray(pack, "streams", "Models/FX_WaterStream.glb", "Models/FX_PowderCloud.glb", "Models/FX_FoamStream.glb");

            var art = obj.FindProperty("interfaceArt");
            Set(art, "AppIcon", "UI/App_Icon.png");
            Set(art, "Check", "UI/Icon_check.png");
            Set(art, "Exit", "UI/Icon_arrow.png");
            Set(art, "Fire", "UI/Icon_fire.png");
            Set(art, "Warning", "UI/Icon_warn.png");
            Set(art, "Bolt", "UI/Icon_bolt.png");
            Set(art, "Foam", "UI/Icon_foam.png");
            Set(art, "Liquid", "UI/Icon_liquid.png");
            Set(art, "Powder", "UI/Icon_powder.png");
            Set(art, "Radio", "UI/Icon_radio.png");
            Set(art, "ButtonDefault", "UI/Button_default.png");
            Set(art, "ButtonFocus", "UI/Button_focus.png");
            Set(art, "ButtonDisabled", "UI/Button_disabled.png");
            obj.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            PlayerSettings.SetIcons(NamedBuildTarget.Standalone,
                Enumerable.Repeat(AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "UI/App_Icon.png"),
                    PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any).Length).ToArray(), IconKind.Any);
            AssetDatabase.SaveAssets();

            foreach (var path in new[] { "Levels/S01.glb", "Models/Teammate.glb", "Models/EQ_FOAM_AB.glb" })
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + path);
                var animation = model.GetComponentInChildren<Animation>();
                Debug.Log("[Callout] " + path + " clips: " + (animation == null ? "none"
                    : string.Join(", ", animation.Cast<AnimationState>().Select(clip => clip.name))));
            }
        }

        private static void Set(SerializedProperty target, string field, string path) =>
            target.FindPropertyRelative(field).objectReferenceValue = Load(path);

        private static void SetArray(SerializedProperty target, string field, params string[] paths)
        {
            var property = target.FindPropertyRelative(field);
            property.arraySize = paths.Length;
            for (int i = 0; i < paths.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = Load(paths[i]);
        }

        private static UnityEngine.Object Load(string path)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(Root + path);
            if (asset == null) throw new InvalidOperationException("Missing Callout asset: " + path);
            return asset;
        }
    }
}

