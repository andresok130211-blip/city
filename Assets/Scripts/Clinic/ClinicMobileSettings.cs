using UnityEngine;
using UnityEngine.UI;
using FirstDay.Mobile;

namespace FirstDay.Clinic
{
    /// <summary>Пауза и простые сохраняемые настройки мобильного управления.</summary>
    public sealed class ClinicMobileSettings : MonoBehaviour
    {
        private const string SensitivityKey = "firstday_camera_sensitivity_v1";
        private const string SpeedKey = "firstday_move_speed_v1";
        private ThirdPersonPlayer player;
        private GameObject panel;
        private Text sensitivityLabel;
        private Text speedLabel;
        private float sensitivity = .16f;
        private float moveSpeed = 4.2f;
        private bool paused;

        public void Initialize(ThirdPersonPlayer playerController, GameObject panelObject,
            Button pauseButton, Button resumeButton, Button sensitivityDown, Button sensitivityUp,
            Button speedDown, Button speedUp, Button resetCamera,
            Text sensitivityText, Text speedText)
        {
            player = playerController;
            panel = panelObject;
            sensitivityLabel = sensitivityText;
            speedLabel = speedText;
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, .16f), .06f, .32f);
            moveSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(SpeedKey, 4.2f), 2f, 6f);
            ApplySettings();

            if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (sensitivityDown != null) sensitivityDown.onClick.AddListener(() => ChangeSensitivity(-.02f));
            if (sensitivityUp != null) sensitivityUp.onClick.AddListener(() => ChangeSensitivity(.02f));
            if (speedDown != null) speedDown.onClick.AddListener(() => ChangeSpeed(-.3f));
            if (speedUp != null) speedUp.onClick.AddListener(() => ChangeSpeed(.3f));
            if (resetCamera != null) resetCamera.onClick.AddListener(() => { if (player != null) player.ResetCamera(); });
            SetPaused(false);
        }

        public void TogglePause() => SetPaused(!paused);
        public void Resume() => SetPaused(false);

        private void ChangeSensitivity(float delta)
        {
            sensitivity = Mathf.Clamp(sensitivity + delta, .06f, .32f);
            ApplySettings();
            SaveSettings();
        }

        private void ChangeSpeed(float delta)
        {
            moveSpeed = Mathf.Clamp(moveSpeed + delta, 2f, 6f);
            ApplySettings();
            SaveSettings();
        }

        private void ApplySettings()
        {
            if (player != null)
            {
                player.SetCameraSensitivity(sensitivity);
                player.SetMoveSpeed(moveSpeed);
            }
            if (sensitivityLabel != null) sensitivityLabel.text = "Чувствительность камеры: " + sensitivity.ToString("0.00");
            if (speedLabel != null) speedLabel.text = "Скорость движения: " + moveSpeed.ToString("0.0");
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
            PlayerPrefs.SetFloat(SpeedKey, moveSpeed);
            PlayerPrefs.Save();
        }

        private void SetPaused(bool value)
        {
            paused = value;
            if (panel != null) panel.SetActive(paused);
            Time.timeScale = paused ? 0f : 1f;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SetPaused(true);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
