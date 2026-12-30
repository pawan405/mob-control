using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MainMenuPlay : MonoBehaviour
{
    private bool loading;

    public void Play()
    {
        if (loading) return;
        const string firstLevel = "level1";
        if (!Application.CanStreamedLevelBeLoaded(firstLevel))
        {
            Debug.LogError("Enable level1 in the active Build Profile scene list.", this);
            return;
        }

        loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(firstLevel);
    }
}
