

//using System.Diagnostics;
using UnityEngine;

public class BossCollision : MonoBehaviour
{
    [Header("Boss Settings")]
    public int requiredPlayers = 7;

    private bool defeated = false;
    private CrowdManager opponent;
    private int hitsTaken;
    public bool BossDefeated => defeated;
    private void Awake()
    {
        if (gameObject.scene.name == "Desert 1" && name.StartsWith("SkullsInSombreros") &&
            !GetComponent<BossGunAttack>())
            gameObject.AddComponent<BossGunAttack>();
    }
    public bool Fighting => opponent && !defeated && opponent.CurrentCount > 0;

    public void BeginFight(CrowdManager crowd)
    {
        if (defeated || opponent || !crowd || crowd.CurrentCount == 0) return;
        if (!crowd.TryGetComponent(out PlayerControl movement)) return;
        opponent = crowd;
        movement.enabled = false;
    }

    public void Strike(Vector3 footPosition, int limit)
    {
        if (!Fighting) return;
        int losses = Mathf.Min(limit, Mathf.Max(1, requiredPlayers) - hitsTaken);
        for (int i = 0; i < losses && opponent.CurrentCount > 0; i++)
        {
            Transform nearest = null;
            float best = float.PositiveInfinity;
            foreach (Transform child in opponent.transform)
            {
                if (!child.gameObject.activeInHierarchy || !child.CompareTag("Player")) continue;
                float distance = (child.position - footPosition).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = child;
            }
            if (!nearest || !opponent.KickRunner(nearest.gameObject, transform.position)) break;
            hitsTaken++;
        }
        if (opponent.CurrentCount == 0 || hitsTaken < Mathf.Max(1, requiredPlayers)) return;
        defeated = true;
        Debug.Log("Boss defeated. Crowd stopped.");
        StartCoroutine(FinishLevel(0.85f));
    }

    [SerializeField] private GameObject levelCompletePanel;

    private System.Collections.IEnumerator FinishLevel(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (opponent && opponent.CurrentCount > 0)
        {
            if (levelCompletePanel)
                levelCompletePanel.SetActive(true);
            else
            {
                var texture = Resources.Load<Texture2D>("NextLevelPanel");
                if (texture)
                {
                    var canvas = new GameObject("Victory Canvas", typeof(Canvas)).GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 500;
                    var image = new GameObject("Level Complete", typeof(UnityEngine.UI.RawImage)).GetComponent<UnityEngine.UI.RawImage>();
                    image.transform.SetParent(canvas.transform, false);
                    image.texture = texture;
                    image.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
                    image.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
                    image.rectTransform.sizeDelta = Vector2.zero;
                    var art = new GameObject("Artwork", typeof(UnityEngine.UI.RawImage)).GetComponent<UnityEngine.UI.RawImage>();
                    art.transform.SetParent(image.transform, false);
                    image.enabled = false;
                    art.texture = texture;
                    var fit = art.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
                    fit.aspectRatio = (float)texture.width / texture.height;
                    fit.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
                }
            }
        }
        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (defeated)
            return;

        PlayerControl player =
            other.GetComponentInParent<PlayerControl>();

        if (player == null)
            return;

        CrowdManager crowd = player.GetComponent<CrowdManager>();
        if (crowd == null) return;
        int playerCount = crowd.CurrentCount;
        if (TryGetComponent(out MmaKickContact kick) && kick.isActiveAndEnabled)
        {
            BeginFight(crowd);
            return;
        }

        Debug.Log("Player Count: " + playerCount);
        Debug.Log("Required Players: " + requiredPlayers);

        if (playerCount >= requiredPlayers)
        {
            // Player wins
            defeated = true;

            int remainingPlayers =
                playerCount - requiredPlayers;

            crowd.RemovePlayers(requiredPlayers);

            Debug.Log("BOSS DEFEATED!");
            Debug.Log("Remaining Players: " + remainingPlayers);

            opponent = crowd;
            player.enabled = false;
            StartCoroutine(FinishLevel(1f));
        }
        else
        {
            // Player loses
            Debug.Log("PLAYER DEFEATED!");
            player.enabled = false;

            // Stop player movement
            Debug.Log("GAME OVER!");
        }
    }
}
