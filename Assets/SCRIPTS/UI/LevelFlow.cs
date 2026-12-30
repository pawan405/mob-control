
using UnityEngine;

public class LevelFlow : MonoBehaviour
{
    private bool completed;
    private bool failed;

    public void CompleteLevel()
    {
        if (completed || failed) return;

        completed = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.CompleteLevel();
    }

    public void FailLevel()
    {
        if (completed || failed) return;

        failed = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.FailSound();
    }

    public void NextLevel()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.LoadNextLevel();
    }

    public void Retry()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.RetryLevel();
    }

    public void MainMenu()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.ReturnToMenu();
    }
}
