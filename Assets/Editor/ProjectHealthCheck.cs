#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace FirstDay.EditorTools
{
    public static class ProjectHealthCheck
    {
        private const string ProfessionsPath = "Assets/Data/professions.json";
        private const string ScenariosPath = "Assets/Data/mvp_shift_scenarios.json";
        private const string ManifestPath = "Packages/manifest.json";
        private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string ClinicScenePath = "Assets/Scenes/ClinicPrototype.unity";

        [Serializable] private sealed class JsonHeader { public int schemaVersion; }

        [MenuItem("Первая смена/Проверить проект")]
        public static void Run()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            CheckFile(ProfessionsPath, errors);
            CheckFile(ScenariosPath, errors);
            CheckFile(ManifestPath, errors);
            CheckFile("Assets/Scripts/UI/MainMenuBootstrap.cs", errors);
            CheckFile("Assets/Scripts/Clinic/ClinicPrototypeBootstrap.cs", errors);

            CheckJsonHeader(ProfessionsPath, errors);
            CheckJsonHeader(ScenariosPath, errors);
            CheckCatalogCounts(errors);
            CheckPackage(ManifestPath, "com.unity.render-pipelines.universal", "17.0.4", errors);
            CheckPackage(ManifestPath, "com.unity.inputsystem", "1.11.2", errors);

            bool menuExists = File.Exists(MenuScenePath);
            bool clinicExists = File.Exists(ClinicScenePath);
            if (!menuExists || !clinicExists)
                warnings.Add("Сцены ещё не созданы. Выбери «Первая смена → Создать сцены проекта».");

            bool menuInBuild = IsSceneInBuild(MenuScenePath);
            bool clinicInBuild = IsSceneInBuild(ClinicScenePath);
            if (menuExists && !menuInBuild) warnings.Add("MainMenu.unity отсутствует в Build Settings.");
            if (clinicExists && !clinicInBuild) warnings.Add("ClinicPrototype.unity отсутствует в Build Settings.");
            if (menuInBuild && clinicInBuild && EditorBuildSettings.scenes.Length > 0 &&
                EditorBuildSettings.scenes[0].path != MenuScenePath)
                warnings.Add("MainMenu.unity должна стоять первой сценой в Build Settings.");

            if (errors.Count == 0)
                Debug.Log("Проверка проекта: критических ошибок структуры не найдено.");
            else
                Debug.LogError("Проверка проекта: найдено ошибок — " + errors.Count + ".");

            for (int i = 0; i < errors.Count; i++) Debug.LogError(errors[i]);
            for (int i = 0; i < warnings.Count; i++) Debug.LogWarning(warnings[i]);
            Debug.Log("Итог проверки: ошибок " + errors.Count + ", предупреждений " + warnings.Count +
                ". Это статическая проверка файлов, не компиляция Unity и не тест Android.");
        }

        private static void CheckFile(string path, List<string> errors)
        {
            if (!File.Exists(path)) errors.Add("Не найден файл: " + path);
        }

        private static void CheckJsonHeader(string path, List<string> errors)
        {
            if (!File.Exists(path)) return;
            try
            {
                var header = JsonUtility.FromJson<JsonHeader>(File.ReadAllText(path));
                if (header == null || header.schemaVersion != 1)
                    errors.Add("Некорректная версия JSON-схемы в " + path + " (ожидается schemaVersion=1).");
            }
            catch (Exception exception)
            {
                errors.Add("Не удалось прочитать JSON " + path + ": " + exception.Message);
            }
        }

        private static void CheckCatalogCounts(List<string> errors)
        {
            if (File.Exists(ProfessionsPath))
            {
                string json = File.ReadAllText(ProfessionsPath);
                int professionEntries = Regex.Matches(json, "\\\\[\\\\s*\\\\n\\\\s*\\\\\\\"").Count;
                if (professionEntries != 50)
                    errors.Add("В каталоге ожидается 50 профессий; найдено записей: " + professionEntries + ".");
            }
            if (File.Exists(ScenariosPath))
            {
                string json = File.ReadAllText(ScenariosPath);
                int scenarioEntries = Regex.Matches(json, "\\\"id\\\"\\\\s*:").Count;
                if (scenarioEntries != 5)
                    errors.Add("В MVP-сценариях ожидается ровно 5 профессий; найдено: " + scenarioEntries + ".");
            }
        }

        private static void CheckPackage(string path, string packageName, string version, List<string> errors)
        {
            if (!File.Exists(path)) return;
            string json = File.ReadAllText(path);
            if (!json.Contains("\"" + packageName + "\"") || !json.Contains("\"" + version + "\""))
                errors.Add("Проверь пакет " + packageName + " версии " + version + " в " + path + ".");
        }

        private static bool IsSceneInBuild(string path)
        {
            var scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
                if (scenes[i].enabled && scenes[i].path == path) return true;
            return false;
        }
    }
}
#endif
