using UnityEngine;
using UnityEngine.UI;

public class LevelSelectionUI : MonoBehaviour
{
    [Header("Level Buttons")]
    public Transform content;
    public LevelButtonItem levelButtonPrefab;

    private void OnEnable()
    {
        GenerateLevels();
    }

    public void GenerateLevels()
    {
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        for (int i = 1;
             i <= LevelCampaign.TotalLevels; i++)
        {
            int level = i;

            LevelButtonItem item = Instantiate(
                levelButtonPrefab, content);

            bool unlocked =
                level <= LevelCampaign.UnlockedLevel;

            item.Setup(level, unlocked, () =>
            {
                AudioManager.Instance?.ButtonClick();

                LevelCampaign.LoadSelectedLevel(level);
            });
        }
    }
}