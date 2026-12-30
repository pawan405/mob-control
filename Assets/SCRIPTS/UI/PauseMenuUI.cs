using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuUI : MonoBehaviour
{
    public string menuSceneName = "MenuScene";

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;

        AudioManager.Instance?.StopSFX();
        AudioManager.Instance?.ButtonClick();

        SceneManager.LoadScene(menuSceneName);
    }
}