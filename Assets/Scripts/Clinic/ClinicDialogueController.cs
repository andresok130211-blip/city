using System;
using UnityEngine;
using UnityEngine.UI;

namespace FirstDay.Clinic
{
    /// <summary>Простой диалоговый экран с двумя вариантами ответа.</summary>
    public sealed class ClinicDialogueController : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button firstButton;
        [SerializeField] private Button secondButton;
        [SerializeField] private Text firstLabel;
        [SerializeField] private Text secondLabel;
        private Action<int> onChoice;

        public void Initialize(GameObject panelObject, Text title, Text body, Text feedback,
            Button first, Text firstCaption, Button second, Text secondCaption)
        {
            panel = panelObject;
            titleText = title;
            bodyText = body;
            feedbackText = feedback;
            firstButton = first;
            firstLabel = firstCaption;
            secondButton = second;
            secondLabel = secondCaption;
            firstButton.onClick.AddListener(() => Choose(0));
            secondButton.onClick.AddListener(() => Choose(1));
            Hide();
        }

        public void Show(string title, string body, string optionA, string optionB, Action<int> callback)
        {
            onChoice = callback;
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (feedbackText != null) feedbackText.text = "Выбери ответ.";
            if (firstLabel != null) firstLabel.text = optionA;
            if (secondLabel != null) secondLabel.text = optionB;
            if (panel != null) panel.SetActive(true);
            Time.timeScale = 0f;
        }

        public void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }

        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
            onChoice = null;
            Time.timeScale = 1f;
        }

        private void Choose(int index)
        {
            onChoice?.Invoke(index);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}