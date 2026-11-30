
using System.Collections.Generic;
using UnityEngine;


public class CrowdManager : MonoBehaviour
{
    [Header("Player Settings")]
    public GameObject playerPrefab;
    [SerializeField] private GameObject gameOverPanel;
    private Transform gameOverRoot;
    private bool handlesGameOver;
    private bool gameOver;
    private int displayedCount;

    [Header("Blob Formation Settings")]
    [Min(0.1f)]
    public float spacing = 0.8f;

    [Min(0.1f)]
    public float minimumRadius = 0.9f;

    [Min(0.01f)]
    public float blendSpeed = 8f;

    [Header("Ground Alignment")]
    public float groundOffset = -0.45f;

    [Min(1)]
    public int placementAttempts = 100;

    private readonly List<GameObject> players =
        new List<GameObject>();

    private readonly Dictionary<GameObject, Vector3> targets =
        new Dictionary<GameObject, Vector3>();

    private readonly Dictionary<GameObject, Vector3> velocities =
        new Dictionary<GameObject, Vector3>();

    public int CurrentCount
    {
        get
        {
            players.RemoveAll(p => p == null);
            return players.Count;
        }
    }

    private void Start()
    {
        handlesGameOver = gameOverPanel != null || gameObject.scene.name == "0 (1)";
        if (handlesGameOver && gameOverPanel == null)
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                {
                    if (item.name != "GameOver") continue;
                    gameOverRoot = item;
                    Transform panel = item.Find("Panel");
                    gameOverPanel = panel != null ? panel.gameObject : item.gameObject;
                    break;
                }
                if (gameOverPanel != null) break;
            }
        }
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        RegisterExistingPlayers();
        ArrangeFormation();

        UpdatePlayerCountUI();

        Debug.Log("Blob Crowd Started: " + CurrentCount);
    }

    private void Update()
    {
        if (gameOver) return;
        // Enemy and boss collisions can destroy members directly.
        if (handlesGameOver && CurrentCount != displayedCount)
            UpdatePlayerCountUI();
        MovePlayersIntoFormation();
    }

    private void RegisterExistingPlayers()
    {
        players.Clear();

        foreach (Transform child in transform)
        {
            if (child.CompareTag("Player"))
            {
                players.Add(child.gameObject);
            }
        }
    }

    // ADD PLAYERS
    public void AddPlayers(int amount)
    {
        if (gameOver || amount <= 0)
            return;

        if (playerPrefab == null)
        {
            Debug.LogError("Player Prefab is not assigned!");
            return;
        }

        for (int i = 0; i < amount; i++)
        {
            GameObject newPlayer = Instantiate(
                playerPrefab,
                transform
            );

            newPlayer.tag = "Player";

            newPlayer.transform.localPosition = new Vector3(
                Random.Range(-0.1f, 0.1f),
                groundOffset,
                Random.Range(-0.1f, 0.1f)
            );

            players.Add(newPlayer);
        }

        ArrangeFormation();

        UpdatePlayerCountUI();

        Debug.Log("Players after adding: " + CurrentCount);
    }

    // REMOVE PLAYERS
    public void RemovePlayers(int amount)
    {
        if (amount <= 0)
            return;

        int removeCount = Mathf.Min(amount, CurrentCount);

        for (int i = 0; i < removeCount; i++)
        {
            int index = players.Count - 1;
            GameObject player = players[index];

            players.RemoveAt(index);

            if (player != null)
            {
                targets.Remove(player);
                velocities.Remove(player);
                Destroy(player);
            }
        }

        ArrangeFormation();

        UpdatePlayerCountUI();

        Debug.Log("Players after removing: " + CurrentCount);
    }

    // MULTIPLY PLAYERS
    public void MultiplyPlayers(int multiplier)
    {
        if (multiplier <= 0)
            return;

        int oldCount = CurrentCount;
        int targetCount = oldCount * multiplier;

        AddPlayers(targetCount - oldCount);
    }

    // DIVIDE PLAYERS
    public void DividePlayers(int divisor)
    {
        if (divisor <= 0)
            return;

        int oldCount = CurrentCount;
        int targetCount = oldCount / divisor;

        RemovePlayers(oldCount - targetCount);
    }

    // UPDATE UI COUNTER
    private void UpdatePlayerCountUI()
    {
        displayedCount = CurrentCount;
        if (PlayerCountManager.Instance != null)
        {
            PlayerCountManager.Instance.SetPlayerCount(displayedCount);
        }
        else
        {
            Debug.LogWarning("PlayerCountManager instance not found!");
        }

        if (!handlesGameOver || displayedCount != 0 || gameOver) return;
        gameOver = true;
        if (TryGetComponent(out PlayerControl movement)) movement.enabled = false;
        if (gameOverRoot != null) gameOverRoot.gameObject.SetActive(true);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void OnGUI()
    {
        if (!gameOver || (gameOverPanel != null && gameOverPanel.activeInHierarchy)) return;
        var box = new Rect((Screen.width - 220) / 2f, (Screen.height - 100) / 2f, 220, 100);
        GUI.Box(box, "Game Over");
        if (GUI.Button(new Rect(box.x + 40, box.y + 45, 140, 35), "Restart"))
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        }
    }

    private void OnDestroy()
    {
        if (gameOver) Time.timeScale = 1f;
    }

    // ARRANGE CROWD FORMATION
    public void ArrangeFormation()
    {
        players.RemoveAll(p => p == null);

        targets.Clear();
        velocities.Clear();

        int count = CurrentCount;

        if (count == 0)
            return;

        float radius = Mathf.Max(
            minimumRadius,
            spacing * Mathf.Sqrt(count / Mathf.PI) * 1.25f
        );

        List<Vector3> usedPositions = new List<Vector3>();

        for (int i = 0; i < count; i++)
        {
            Vector3 position = FindFreePosition(
                radius,
                usedPositions
            );

            usedPositions.Add(position);

            GameObject player = players[i];

            targets[player] = position;
            velocities[player] = Vector3.zero;
        }
    }

    private Vector3 FindFreePosition(
        float radius,
        List<Vector3> usedPositions)
    {
        Vector3 candidate = Vector3.zero;

        for (int attempt = 0;
             attempt < placementAttempts;
             attempt++)
        {
            Vector2 randomPoint =
                Random.insideUnitCircle * radius;

            candidate = new Vector3(
                randomPoint.x,
                groundOffset,
                randomPoint.y
            );

            bool positionAvailable = true;

            foreach (Vector3 used in usedPositions)
            {
                if (Vector3.Distance(candidate, used) < spacing)
                {
                    positionAvailable = false;
                    break;
                }
            }

            if (positionAvailable)
                return candidate;
        }

        float angle = Random.Range(0f, Mathf.PI * 2f);

        float fallbackRadius = radius *
            Mathf.Sqrt(Random.value);

        return new Vector3(
            Mathf.Cos(angle) * fallbackRadius,
            groundOffset,
            Mathf.Sin(angle) * fallbackRadius
        );
    }

    // MOVE PLAYERS INTO FORMATION
    private void MovePlayersIntoFormation()
    {
        foreach (GameObject player in players)
        {
            if (player == null || !targets.ContainsKey(player))
                continue;

            Transform playerTransform = player.transform;

            Vector3 target = targets[player];

            Vector3 velocity = velocities[player];

            playerTransform.localPosition =
                Vector3.SmoothDamp(
                    playerTransform.localPosition,
                    target,
                    ref velocity,
                    1f / blendSpeed
                );

            velocities[player] = velocity;
        }
    }
}
