//using UnityEngine;

//public class MenuNavigation : MonoBehaviour
//{
//    public GameObject mainMenuPanel;
//    public GameObject levelSelectPanel;
//    public GameObject settingsPanel;

//    public void OpenLevels()
//    {
//        mainMenuPanel.SetActive(false);
//        levelSelectPanel.SetActive(true);
//    }

//    public void BackToMenu()
//    {
//        levelSelectPanel.SetActive(false);
//        mainMenuPanel.SetActive(true);
//    }

//    public void OpenSettings()
//    {
//        settingsPanel.SetActive(true);
//    }

//    public void CloseSettings()
//    {
//        settingsPanel.SetActive(false);
//    }
//}


using UnityEngine;
using UnityEngine.UI;

public class MenuNavigation : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject levelSelectPanel;
    public GameObject settingsPanel;

    [Header("Settings Sliders")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    private GameObject previousPanel;

    private void Start()
    {
        SetupSliders();
    }

    public void OpenLevels()
    {
        mainMenuPanel.SetActive(false);
        levelSelectPanel.SetActive(true);
    }

    public void BackToMenu()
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
            previousPanel.SetActive(true);
        else
            mainMenuPanel.SetActive(true);
    }

    private void SetupSliders()
    {
        AudioManager audio = AudioManager.Instance;

        if (audio == null)
        {
            Debug.LogWarning("AudioManager not found!");
            return;
        }

        masterSlider.SetValueWithoutNotify(audio.MasterVolume);
        musicSlider.SetValueWithoutNotify(audio.MusicVolume);
        sfxSlider.SetValueWithoutNotify(audio.SFXVolume);

        masterSlider.onValueChanged.AddListener(audio.SetMasterVolume);
        musicSlider.onValueChanged.AddListener(audio.SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(audio.SetSFXVolume);
    }
}
