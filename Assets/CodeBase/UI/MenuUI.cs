using System;
using System.Collections;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.Settings;
using CodeBase.Infrastructure.States;
using CodeBase.UI.Elements;
using CodeBase.UI.Screens;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CodeBase.UI
{
    public class MenuUI : MonoBehaviour
    {
        [SerializeField] private Button startGameButton;
        [SerializeField] private Button quitGameButton;

        [Header("Settings (опційно)")]
        [SerializeField] private Button settingsButton;
        [Tooltip("Неактивний екземпляр префаба SettingsScreen у цій сцені.")]
        [SerializeField] private SettingsScreen settingsScreen;

        [Header("Run logs (опційно)")]
        [Tooltip("Відкриває теку зі звітами забігів. Якщо не призначити, кнопка з'явиться сама в лівому нижньому куті.")]
        [SerializeField] private Button runLogsButton;

        private IGameStateMachine _stateMachine;
        private ISettingsService _settings;

        private void Awake()
        {
            _stateMachine = AllServices.Container.Single<IGameStateMachine>();
            _settings = AllServices.Container.Single<ISettingsService>();
            if (_settings == null)
                LoadOwnSettings();

            if (startGameButton != null)
                startGameButton.onClick.AddListener(OnStartGameClicked);

            if (quitGameButton != null)
                quitGameButton.onClick.AddListener(OnQuitGameClicked);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(OnSettingsClicked);

            SetUpRunLogs();
        }

        private void OnDestroy()
        {
            if (startGameButton != null)
                startGameButton.onClick.RemoveListener(OnStartGameClicked);

            if (quitGameButton != null)
                quitGameButton.onClick.RemoveListener(OnQuitGameClicked);

            if (settingsButton != null)
                settingsButton.onClick.RemoveListener(OnSettingsClicked);

            if (runLogsButton != null)
                runLogsButton.onClick.RemoveListener(OnRunLogsClicked);
        }

        // The game starts in this scene, and the services are registered only in Initial (after "Play"). Until then
        // the menu uses its own settings; closing the screen saves them, and BootstrapState loads the saved ones.
        private void LoadOwnSettings()
        {
            _settings = new SettingsService();
            _settings.Load();
            StartCoroutine(ApplyAudioNextFrame());
        }

        // AudioMixer.SetFloat is ignored before the first frame.
        private IEnumerator ApplyAudioNextFrame()
        {
            yield return null;
            _settings.ApplyAudio();
        }

        // The run log is for testers: whatever goes wrong here, the menu must stay usable.
        private void SetUpRunLogs()
        {
            try
            {
                if (runLogsButton == null && quitGameButton != null)
                    runLogsButton = RunLogsButton.Create(quitGameButton.transform.parent,
                        startGameButton != null ? startGameButton.GetComponentInChildren<TextMeshProUGUI>(true) : null);
                if (runLogsButton != null)
                    runLogsButton.onClick.AddListener(OnRunLogsClicked);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Run log: no button in the menu. {e}");
            }
        }

        private void OnRunLogsClicked()
        {
            try
            {
                RunLogFile.OpenFolder();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Run log: cannot open {RunLogFile.Folder}. {e}");
            }
        }

        private void OnSettingsClicked()
        {
            if (settingsScreen != null)
                settingsScreen.Open(_settings, null);
        }

        private void OnStartGameClicked()
        {
            // "Грати" починає новий забіг із самого початку (Initial -> новий прогрес -> вибір героя).
            // LoadLevelState тут не підходить: він завантажує бойовий рівень, а "Initial" рівнем не є.
            if (_stateMachine != null)
                _stateMachine.Enter<BootstrapState>();
            else
                SceneManager.LoadScene("Initial");
        }

        private void OnQuitGameClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}