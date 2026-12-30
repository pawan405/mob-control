using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MainMenuPlay : MonoBehaviour
{
    private bool loading;

    public void Play()
    {
        if (loading) return;
        string firstLevel = LevelCampaign.FirstLevel;
        if (!Application.CanStreamedLevelBeLoaded(firstLevel))
        {
            Debug.LogError("Enable the first campaign level in the active Build Profile scene list.", this);
            return;
        }

        loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(firstLevel);
    }
}
