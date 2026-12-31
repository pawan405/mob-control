using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class LevelButtonItem : MonoBehaviour
{
    public Button button;
    public TMP_Text levelNumber;
    public GameObject lockIcon;
    public Image buttonImage;

    public Color unlockedColor =
        new Color32(255, 203, 50, 255);

    public Color lockedColor =
        new Color32(72, 103, 133, 255);

    public void Setup(int level, bool unlocked,
                      Action onClick)
    {
        if (!button || !levelNumber || !buttonImage) return;

        levelNumber.text = level.ToString();

        if (lockIcon) lockIcon.SetActive(!unlocked);

        button.interactable = unlocked;

        buttonImage.color = unlocked
            ? unlockedColor
            : lockedColor;

        button.onClick.RemoveAllListeners();

        if (unlocked)
        {
            button.onClick.AddListener(
                () => onClick.Invoke());
        }
    }
}