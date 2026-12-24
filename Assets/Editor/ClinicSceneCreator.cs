#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using FirstDay.Clinic;
using FirstDay.UI;

namespace FirstDay.EditorTools
{
    public static class ClinicSceneCreator
    {
        private const string ClinicPath = "Assets/Scenes/ClinicPrototype.unity";
        private const string MenuPath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Первая смена/Создать сцены проекта")]
        [MenuItem("Первая смена/Создать сцену клиники")]
        public static void CreateProjectScenes()
        {
            var clinic = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var clinicRoot = new GameObject("Клиника — прототип");
            clinicRoot.AddComponent<ClinicPrototypeBootstrap>();
            EditorSceneManager.SaveScene(clinic, ClinicPath);

            var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var menuRoot = new GameObject("Главное меню — запуск");
            menuRoot.AddComponent<MainMenuBootstrap>();
            EditorSceneManager.SaveScene(menu, MenuPath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(ClinicPath, true)
            };

            EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
            Selection.activeGameObject = GameObject.Find("Главное меню — запуск");
            Debug.Log("Созданы MainMenu и ClinicPrototype. Главное меню установлено первой сценой Build Settings.");
        }
    }
}
#endif
