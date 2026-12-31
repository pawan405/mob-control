using System.Collections.Generic;
using UnityEngine;

public class LevelSelectionUI : MonoBehaviour
{
    [Header("Level Buttons")]
    public Transform content;
    public LevelButtonItem levelButtonPrefab;

    private readonly List<LevelButtonItem> items = new List<LevelButtonItem>();

    private void OnEnable()
    {
        GenerateLevels();
    }

    public void GenerateLevels()
    {
        if (!content || !levelButtonPrefab) return;

        // Reuse the same UI objects when the panel is reopened. This also keeps
        // Inspector previews and button references valid across refreshes.
        items.RemoveAll(item => !item);
        if (items.Count == 0)
        {
            foreach (Transform child in content)
                if (child.TryGetComponent(out LevelButtonItem item))
                    items.Add(item);
        }

        int total = LevelCampaign.TotalLevels;
        for (int i = 0; i < total; i++)
        {
            if (i == items.Count)
                items.Add(Instantiate(levelButtonPrefab, content));

            LevelButtonItem item = items[i];
            int level = i + 1;
            bool unlocked = level <= LevelCampaign.UnlockedLevel;
            item.Setup(level, unlocked, () =>
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.ButtonClick();
                LevelCampaign.LoadSelectedLevel(level);
            });
            item.gameObject.SetActive(true);
        }

        for (int i = total; i < items.Count; i++)
            if (items[i]) items[i].gameObject.SetActive(false);
    }
}