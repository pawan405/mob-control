using UnityEngine;
using UnityEngine.UI;

public class ResponsiveLevelGrid : MonoBehaviour
{
    public GridLayoutGroup grid;

    private void LateUpdate()
    {
        bool landscape = Screen.width > Screen.height;

        int columns = landscape ? 4 : 3;

        RectTransform rect =
            (RectTransform)grid.transform;

        float availableWidth =
            rect.rect.width
            - grid.padding.left
            - grid.padding.right
            - grid.spacing.x * (columns - 1);

        if (availableWidth <= 0)
            return;

        float cellWidth = availableWidth / columns;

        grid.constraintCount = columns;

        grid.cellSize = new Vector2(
            cellWidth,
            cellWidth * 0.78f);
    }
}