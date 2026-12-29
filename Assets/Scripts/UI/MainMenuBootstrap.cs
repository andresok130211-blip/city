using System.Collections;
using FirstDay.Career;
using FirstDay.Mobile;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FirstDay.UI
{
    /// <summary>Лёгкое стартовое меню: показывает локальный прогресс и асинхронно запускает доступную смену.</summary>
    public sealed class MainMenuBootstrap : MonoBehaviour
    {
        private const string ClinicSceneName = "ClinicPrototype";
        private const string TrainingSceneName = "ProfessionTraining";
        private const string UrbanSceneName = "UrbanDistrict";
        private Font font;
        private Button startButton;
        private Button trainingButton;
        private Button urbanButton;
        private Text statusText;
        private Text progressText;
        private Image progressFill;
        private GameObject loadingOverlay;
        private bool isLoading;

        private void Start()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildInterface();
            RefreshCareerSummary();
        }

        private void BuildInterface()
        {
            var canvasObject = new GameObject("Главный интерфейс", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var safe = new GameObject("Безопасная область", typeof(RectTransform));
            safe.transform.SetParent(canvas.transform, false);
            var safeRect = safe.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safe.AddComponent<ClinicSafeArea>();

            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            MakePanel(safe.transform, "Фон меню", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(.035f, .075f, .12f, 1f));

            var accent = MakePanel(safe.transform, "Декоративная полоса", new Vector2(0, .94f), Vector2.one,
                Vector2.zero, Vector2.zero, new Color(.12f, .55f, .68f, 1f));

            MakeText(safe.transform, "Название игры", "ПЕРВАЯ СМЕНА", 66,
                new Vector2(.5f, .79f), new Vector2(.5f, .79f), new Vector2(1050, 110), Vector2.zero,
                new Color(.94f, .97f, 1f), TextAnchor.MiddleCenter);
            MakeText(safe.transform, "Подзаголовок", "Попробуй профессию на практике", 28,
                new Vector2(.5f, .70f), new Vector2(.5f, .70f), new Vector2(1000, 60), Vector2.zero,
                new Color(.68f, .82f, .9f), TextAnchor.MiddleCenter);

            var card = MakePanel(safe.transform, "Карточка карьеры", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(900, 245), new Vector2(0, 55), new Color(.075f, .14f, .2f, 1f));
            var career = MakeText(card.transform, "Сводка карьеры", "", 25,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(820, 195), Vector2.zero,
                new Color(.88f, .93f, .97f), TextAnchor.MiddleCenter);
            career.alignment = TextAnchor.MiddleCenter;
            careerText = career;

            startButton = MakeButton(safe.transform, "Начать смену", "НАЧАТЬ ПЕРВУЮ СМЕНУ",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(650, 105), new Vector2(0, -155));
            startButton.onClick.AddListener(LoadClinic);

            trainingButton = MakeButton(safe.transform, "Другие профессии", "ДРУГИЕ ПРОФЕССИИ · 4 СМЕНЫ",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(650, 86), new Vector2(0, -285));
            trainingButton.onClick.AddListener(LoadTraining);

            urbanButton = MakeButton(safe.transform, "Городской район", "УЛИЧНЫЙ РАЙОН · 3D ДЕМО",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(650, 76), new Vector2(0, -390));
            urbanButton.onClick.AddListener(LoadUrban);

            var note = MakeText(safe.transform, "Подсказка", "Клиника — первая смена. Ещё четыре профессии доступны в учебном центре.",
                18, new Vector2(.5f, .055f), new Vector2(.5f, .055f), new Vector2(1050, 45), Vector2.zero,
                new Color(.63f, .74f, .81f), TextAnchor.MiddleCenter);

            loadingOverlay = MakePanel(safe.transform, "Экран загрузки", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(.015f, .03f, .05f, .96f)).gameObject;
            MakeText(loadingOverlay.transform, "Загрузка заголовок", "ГОТОВИМ РАБОЧЕЕ МЕСТО", 34,
                new Vector2(.5f, .58f), new Vector2(.5f, .58f), new Vector2(900, 70), Vector2.zero,
                Color.white, TextAnchor.MiddleCenter);
            progressText = MakeText(loadingOverlay.transform, "Загрузка статус", "Подготовка...", 22,
                new Vector2(.5f, .48f), new Vector2(.5f, .48f), new Vector2(900, 55), Vector2.zero,
                new Color(.75f, .85f, .92f), TextAnchor.MiddleCenter);
            var progressBack = MakePanel(loadingOverlay.transform, "Фон полосы загрузки",
                new Vector2(.5f, .38f), new Vector2(.5f, .38f), new Vector2(700, 18), Vector2.zero,
                new Color(.18f, .26f, .32f, 1f));
            var fill = MakePanel(progressBack.transform, "Заполнение загрузки",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(.2f, .75f, .83f, 1f));
            progressFill = fill.GetComponent<Image>();
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressFill.fillAmount = 0f;
            loadingOverlay.SetActive(false);
        }

        private Text careerText;

        private void RefreshCareerSummary()
        {
            var data = CareerProgression.Data;
            if (careerText == null) return;
            ProfessionCareerProgress doctorProgress = CareerProgression.GetProfessionProgress("doctor");
            careerText.text = "ТВОЙ ПРОГРЕСС\n" +
                "Монеты: " + data.coins + "     Опыт: " + data.experience +
                "     Завершено смен: " + data.completedShifts + "\n" +
                "Врач — уровень " + doctorProgress.level + " · опыт уровня " + (doctorProgress.experience % 100) + "/100\n\n" +
                CareerProgression.BuildProfileSummary();
        }

        private void LoadClinic()
        {
            LoadScene(ClinicSceneName);
        }

        private void LoadTraining()
        {
            LoadScene(TrainingSceneName);
        }

        private void LoadUrban()
        {
            LoadScene(UrbanSceneName);
        }

        private void LoadScene(string sceneName)
        {
            if (isLoading) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                if (progressText != null)
                    progressText.text = "Сцена " + sceneName + " не добавлена в Build Settings. Создай сцены через меню «Первая смена» в Unity Editor.";
                loadingOverlay.SetActive(true);
                return;
            }
            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            isLoading = true;
            startButton.interactable = false;
            if (trainingButton != null) trainingButton.interactable = false;
            if (urbanButton != null) urbanButton.interactable = false;
            loadingOverlay.SetActive(true);
            Time.timeScale = 1f;

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (operation == null)
            {
                progressText.text = "Не удалось начать загрузку сцены. Проверь Build Settings.";
                startButton.interactable = true;
                if (trainingButton != null) trainingButton.interactable = true;
                if (urbanButton != null) urbanButton.interactable = true;
                isLoading = false;
                yield break;
            }

            while (!operation.isDone)
            {
                float normalized = Mathf.Clamp01(operation.progress / .9f);
                progressFill.fillAmount = normalized;
                progressText.text = "Загрузка смены: " + Mathf.RoundToInt(normalized * 100f) + "%";
                yield return null;
            }
        }

        private GameObject MakePanel(Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 size, Vector2 position, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private Text MakeText(Transform parent, string objectName, string value, int size,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 dimensions, Vector2 position,
            Color color, TextAnchor alignment)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = position;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Button MakeButton(Transform parent, string objectName, string caption,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 dimensions, Vector2 position)
        {
            var go = MakePanel(parent, objectName, anchorMin, anchorMax, dimensions, position,
                new Color(.12f, .48f, .62f, 1f));
            var button = go.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color(.12f, .48f, .62f, 1f);
            colors.highlightedColor = new Color(.17f, .58f, .7f, 1f);
            colors.pressedColor = new Color(.08f, .34f, .46f, 1f);
            colors.disabledColor = new Color(.16f, .23f, .28f, 1f);
            button.colors = colors;
            var label = MakeText(go.transform, objectName + " текст", caption, 27,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white, TextAnchor.MiddleCenter);
            label.fontStyle = FontStyle.Bold;
            return button;
        }
    }
}
