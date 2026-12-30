
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MainMenuUI : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject levelSelectPanel;
    public GameObject settingsPanel;

    [Header("Buttons")]
    public Button playButton;
    public Button mainSettingsButton;
    public Button levelSettingsButton;
    public Button backButton;
    public Button closeSettingsButton;

    [Header("Settings Sliders")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Level Selection")]
    public Transform levelContent;
    public GameObject levelButtonPrefab;

    private GameObject previousPanel;

    private void Start()
    {
        mainMenuPanel.SetActive(true);
        levelSelectPanel.SetActive(false);
        settingsPanel.SetActive(false);

        playButton.onClick.AddListener(OpenLevels);

        mainSettingsButton.onClick.AddListener(OpenSettings);
        levelSettingsButton.onClick.AddListener(OpenSettings);

        backButton.onClick.AddListener(BackToMainMenu);
        closeSettingsButton.onClick.AddListener(CloseSettings);

        SetupSliders();

        playButton.onClick.AddListener(PlayClick);
        mainSettingsButton.onClick.AddListener(PlayClick);
        levelSettingsButton.onClick.AddListener(PlayClick);
        backButton.onClick.AddListener(PlayClick);
        closeSettingsButton.onClick.AddListener(PlayClick);
    }

    private void SetupSliders()
    {
        AudioManager audio = AudioManager.Instance;

        if (audio == null) return;

        masterSlider.SetValueWithoutNotify(
            audio.MasterVolume);

        musicSlider.SetValueWithoutNotify(
            audio.MusicVolume);

        sfxSlider.SetValueWithoutNotify(
            audio.SFXVolume);

        masterSlider.onValueChanged.AddListener(
            audio.SetMasterVolume);

        musicSlider.onValueChanged.AddListener(
            audio.SetMusicVolume);

        sfxSlider.onValueChanged.AddListener(
            audio.SetSFXVolume);
    }

    public void OpenLevels()
    {
        mainMenuPanel.SetActive(false);
        levelSelectPanel.SetActive(true);

        RefreshLevels();
    }

    public void BackToMainMenu()
    {
        levelSelectPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
    }

    public void OpenSettings()
    {
        previousPanel = levelSelectPanel.activeSelf
            ? levelSelectPanel
            : mainMenuPanel;

        mainMenuPanel.SetActive(false);
        levelSelectPanel.SetActive(false);

        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);

        if (previousPanel != null)
        {
            previousPanel.SetActive(true);
        }
        else
        {
            mainMenuPanel.SetActive(true);
        }
    }

    public void RefreshLevels()
    {
        AudioManager audio = AudioManager.Instance;

        if (audio == null) return;

        foreach (Transform child in levelContent)
        {
            Destroy(child.gameObject);
        }

        int total = audio.TotalLevelsToShow;

        for (int i = 1; i <= total; i++)
        {
            int levelNumber = i;

            GameObject obj = Instantiate(
                levelButtonPrefab,
                levelContent
            );

            LevelButtonItem item =
                obj.GetComponent<LevelButtonItem>();

            bool unlocked =
                audio.IsLevelUnlocked(levelNumber);

            item.Setup(
                levelNumber,
                unlocked,
                () => audio.LoadLevel(levelNumber)
            );
        }
    }

    private void Update()
    {
        if (levelSelectPanel.activeSelf)
        {
            GridLayoutGroup grid =
                levelContent.GetComponent<GridLayoutGroup>();

            if (grid != null)
            {
                bool landscape =
                    Screen.width > Screen.height;

                grid.constraintCount =
                    landscape ? 4 : 3;
            }
        }
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.ButtonClick();
    }
}

