
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class PlayerCountManager : MonoBehaviour
{
    public static PlayerCountManager Instance;

    public TMP_Text countText;
    private static readonly List<TMP_Text> sceneTexts = new List<TMP_Text>();
    private static Scene boundScene;

    private void Awake()
    {
        if (!Instance || countText) Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Some scenes have a separate, unbound PlayerCountManager alongside the
    // Canvas prefab. Resolve the actual scene labels once and update them all.
    public static void SetScenePlayerCount(Scene scene, int count)
    {
        sceneTexts.RemoveAll(text => !text);
        if (boundScene != scene || sceneTexts.Count == 0)
        {
            boundScene = scene;
            sceneTexts.Clear();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var manager in root.GetComponentsInChildren<PlayerCountManager>(true))
                    if (manager.countText && manager.countText.gameObject.scene == scene &&
                        !sceneTexts.Contains(manager.countText))
                        sceneTexts.Add(manager.countText);

                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                    if (string.Equals(text.name, "count", System.StringComparison.OrdinalIgnoreCase) &&
                        text.GetComponentInParent<Canvas>(true) && !sceneTexts.Contains(text))
                        sceneTexts.Add(text);
            }
        }

        string value = count.ToString("00");
        foreach (var text in sceneTexts)
            if (text.text != value) text.text = value;
    }

    public void SetPlayerCount(int count)
    {
        if (countText != null)
        {
            countText.text = count.ToString("00");
        }
    }
}
