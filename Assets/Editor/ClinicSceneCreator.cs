#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using FirstDay.Clinic;
using FirstDay.UI;
using FirstDay.Shifts;

namespace FirstDay.EditorTools
{
    public static class ClinicSceneCreator
    {
        private const string ClinicPath = "Assets/Scenes/ClinicPrototype.unity";
        private const string MenuPath = "Assets/Scenes/MainMenu.unity";
        private const string TrainingPath = "Assets/Scenes/ProfessionTraining.unity";
        private const string UrbanPath = "Assets/Scenes/UrbanDistrict.unity";

        [MenuItem("Первая смена/Создать сцены проекта")]
        [MenuItem("Первая смена/Создать сцену клиники")]
        public static void CreateProjectScenes()
        {
            var clinic = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var clinicRoot = new GameObject("Клиника — прототип");
            clinicRoot.AddComponent<ClinicPrototypeBootstrap>();
            EditorSceneManager.SaveScene(clinic, ClinicPath);

            var training = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var trainingRoot = new GameObject("Учебный центр профессий");
            var trainingBootstrap = trainingRoot.AddComponent<ProfessionTrainingBootstrap>();
            var scenarioAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/mvp_shift_scenarios.json");
            var serializedBootstrap = new SerializedObject(trainingBootstrap);
            serializedBootstrap.FindProperty("scenarioDatabase").objectReferenceValue = scenarioAsset;
            serializedBootstrap.ApplyModifiedPropertiesWithoutUndo();
            if (scenarioAsset == null)
                Debug.LogError("Не найден Assets/Data/mvp_shift_scenarios.json. Тренажёр не сможет загрузить сценарии.");
            EditorSceneManager.SaveScene(training, TrainingPath);

            var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var menuRoot = new GameObject("Главное меню — запуск");
            menuRoot.AddComponent<MainMenuBootstrap>();
            EditorSceneManager.SaveScene(menu, MenuPath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(ClinicPath, true),
                new EditorBuildSettingsScene(TrainingPath, true),
                new EditorBuildSettingsScene(UrbanPath, true)
            };

            EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
            Selection.activeGameObject = GameObject.Find("Главное меню — запуск");
            Debug.Log("Созданы MainMenu, ClinicPrototype и ProfessionTraining; UrbanDistrict включён в Build Settings. Главное меню установлено первой сценой Build Settings.");
        }
    }
}
#endif
