#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using FirstDay.Clinic;

namespace FirstDay.EditorTools
{
    public static class ClinicSceneCreator
    {
        [MenuItem("Первая смена/Создать сцену клиники")]
        public static void CreateClinicScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Клиника — прототип");
            root.AddComponent<ClinicPrototypeBootstrap>();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/ClinicPrototype.unity");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/ClinicPrototype.unity", true)
            };
            Selection.activeGameObject = root;
            Debug.Log("Сцена клиники создана. Нажмите Play для запуска прототипа.");
        }
    }
}
#endif
