#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace EchoIslands.EditorTools
{
    public static class WorldVariantMenu
    {
        [MenuItem("Подземелья Междумирья/Уровень 1/Открыть Main (L1)")]
        static void OpenMain()
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            if (scene.IsValid())
                Selection.activeGameObject = GameObject.Find("Level_1");
        }

        [MenuItem("Подземелья Междумирья/Мир/Выбранное: Свет")]
        static void Light() => Apply(EchoIslands.WorldPresence.Light);

        [MenuItem("Подземелья Междумирья/Мир/Выбранное: Тьма")]
        static void Dark() => Apply(EchoIslands.WorldPresence.Dark);

        [MenuItem("Подземелья Междумирья/Мир/Выбранное: Оба")]
        static void Both() => Apply(EchoIslands.WorldPresence.Both);

        [MenuItem("Подземелья Междумирья/Мир/Добавить World Variant")]
        static void Add()
        {
            foreach (var go in Selection.gameObjects)
            {
                var component = go.GetComponent<EchoIslands.WorldVariant>();
                if (component == null)
                    component = Undo.AddComponent<EchoIslands.WorldVariant>(go);
                component.presence = EchoIslands.WorldPresence.Both;
                EditorUtility.SetDirty(component);
            }
        }

        static void Apply(EchoIslands.WorldPresence presence)
        {
            foreach (var go in Selection.gameObjects)
            {
                var component = go.GetComponent<EchoIslands.WorldVariant>();
                if (component == null)
                    component = Undo.AddComponent<EchoIslands.WorldVariant>(go);
                Undo.RecordObject(component, "Set World Variant");
                component.presence = presence;
                EditorUtility.SetDirty(component);
            }
        }
    }
}
#endif
