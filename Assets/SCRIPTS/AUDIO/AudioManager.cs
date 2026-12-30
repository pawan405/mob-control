
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Music")]
    public AudioClip backgroundMusic;

    [Header("Sound Effects")]
    public AudioClip buttonClick;
    public AudioClip gateSound;
    public AudioClip crowdIncrease;
    public AudioClip crowdDecrease;
    public AudioClip obstacleSound;
    public AudioClip levelComplete;
    public AudioClip levelFailed;

    [Header("Level Scenes")]
    public string menuSceneName = "MenuScene";

    public string[] levelSceneNames;

    public string proceduralSceneName;

    public int proceduralLevelsToShow = 50;

    public float MasterVolume { get; private set; } = 1f;
    public float MusicVolume { get; private set; } = 0.45f;
    public float SFXVolume { get; private set; } = 0.8f;

    public int TotalLevelsToShow =>
        levelSceneNames.Length + proceduralLevelsToShow;

    private int unlockedLevel = 1;

    private Dictionary<AudioClip, float> lastPlayed =
        new Dictionary<AudioClip, float>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        LoadSettings();
        LoadProgress();

        ApplyVolumes();

        if (backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    private void LoadSettings()
    {
        MasterVolume =
            PlayerPrefs.GetFloat("MasterVolume", 1f);

        MusicVolume =
            PlayerPrefs.GetFloat("MusicVolume", 0.45f);

        SFXVolume =
            PlayerPrefs.GetFloat("SFXVolume", 0.8f);
    }

    private void ApplyVolumes()
    {
        musicSource.volume = MasterVolume * MusicVolume;
        sfxSource.volume = MasterVolume * SFXVolume;
    }

    public void SetMasterVolume(float value)
    {
        MasterVolume = value;
        PlayerPrefs.SetFloat("MasterVolume", value);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = value;
        PlayerPrefs.SetFloat("MusicVolume", value);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetSFXVolume(float value)
    {
        SFXVolume = value;
        PlayerPrefs.SetFloat("SFXVolume", value);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    private void PlaySound(AudioClip clip, float cooldown)
    {
        if (clip == null) return;

        float now = Time.unscaledTime;

        if (lastPlayed.ContainsKey(clip))
        {
            if (now - lastPlayed[clip] < cooldown)
                return;
        }

        lastPlayed[clip] = now;

        sfxSource.PlayOneShot(clip);
    }

    public void ButtonClick()
    {
        PlaySound(buttonClick, 0.08f);
    }

    public void Gate()
    {
        PlaySound(gateSound, 0.12f);
    }

    public void CrowdChanged(int amount)
    {
        if (amount > 0)
            PlaySound(crowdIncrease, 0.25f);

        else if (amount < 0)
            PlaySound(crowdDecrease, 0.25f);
    }

    public void ObstacleHit()
    {
        PlaySound(obstacleSound, 0.3f);
    }

    public void WinSound()
    {
        PlaySound(levelComplete, 0.5f);
    }

    public void FailSound()
    {
        PlaySound(levelFailed, 0.5f);
    }

    private void LoadProgress()
    {
        unlockedLevel =
            PlayerPrefs.GetInt("UnlockedLevel", 1);
    }

    public bool IsLevelUnlocked(int level)
    {
        return level <= unlockedLevel;
    }

    public void LoadLevel(int level)
    {
        if (!IsLevelUnlocked(level)) return;

        string sceneName;

        if (level <= levelSceneNames.Length)
        {
            sceneName = levelSceneNames[level - 1];
        }
        else
        {
            sceneName = proceduralSceneName;
        }

        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("Level scene name is missing!");
            return;
        }

        PlayerPrefs.SetInt("CurrentLevel", level);
        PlayerPrefs.Save();

        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }

    public void CompleteLevel()
    {
        int current =
            PlayerPrefs.GetInt("CurrentLevel", 1);

        unlockedLevel = Mathf.Max(
            unlockedLevel,
            current + 1
        );

        PlayerPrefs.SetInt(
            "UnlockedLevel",
            unlockedLevel
        );

        PlayerPrefs.Save();

        WinSound();
    }

    public void LoadNextLevel()
    {
        int current =
            PlayerPrefs.GetInt("CurrentLevel", 1);

        LoadLevel(current + 1);
    }

    public void RetryLevel()
    {
        int current =
            PlayerPrefs.GetInt("CurrentLevel", 1);

        LoadLevel(current);
    }

    public void ReturnToMenu()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(menuSceneName);
    }

    public void StopSFX()
    {
        if (sfxSource != null)
        {
            sfxSource.Stop();
        }
    }
}
