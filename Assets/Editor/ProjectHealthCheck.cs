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
        private const string CareerPath = "Assets/Scripts/Career/CareerProgression.cs";
        private const string MenuScriptPath = "Assets/Scripts/UI/MainMenuBootstrap.cs";
        private const string ClinicScriptPath = "Assets/Scripts/Clinic/ClinicPrototypeBootstrap.cs";
        private const string TrainingScriptPath = "Assets/Scripts/Shifts/ProfessionTrainingBootstrap.cs";
        private const string RunnerScriptPath = "Assets/Scripts/Shifts/ProfessionShiftRunner.cs";
        private const string WorkspaceScriptPath = "Assets/Scripts/Shifts/ProfessionWorkspaceBuilder.cs";
        private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string ClinicScenePath = "Assets/Scenes/ClinicPrototype.unity";
        private const string TrainingScenePath = "Assets/Scenes/ProfessionTraining.unity";

        [Serializable] private sealed class JsonHeader { public int schemaVersion; }
        [Serializable] private sealed class ScenarioDatabase
        {
            public int schemaVersion;
            public ScenarioProfession[] professions;
        }
        [Serializable] private sealed class ScenarioProfession
        {
            public string id;
            public ScenarioTask[] tasks;
        }
        [Serializable] private sealed class ScenarioTask
        {
            public string type;
        }

        [MenuItem("Первая смена/Проверить проект")]
        public static void Run()
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            string[] requiredFiles =
            {
                ProfessionsPath, ScenariosPath, ManifestPath, CareerPath,
                MenuScriptPath, ClinicScriptPath, TrainingScriptPath,
                RunnerScriptPath, WorkspaceScriptPath,
                "Assets/Scripts/Shifts/WorkplaceInteractionTarget.cs",
                "Assets/Scripts/Shifts/WorkplaceInteractionTarget.cs.meta",
                "Assets/Scripts/Shifts/WorkplaceActionTarget.cs",
                "Assets/Scripts/Shifts/WorkplaceActionTarget.cs.meta",
                "Assets/Scripts/Shifts/WorkplaceDragDropTask.cs",
                "Assets/Scripts/Shifts/WorkplaceDragDropTask.cs.meta",
                "Assets/Scripts/Player/VirtualJoystick.cs",
                "Assets/Scripts/Player/TouchCameraLook.cs",
                "Assets/Scripts/Player/ThirdPersonPlayer.cs",
                MenuScenePath, ClinicScenePath, TrainingScenePath,
                "ProjectSettings/EditorBuildSettings.asset"
            };

            for (int i = 0; i < requiredFiles.Length; i++)
                CheckFile(requiredFiles[i], errors);

            CheckJsonHeader(ProfessionsPath, errors);
            CheckJsonHeader(ScenariosPath, errors);
            CheckCatalogCounts(errors);
            CheckPackage(ManifestPath, "com.unity.render-pipelines.universal", "17.0.4", errors);
            CheckPackage(ManifestPath, "com.unity.inputsystem", "1.11.2", errors);
            CheckCareerProgression(errors);
            CheckAchievements(errors);
            CheckShiftQuality(errors);
            CheckTrainingTaskCoverage(errors);
            CheckWorkplaceInteraction(errors);
            CheckExpandedProfessionWorkplaces(errors);
            CheckWorkplaceNpcs(errors);
            CheckWorkplaceCarryAndNpcHints(errors);

            bool menuInBuild = IsSceneInBuild(MenuScenePath);
            bool clinicInBuild = IsSceneInBuild(ClinicScenePath);
            bool trainingInBuild = IsSceneInBuild(TrainingScenePath);

            if (!menuInBuild) warnings.Add("MainMenu.unity отсутствует в Build Settings.");
            if (!clinicInBuild) warnings.Add("ClinicPrototype.unity отсутствует в Build Settings.");
            if (!trainingInBuild) warnings.Add("ProfessionTraining.unity отсутствует в Build Settings.");

            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0 || scenes[0].path != MenuScenePath || !scenes[0].enabled)
                warnings.Add("MainMenu.unity должна стоять первой включённой сценой в Build Settings.");

            CheckSceneStructure(MenuScenePath, errors);
            CheckSceneStructure(ClinicScenePath, errors);
            CheckSceneStructure(TrainingScenePath, errors);
            CheckSceneScriptReference(MenuScenePath, MenuScriptPath, errors);
            CheckSceneScriptReference(ClinicScenePath, ClinicScriptPath, errors);
            CheckSceneScriptReference(TrainingScenePath, TrainingScriptPath, errors);
            CheckTrainingScenarioReference(errors);

            if (errors.Count == 0)
                Debug.Log("Проверка проекта: критических ошибок структуры не найдено.");
            else
                Debug.LogError("Проверка проекта: найдено ошибок — " + errors.Count + ".");

            for (int i = 0; i < errors.Count; i++) Debug.LogError(errors[i]);
            for (int i = 0; i < warnings.Count; i++) Debug.LogWarning(warnings[i]);

            Debug.Log("Итог проверки: ошибок " + errors.Count + ", предупреждений " + warnings.Count +
                ". Это статическая проверка файлов и ссылок, не компиляция Unity, не Play Mode и не тест Android.");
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
                JsonHeader header = JsonUtility.FromJson<JsonHeader>(File.ReadAllText(path));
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
                int professionEntries = Regex.Matches(json, @"(?m)^        \[$").Count;
                if (professionEntries != 50)
                    errors.Add("В каталоге ожидается 50 профессий; найдено записей: " + professionEntries + ".");
            }

            if (!File.Exists(ScenariosPath)) return;

            try
            {
                ScenarioDatabase database = JsonUtility.FromJson<ScenarioDatabase>(File.ReadAllText(ScenariosPath));
                int count = database == null || database.professions == null ? 0 : database.professions.Length;
                if (count != 15)
                    errors.Add("В учебных сценариях ожидается 15 профессий; найдено: " + count + ".");

                if (database == null || database.professions == null) return;
                for (int i = 0; i < database.professions.Length; i++)
                {
                    ScenarioProfession profession = database.professions[i];
                    if (profession == null || profession.tasks == null || profession.tasks.Length != 3)
                        errors.Add("Профессия " + (profession == null ? "(null)" : profession.id) +
                            " должна содержать ровно 3 задачи.");
                }
            }
            catch (Exception exception)
            {
                errors.Add("Не удалось проверить состав MVP-сценариев: " + exception.Message);
            }
        }

        private static void CheckTrainingTaskCoverage(List<string> errors)
        {
            if (!File.Exists(ScenariosPath) || !File.Exists(TrainingScriptPath)) return;

            try
            {
                ScenarioDatabase database = JsonUtility.FromJson<ScenarioDatabase>(File.ReadAllText(ScenariosPath));
                string trainingCode = File.ReadAllText(TrainingScriptPath);
                if (database == null || database.professions == null) return;

                for (int i = 0; i < database.professions.Length; i++)
                {
                    ScenarioProfession profession = database.professions[i];
                    if (profession == null || profession.id == "doctor" || profession.tasks == null) continue;

                    for (int taskIndex = 0; taskIndex < profession.tasks.Length; taskIndex++)
                    {
                        ScenarioTask task = profession.tasks[taskIndex];
                        if (task == null || string.IsNullOrEmpty(task.type)) continue;

                        string caseToken = "case \"" + task.type + "\"";
                        if (!trainingCode.Contains(caseToken))
                            errors.Add("Для задания '" + task.type + "' профессии '" + profession.id +
                                "' не найдена мини-игра в ProfessionTrainingBootstrap.BuildPuzzle.");
                    }
                }
            }
            catch (Exception exception)
            {
                errors.Add("Не удалось проверить игровые типы заданий: " + exception.Message);
            }
        }

        private static void CheckExpandedProfessionWorkplaces(List<string> errors)
        {
            if (!File.Exists(ScenariosPath) || !File.Exists(WorkspaceScriptPath) ||
                !File.Exists(TrainingScriptPath)) return;
            string scenario = File.ReadAllText(ScenariosPath);
            string workspace = File.ReadAllText(WorkspaceScriptPath);
            string selection = File.ReadAllText(TrainingScriptPath);
            string[] ids = { "nurse", "architect", "pharmacist", "chef", "photographer", "accountant", "graphic_designer", "lab_technician", "biologist", "video_editor" };
            string[] builders = { "BuildNurseWorkplace", "BuildArchitectWorkplace", "BuildPharmacistWorkplace", "BuildChefWorkplace", "BuildPhotographerWorkplace", "BuildAccountantWorkplace", "BuildGraphicDesignerWorkplace", "BuildLabTechnicianWorkplace", "BuildBiologistWorkplace", "BuildVideoEditorWorkplace" };
            string[] names = { "Медсестра", "Архитектор", "Фармацевт", "Повар", "Фотограф", "Бухгалтер", "Графический дизайнер", "Лаборант", "Биолог", "Видеомонтажёр" };
            for (int i = 0; i < ids.Length; i++)
            {
                if (!scenario.Contains("\"id\": \"" + ids[i] + "\""))
                    errors.Add("Нет сценария новой профессии: " + ids[i]);
                if (!workspace.Contains("case \"" + ids[i] + "\"") || !workspace.Contains(builders[i]))
                    errors.Add("Нет отдельного 3D-рабочего места для профессии: " + ids[i]);
                if (!selection.Contains("\"" + ids[i] + "\""))
                    errors.Add("Нет карточки выбора профессии: " + names[i]);
                if (!workspace.Contains("case \"" + ids[i] + "\"") ||
                    !workspace.Contains("taskTypes = new[]"))
                    errors.Add("Не настроены станции заданий профессии: " + ids[i]);
                if (!workspace.Contains("professionId == \"" + ids[i] + "\""))
                    errors.Add("Для профессии не найден отдельный NPC на рабочем месте: " + ids[i]);
            }
        }

        private static void CheckWorkplaceInteraction(List<string> errors)
        {
            if (!File.Exists(WorkspaceScriptPath) || !File.Exists(TrainingScriptPath)) return;

            string workspaceCode = File.ReadAllText(WorkspaceScriptPath);
            string trainingCode = File.ReadAllText(TrainingScriptPath);
            string targetPath = "Assets/Scripts/Shifts/WorkplaceInteractionTarget.cs";
            if (!File.Exists(targetPath))
            {
                errors.Add("Не найден компонент WorkplaceInteractionTarget.");
                return;
            }

            string targetCode = File.ReadAllText(targetPath);
            if (!workspaceCode.Contains("public bool TryInteract") ||
                !workspaceCode.Contains("public bool TryUseCurrentTask") ||
                !workspaceCode.Contains("ViewportPointToRay") ||
                !workspaceCode.Contains("AddComponent<WorkplaceInteractionTarget>") ||
                !workspaceCode.Contains("AddComponent<WorkplaceActionTarget>"))
                errors.Add("В ProfessionWorkspaceBuilder отсутствует рабочая система 3D-взаимодействия.");

            if (!trainingCode.Contains("CreateProfessionScroll") ||
                !trainingCode.Contains("ScrollRect") ||
                !trainingCode.Contains("GridLayoutGroup") ||
                !trainingCode.Contains("Mask"))
                errors.Add("Список профессий должен поддерживать прокрутку и сетку карточек.");

            if (!workspaceCode.Contains("CreateTaskStations") ||
                !workspaceCode.Contains("taskStations.TryGetValue") ||
                !workspaceCode.Contains("station.SetActive(false)") ||
                !workspaceCode.Contains("Vector3.Distance(player.position") ||
                !workspaceCode.Contains("CreateRoomCollider") ||
                !workspaceCode.Contains("Коллайдер рабочего стола") ||
                !workspaceCode.Contains("Коллайдер учебного верстака") ||
                !workspaceCode.Contains("Коллайдер тележки") ||
                !workspaceCode.Contains("Коллайдер стойки кофейни"))
                errors.Add("Не найдена система отдельных станций, границ помещения и проверки близости игрока.");

            string[] stationTaskTypes =
            {
                "logic_debug", "flowchart_build", "test_checklist",
                "read_diagram", "safe_circuit_assembly", "diagnostics",
                "parcel_sort", "route_planning", "load_cart",
                "customer_dialogue", "recipe_sequence", "order_delivery",
                "camera_setup", "composition", "shot_selection",
                "record_check", "number_compare", "report",
                "layout_design", "color_matching", "design_review",
                "sample_label", "lab_sequence", "quality_control",
                "species_sort", "habitat_match", "field_log",
                "clip_order", "audio_sync", "export_review"
            };
            for (int i = 0; i < stationTaskTypes.Length; i++)
                if (!workspaceCode.Contains("\"" + stationTaskTypes[i] + "\""))
                    errors.Add("Не найдена 3D-станция для типа задания: " + stationTaskTypes[i] + ".");

            if (!trainingCode.Contains("workspace.TryInteract(runner.CurrentTask.type, activePlayer.transform)") ||
                !trainingCode.Contains("optionRoot.gameObject.SetActive(false)") ||
                !trainingCode.Contains("optionRoot.gameObject.SetActive(true)"))
                errors.Add("Учебный интерфейс не требует осмотра станции рядом с игроком перед мини-задачей.");

            if (!trainingCode.Contains("BuildMobileControls") ||
                !trainingCode.Contains("movementJoystick.Configure") ||
                !trainingCode.Contains("cameraLook.Bind(activePlayer)") ||
                !trainingCode.Contains("activePlayer.Initialize(movementJoystick, workspace.WorkspaceCamera)") ||
                !trainingCode.Contains("SpawnProfessionPlayer()") ||
                !trainingCode.Contains("activePlayer.ToggleView()") ||
                !trainingCode.Contains("InputSystemUIInputModule"))
                errors.Add("Мобильное управление перемещением и камерой не подключено к смене.");

            string playerCode = File.Exists("Assets/Scripts/Player/ThirdPersonPlayer.cs")
                ? File.ReadAllText("Assets/Scripts/Player/ThirdPersonPlayer.cs") : string.Empty;
            if (!playerCode.Contains("controller.SimpleMove") ||
                !playerCode.Contains("public bool IsFirstPerson") ||
                !playerCode.Contains("Physics.SphereCast"))
                errors.Add("В контроллере игрока отсутствует перемещение CharacterController, режим камеры или защита камеры от стен.");

            if (!targetCode.Contains("public bool Matches"))
                errors.Add("WorkplaceInteractionTarget не проверяет соответствие текущему заданию.");

            string actionPath = "Assets/Scripts/Shifts/WorkplaceActionTarget.cs";
            if (File.Exists(actionPath))
            {
                string actionCode = File.ReadAllText(actionPath);
                if (!actionCode.Contains("TryComplete") || !actionCode.Contains("SetPropertyBlock") ||
                    !actionCode.Contains("successMessage"))
                    errors.Add("Физическое действие станции не меняет состояние объекта и не возвращает результат.");

                if (!workspaceCode.Contains("AddDetailedEquipment") ||
                    !workspaceCode.Contains("Клавиатура — корпус") ||
                    !workspaceCode.Contains("Ролик сортировочной ленты") ||
                    !workspaceCode.Contains("Корпус ручного сканера") ||
                    !workspaceCode.Contains("Кофемашины") ||
                    !workspaceCode.Contains("Индикатор состояния") ||
                    !workspaceCode.Contains("SpherePart"))
                    errors.Add("Не найдены детализированные модели рабочих инструментов и индикаторы состояния станций.");

                if (!trainingCode.Contains("UseWorkplaceObject") ||
                    !trainingCode.Contains("workspace.TryUseCurrentTask") ||
                    !trainingCode.Contains("useButton.onClick.AddListener"))
                    errors.Add("Кнопка использования физического объекта не подключена к заданию.");
            }

            string propPath = "Assets/Scripts/Shifts/WorkplacePropInteractable.cs";
            string propMetaPath = propPath + ".meta";
            if (!File.Exists(propPath))
            {
                errors.Add("Не найден контроллер интерактивного оборудования WorkplacePropInteractable.");
            }
            else
            {
                if (!File.Exists(propMetaPath) || !File.ReadAllText(propMetaPath).Contains("guid:"))
                    errors.Add("Не найден Unity meta-файл интерактивного оборудования.");
                string propCode = File.ReadAllText(propPath);
                string[] propActions =
                {
                    "HingedDoor", "SlideDrawer", "PressButton", "RotateLever", "MoveObject"
                };
                if (!propCode.Contains("TryInteract") || !propCode.Contains("Vector3.MoveTowards") ||
                    !propCode.Contains("Quaternion.RotateTowards") || !propCode.Contains("SetVisualColor"))
                    errors.Add("Контроллер интерактивного оборудования не содержит обработку действий и плавное движение.");
                for (int i = 0; i < propActions.Length; i++)
                    if (!propCode.Contains(propActions[i]))
                        errors.Add("Не настроен тип интерактивного оборудования: " + propActions[i] + ".");
                if (!workspaceCode.Contains("CreateInteractiveProp") ||
                    !workspaceCode.Contains("TryUseFocusedProp") ||
                    !trainingCode.Contains("workspace.TryUseFocusedProp"))
                    errors.Add("Интерактивные дверцы, ящики и кнопки не подключены к мобильному действию.");
                string[] propExamples =
                {
                    "Дверца учебного холодильника", "Выдвижной ящик документов",
                    "Коробка на тележку", "Кнопка воспроизведения"
                };
                for (int i = 0; i < propExamples.Length; i++)
                    if (!workspaceCode.Contains(propExamples[i]))
                        errors.Add("Не найден пример интерактивного оборудования: " + propExamples[i] + ".");
            }

            string dragPath = "Assets/Scripts/Shifts/WorkplaceDragDropTask.cs";
            if (File.Exists(dragPath))
            {
                string dragCode = File.ReadAllText(dragPath);
                string[] dragTaskTypes =
                {
                    "parcel_sort", "safe_circuit_assembly", "recipe_sequence",
                    "flowchart_build", "load_cart", "sample_label", "lab_sequence",
                    "quality_control", "species_sort", "habitat_match", "field_log",
                    "clip_order", "audio_sync", "layout_design", "composition", "shot_selection"
                };
                if (!dragCode.Contains("Pointer.current") || !dragCode.Contains("Physics.Raycast") ||
                    !dragCode.Contains("FinishDrag") || !dragCode.Contains("completedItems") ||
                    !dragCode.Contains("expectedTargetIndices") || !dragCode.Contains("occupiedTargetIndices") ||
                    !dragCode.Contains("SetTargetCompleted"))
                    errors.Add("В 3D drag-and-drop отсутствует обработка указателя, проверка правильной целевой зоны или визуальное подтверждение.");

                for (int i = 0; i < dragTaskTypes.Length; i++)
                    if (!dragCode.Contains("\"" + dragTaskTypes[i] + "\""))
                        errors.Add("Для задания " + dragTaskTypes[i] + " не настроена 3D-механика перетаскивания.");
            }

            if (!workspaceCode.Contains("BeginDragDropTask") ||
                !trainingCode.Contains("workspace.BeginDragDropTask(taskType") ||
                !trainingCode.Contains("UsesDragDropTask") ||
                !trainingCode.Contains("РАЗМЕСТИ ПРЕДМЕТЫ ПО ПОДПИСАННЫМ ЗОНАМ"))
                errors.Add("3D drag-and-drop не подключён к запуску смены или не сообщает цель задания.");
        }

        private static void CheckWorkplaceCarryAndNpcHints(List<string> errors)
        {
            const string propPath = "Assets/Scripts/Shifts/WorkplacePropInteractable.cs";
            string prop = File.Exists(propPath) ? File.ReadAllText(propPath) : string.Empty;
            string workspace = File.Exists(WorkspaceScriptPath) ? File.ReadAllText(WorkspaceScriptPath) : string.Empty;
            const string npcPath = "Assets/Scripts/Shifts/WorkplaceNpcController.cs";
            string npc = File.Exists(npcPath) ? File.ReadAllText(npcPath) : string.Empty;
            string training = File.Exists(TrainingScriptPath) ? File.ReadAllText(TrainingScriptPath) : string.Empty;

            if (!prop.Contains("TryCarryOrPlace") || !prop.Contains("Physics.RaycastAll") ||
                !prop.Contains("RestoreCarryColliders") || !prop.Contains("CancelCarry"))
                errors.Add("Перенос предметов не содержит размещение по лучу или восстановление коллайдеров.");
            if (!workspace.Contains("carryAnchor") || !workspace.Contains("carriedProp") ||
                !workspace.Contains("TryCarryOrPlace") || !workspace.Contains("CancelCarry") ||
                !workspace.Contains("IsCarryingObject"))
                errors.Add("Система переноса предметов не подключена к камере и жизненному циклу рабочего места.");
            if (!npc.Contains("GetNextDialogue(string taskType)") || !npc.Contains("GetTaskHint") ||
                !npc.Contains("parcel_sort") || !npc.Contains("field_log") || !npc.Contains("audio_sync"))
                errors.Add("NPC не предоставляют контекстные подсказки по основным типам заданий.");
            if (!training.Contains("nearbyNpc.GetNextDialogue(taskType)") ||
                !training.Contains("workspace.IsCarryingObject") ||
                !training.Contains("СПРОСИТЬ СОВЕТ"))
                errors.Add("Контекстные советы NPC или состояние кнопки переноса не подключены к интерфейсу.");
            if (!npc.Contains("SetShiftProgress") || !npc.Contains("Статус смены: завершено") ||
                !npc.Contains("Следующий этап:") || !workspace.Contains("UpdateNpcShiftProgress") ||
                !training.Contains("workspace.UpdateNpcShiftProgress(completed, total"))
                errors.Add("NPC не получают точный прогресс смены и название следующего этапа.");
            if (!prop.Contains("requiredPlacementSurface") || !prop.Contains("hitCollider != requiredPlacementSurface") ||
                !prop.Contains("placedSuccessfully = true"))
                errors.Add("Коробка логиста может быть засчитана без попадания на специальную зону тележки.");
            if (!workspace.Contains("Коллайдер платформы тележки") ||
                !workspace.Contains("CarryPlacementCompleted?.Invoke()"))
                errors.Add("Платформа тележки или событие успешной погрузки не подключены.");
            if (!training.Contains("logisticsCarryTask") ||
                !training.Contains("runner.CompleteCurrentTask()") ||
                !training.Contains("Сначала возьми большую коробку"))
                errors.Add("Физическая погрузка не подключена к реальному завершению задания логиста.");
            if (!npc.Contains("cargoAccepted") || !npc.Contains("Груз принят! Тележка готова к отправке."))
                errors.Add("Сотрудник приёмки не подтверждает доставку груза.");
        }

        private static void CheckWorkplaceNpcs(List<string> errors)
        {
            const string npcPath = "Assets/Scripts/Shifts/WorkplaceNpcController.cs";
            if (!File.Exists(npcPath))
            {
                errors.Add("Не найден контроллер NPC рабочих мест.");
                return;
            }
            string npcCode = File.ReadAllText(npcPath);
            string workspaceCode = File.Exists(WorkspaceScriptPath)
                ? File.ReadAllText(WorkspaceScriptPath) : string.Empty;
            if (!npcCode.Contains("BuildCharacter") || !npcCode.Contains("Quaternion.Slerp") ||
                !npcCode.Contains("Vector3.MoveTowards") || !npcCode.Contains("TextMesh"))
                errors.Add("NPC не содержит модель персонажа, движение по маршруту или подпись роли.");
            string trainingCode = File.Exists(TrainingScriptPath)
                ? File.ReadAllText(TrainingScriptPath) : string.Empty;
            if (!workspaceCode.Contains("SpawnWorkplaceNpcs") ||
                !workspaceCode.Contains("Помощник бариста") ||
                !workspaceCode.Contains("Комплектовщик") ||
                !workspaceCode.Contains("Инструктор"))
                errors.Add("NPC не подключены к рабочим местам четырёх профессий.");
            if (!npcCode.Contains("BuildDialogue") || !npcCode.Contains("GetNextDialogue") ||
                !workspaceCode.Contains("TryGetNearbyNpc") ||
                !trainingCode.Contains("TalkToNearbyNpc") ||
                !trainingCode.Contains("talkButton.onClick.AddListener"))
                errors.Add("Не настроены диалоги NPC или кнопка разговора по близости.");
            if (!npcCode.Contains("LinkCollaborator") || !npcCode.Contains("collaborator.BeginCollaboration") ||
                !npcCode.Contains("collaborationCooldown") || !npcCode.Contains("Спасибо за заказ!") ||
                !workspaceCode.Contains("receiver.LinkCollaborator") || !workspaceCode.Contains("assistant.LinkCollaborator"))
                errors.Add("Не настроены парные передачи предметов между NPC или реакция посетителя на получение заказа.");
            if (!npcCode.Contains("BuildWorkActivities") || !npcCode.Contains("activityLabel") || !npcCode.Contains("leftWork = 28f") || !npcCode.Contains("rightWork = -35f"))
                errors.Add("NPC не имеют ролевых рабочих циклов и подписей текущей активности.");
            if (!npcCode.Contains("ConfigureQueueCustomer") || !npcCode.Contains("customerPatience") ||
                !npcCode.Contains("patienceExpired") || !npcCode.Contains("Заказ: ") ||
                !workspaceCode.Contains("Посетитель 2") || !workspaceCode.Contains("Посетитель 3") ||
                !workspaceCode.Contains("капучино") || !workspaceCode.Contains("чай с лимоном") ||
                !npcCode.Contains("MarkOrderServed") || !npcCode.Contains("SetQueueSlot") ||
                !workspaceCode.Contains("ServeCurrentCustomer") || !workspaceCode.Contains("GetCurrentCustomerOrder") ||
                !trainingCode.Contains("workspace.ServeCurrentCustomer()") ||
                !trainingCode.Contains("ТЕКУЩИЙ ЗАКАЗ ПОСЕТИТЕЛЯ") ||
                !workspaceCode.Contains("PrepareCurrentDrink") || !workspaceCode.Contains("AnimateDrinkPreparation") ||
                !workspaceCode.Contains("DeliverPreparedCup") || !trainingCode.Contains("workspace.PrepareCurrentDrink") ||
                !trainingCode.Contains("activeOrder.Contains(\"чай\")") ||
                !workspaceCode.Contains("Подвижный рычаг кофемашины"))
                errors.Add("Кофейня не связывает индивидуальный рецепт с анимацией кофемашины и выдачей чашки.");
            if (!npcCode.Contains("NotifyShiftProgress") || !npcCode.Contains("stopTimer") ||
                !npcCode.Contains("leftArm.localRotation") || !npcCode.Contains("rightArm.localRotation") ||
                !workspaceCode.Contains("NotifyNpcShiftProgress") ||
                !trainingCode.Contains("workspace.NotifyNpcShiftProgress"))
                errors.Add("NPC не реагируют на прогресс смены или не выполняют автономные рабочие действия.");
        }

        private static void CheckCareerProgression(List<string> errors)
        {
            if (!File.Exists(CareerPath)) return;
            string source = File.ReadAllText(CareerPath);
            if (!source.Contains("CurrentSchemaVersion = 3"))
                errors.Add("CareerProgression должен использовать схему сохранения версии 3.");
            if (!source.Contains("CompleteProfessionShift"))
                errors.Add("В CareerProgression отсутствует учёт смен по отдельным профессиям.");
            if (!source.Contains("ExperiencePerProfessionLevel = 100"))
                errors.Add("Не найдено правило начисления уровней профессии по опыту.");
            if (!source.Contains("bestStars") || !source.Contains("totalStars") || !source.Contains("perfectShifts"))
                errors.Add("В сохранении карьеры отсутствует рекорд качества смен.");
        }

        private static void CheckAchievements(List<string> errors)
        {
            string career = File.Exists(CareerPath) ? File.ReadAllText(CareerPath) : string.Empty;
            string training = File.Exists(TrainingScriptPath) ? File.ReadAllText(TrainingScriptPath) : string.Empty;
            if (!career.Contains("BuildAchievementsSummary") ||
                !career.Contains("Первый рабочий день") ||
                !career.Contains("Мастер профессий"))
                errors.Add("Не найдена система карьерных достижений.");
            if (!training.Contains("BuildAchievementsSummary"))
                errors.Add("Достижения не подключены к интерфейсу тренажёра.");
        }

        private static void CheckShiftQuality(List<string> errors)
        {
            string runner = File.Exists(RunnerScriptPath) ? File.ReadAllText(RunnerScriptPath) : string.Empty;
            string training = File.Exists(TrainingScriptPath) ? File.ReadAllText(TrainingScriptPath) : string.Empty;
            string workspace = File.Exists(WorkspaceScriptPath) ? File.ReadAllText(WorkspaceScriptPath) : string.Empty;
            const string dragPath = "Assets/Scripts/Shifts/WorkplaceDragDropTask.cs";
            string drag = File.Exists(dragPath) ? File.ReadAllText(dragPath) : string.Empty;

            if (!runner.Contains("RegisterMistake") || !runner.Contains("CalculateShiftQuality") ||
                !runner.Contains("shiftStars") || !runner.Contains("BonusCoins"))
                errors.Add("В исполнителе смен отсутствует подсчёт ошибок и оценка качества.");
            if (!training.Contains("runner.RegisterMistake()") || !training.Contains("ОЦЕНКА СМЕНЫ") ||
                !training.Contains("runner.BonusCoins") || !training.Contains("MistakesChanged"))
                errors.Add("Интерфейс смены не показывает ошибки, звёзды и бонусы.");
            if (!drag.Contains("MistakeRecorded") || !workspace.Contains("DragDropMistake"))
                errors.Add("Ошибки при 3D-перетаскивании не учитываются в оценке смены.");
        }

        private static void CheckSceneStructure(string scenePath, List<string> errors)
        {
            if (!File.Exists(scenePath)) return;
            string sceneText = File.ReadAllText(scenePath);
            if (!sceneText.StartsWith("%YAML 1.1") ||
                !sceneText.Contains("%TAG !u! tag:unity3d.com,2011:") ||
                !sceneText.Contains("--- !u!header") ||
                !sceneText.Contains("SerializedFile:"))
                errors.Add("Сцена " + scenePath + " не содержит обязательную структуру Unity YAML.");

            if (!sceneText.Contains("SceneRoots:") || !sceneText.Contains("GameObject:") ||
                !sceneText.Contains("Transform:"))
                errors.Add("В сцене " + scenePath + " не найдены корневые объекты Unity.");
        }

        private static void CheckSceneScriptReference(string scenePath, string scriptPath, List<string> errors)
        {
            if (!File.Exists(scenePath) || !File.Exists(scriptPath)) return;
            string scriptGuid = AssetDatabase.AssetPathToGUID(scriptPath);
            if (string.IsNullOrEmpty(scriptGuid))
            {
                errors.Add("Unity не смог определить GUID скрипта: " + scriptPath);
                return;
            }

            string sceneText = File.ReadAllText(scenePath);
            if (!sceneText.Contains("guid: " + scriptGuid))
                errors.Add("Сцена " + scenePath + " не ссылается на ожидаемый скрипт " + scriptPath + ".");
        }

        private static void CheckTrainingScenarioReference(List<string> errors)
        {
            if (!File.Exists(TrainingScenePath) || !File.Exists(ScenariosPath)) return;
            string scenarioGuid = AssetDatabase.AssetPathToGUID(ScenariosPath);
            if (string.IsNullOrEmpty(scenarioGuid))
            {
                errors.Add("Unity не смог определить GUID TextAsset сценариев.");
                return;
            }

            string sceneText = File.ReadAllText(TrainingScenePath);
            if (!sceneText.Contains("scenarioDatabase: {fileID: 4900000, guid: " + scenarioGuid))
                errors.Add("ProfessionTraining.unity не содержит ссылку на Assets/Data/mvp_shift_scenarios.json.");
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
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
                if (scenes[i].enabled && scenes[i].path == path) return true;
            return false;
        }
    }
}
#endif
