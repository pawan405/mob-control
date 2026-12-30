
using System.Collections.Generic;
using UnityEngine;


public class CrowdManager : MonoBehaviour
{
    [Header("Player Settings")]
    public GameObject playerPrefab;
    [SerializeField] private GameObject gameOverPanel;
    [Min(0)] public int prewarmCount = 90;
    [Min(1)] public int runnersPerFrame = 3;
    private bool formationDirty;
    private PlayerControl roadMovement;
    private readonly Dictionary<GameObject, (float nextSample, float height)> roadSamples =
        new Dictionary<GameObject, (float, float)>();
    private Transform poolRoot;
    private readonly Stack<GameObject> inactiveRunners = new Stack<GameObject>();
    private readonly Dictionary<GameObject, Animator[]> runnerAnimators = new Dictionary<GameObject, Animator[]>();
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
        roadMovement = GetComponent<PlayerControl>();
        LevelCampaign.EnsureConfigured(this);
        if (gameOverPanel == null)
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
        handlesGameOver = gameOverPanel != null || gameObject.scene.name == "0 (1)" ||
            gameObject.scene.name == "desert" || LevelCampaign.Includes(gameObject.scene.name);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        poolRoot = new GameObject("RunnerPool").transform;
        poolRoot.SetParent(transform, false);
        poolRoot.gameObject.SetActive(false);
        if (playerPrefab != null)
        {
            StartCoroutine(PrewarmRunners());
        }
        RegisterExistingPlayers();
        RightHookContact.Install(this);
        DesertShooterSetup.Install(this);
        GolemStoneThrow.Install(this);
        BonusObstacleMotion.Install(gameObject.scene);
        SpikeRowDamage.Install(gameObject.scene);
        TrapDamage.InstallCutters(gameObject.scene);
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var obstacle in root.GetComponentsInChildren<Collider>(true))
        {
            if (obstacle.GetComponentInParent<TrapDamage>(true)) continue;
            for (var node = obstacle.transform; node != null; node = node.parent)
            {
                if (obstacle.isTrigger && obstacle.name == "hammer main" && node.name.StartsWith("PressTrap"))
                {
                    node.gameObject.AddComponent<TrapDamage>().trapType = TrapDamage.TrapType.PressTrap;
                    break;
                }
                if (!node.name.StartsWith("EA04_Env_Tree_Root_01c_PRE") &&
                    !node.name.StartsWith("EA04_Env_Rocks_")) continue;
                if (!obstacle.GetComponent<RunnerTrip>())
                    obstacle.gameObject.AddComponent<RunnerTrip>();
                break;
            }
        }
        ArrangeFormation();

        UpdatePlayerCountUI();

        Debug.Log("Blob Crowd Started: " + CurrentCount);
    }

    private System.Collections.IEnumerator PrewarmRunners()
    {
        int remaining = prewarmCount;
        while (remaining > 0)
        {
            yield return null;
            if (gameOver || !playerPrefab) yield break;
            int batch = Mathf.Min(remaining, Mathf.Max(1, runnersPerFrame));
            for (int i = 0; i < batch; i++)
                inactiveRunners.Push(CreateRunner());
            remaining -= batch;
        }
    }

    private void Update()
    {
        if (gameOver) return;
        // Enemy and boss collisions can destroy members directly.
        if (handlesGameOver && CurrentCount != displayedCount)
            UpdatePlayerCountUI();
        if (formationDirty) ArrangeFormation();
        MovePlayersIntoFormation();
    }

    private void RegisterExistingPlayers()
    {
        players.Clear();

        foreach (Transform child in transform)
        {
            if (child.gameObject.activeSelf && child.CompareTag("Player"))
            {
                players.Add(child.gameObject);
            }
        }
    }

    private GameObject CreateRunner()
    {
        GameObject runner = Instantiate(playerPrefab, poolRoot);
        runner.SetActive(false);
        runner.tag = "Player";
        runnerAnimators[runner] = runner.GetComponentsInChildren<Animator>(true);
        return runner;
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
            GameObject newPlayer = inactiveRunners.Count > 0 ? inactiveRunners.Pop() : CreateRunner();
            newPlayer.transform.SetParent(transform, false);
            newPlayer.transform.localRotation = playerPrefab.transform.localRotation;
            newPlayer.transform.localScale = playerPrefab.transform.localScale;

            newPlayer.transform.localPosition = new Vector3(
                Random.Range(-0.1f, 0.1f),
                groundOffset,
                Random.Range(-0.1f, 0.1f)
            );

            newPlayer.SetActive(true);
            foreach (Animator animator in runnerAnimators[newPlayer])
            {
                if (!animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) continue;
                animator.Rebind();
                animator.Update(0f);
            }
            players.Add(newPlayer);
        }

        ArrangeFormation();

        UpdatePlayerCountUI();

        Debug.Log("Players after adding: " + CurrentCount);
    }
    internal float LeadingProgress(Vector3 direction)
    {
        float leading = Vector3.Dot(transform.position, direction);
        foreach (var runner in players)
        {
            if (!runner || !runner.activeInHierarchy) continue;
            leading = Mathf.Max(leading, Vector3.Dot(runner.transform.position, direction));
        }
        return leading;
    }
    internal GameObject ClosestActiveRunner(Vector3 origin)
    {
        GameObject closest = null;
        float best = float.PositiveInfinity;
        foreach (var runner in players)
        {
            if (!runner || !runner.activeInHierarchy) continue;
            float distance = (runner.transform.position - origin).sqrMagnitude;
            if (distance >= best) continue;
            closest = runner;
            best = distance;
        }
        return closest;
    }

    internal bool IsActiveRunner(GameObject runner) =>
        runner && runner.activeInHierarchy && players.Contains(runner);

    public void RemoveHitRunner(GameObject runner)
    {
        if (gameOver || runner == null || !players.Remove(runner))
            return;

        targets.Remove(runner);
        velocities.Remove(runner);

        ReturnHitRunner(runner);
        formationDirty = true;
        UpdatePlayerCountUI();
    }

    public void BlastRunners(Vector3 origin, int damage)
    {
        int count = Mathf.Min(damage, CurrentCount);
        for (int i = 0; i < count; i++)
        {
            GameObject closest = null;
            float best = float.PositiveInfinity;
            foreach (var runner in players)
            {
                float distance = (runner.transform.position - origin).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                closest = runner;
            }
            if (!closest || !KickRunner(closest, origin)) break;
        }
    }

    public void TripRunner(GameObject runner)
    {
        if (gameOver || !players.Remove(runner)) return;
        targets.Remove(runner);
        velocities.Remove(runner);
        runner.transform.SetParent(null, true);
        formationDirty = true;
        StartCoroutine(FallInPlace(runner));
        UpdatePlayerCountUI(true);
    }

    private System.Collections.IEnumerator FallInPlace(GameObject runner)
    {
        var paused = new List<Animator>();
        foreach (var animator in runner.GetComponentsInChildren<Animator>())
        {
            if (!animator.enabled) continue;
            paused.Add(animator);
            animator.enabled = false;
        }
        Transform body = runner.transform;
        Vector3 start = body.position;
        Quaternion pose = body.rotation;
        float elapsed = 0f;
        while (elapsed < 1.4f && runner)
        {
            float t = Mathf.Clamp01(elapsed / 0.42f);
            float fall = t * t;
            body.SetPositionAndRotation(start + Vector3.up * (0.2f * fall),
                pose * Quaternion.Euler(-88f * fall, 0f, 0f));
            yield return null;
            elapsed += gameOver ? Time.unscaledDeltaTime : Time.deltaTime;
        }
        if (!runner) yield break;
        ReturnHitRunner(runner);
        foreach (var animator in paused) animator.enabled = true;
    }

    internal bool CutRunners(GameObject first, int damage)
    {
        if (gameOver || damage <= 0 || !IsActiveRunner(first)) return false;
        Vector3 impact = first.transform.position;
        var runner = first;
        for (int i = 0; i < damage && runner; i++)
        {
            players.Remove(runner);
            targets.Remove(runner);
            velocities.Remove(runner);
            runner.transform.SetParent(null, true);
            StartCoroutine(CutterSpin(runner, i));
            if (i + 1 < damage) runner = ClosestActiveRunner(impact);
        }
        formationDirty = true;
        UpdatePlayerCountUI(true);
        return true;
    }

    private System.Collections.IEnumerator CutterSpin(GameObject runner, int index)
    {
        var body = runner.transform;
        Vector3 start = body.position;
        Vector3 scale = body.localScale;
        Quaternion pose = body.rotation;
        float side = index % 2 == 0 ? 1f : -1f;
        Vector3 travel = transform.right * (side * (1.2f + 0.3f * (index % 3))) - transform.forward * 0.65f;
        Vector3 axis = transform.forward * -side;
        var paused = new List<Animator>();
        foreach (var animator in runner.GetComponentsInChildren<Animator>())
        {
            if (!animator.enabled) continue;
            animator.enabled = false;
            paused.Add(animator);
        }
        float duration = 0.36f + 0.045f * (index % 3);
        float elapsed = 0f;
        while (runner && elapsed < duration)
        {
            float t = elapsed / duration;
            body.SetPositionAndRotation(start + travel * t + Vector3.up * (3.6f * t - 2.8f * t * t),
                Quaternion.AngleAxis(300f * t, axis) * pose);
            body.localScale = scale * (1f - Mathf.SmoothStep(0f, 0.85f, Mathf.InverseLerp(0.6f, 1f, t)));
            yield return null;
            elapsed += gameOver ? Time.unscaledDeltaTime : Time.deltaTime;
        }
        if (!runner) yield break;
        var fx = EnemyBunchCollision.CreateBurstSystem(18);
        for (int j = 0; j < 18; j++)
        {
            fx.Emit(new ParticleSystem.EmitParams
            {
                position = body.position + UnityEngine.Random.insideUnitSphere * 0.15f,
                velocity = UnityEngine.Random.onUnitSphere * 2.6f + Vector3.up * 1.7f + travel,
                startColor = Color.Lerp(new Color(0.02f, 0.3f, 1f), Color.cyan, UnityEngine.Random.value),
                startLifetime = UnityEngine.Random.Range(0.25f, 0.48f),
                startSize = UnityEngine.Random.Range(0.09f, 0.22f)
            }, 1);
        }
        body.localScale = scale;
        ReturnHitRunner(runner);
        foreach (var animator in paused) animator.enabled = true;
    }

    public bool KickRunner(GameObject runner, Vector3 origin)
    {
        if (gameOver || !players.Remove(runner)) return false;
        targets.Remove(runner);
        velocities.Remove(runner);
        runner.transform.SetParent(null, true);
        StartCoroutine(FlyOut(runner, origin));
        formationDirty = true;
        UpdatePlayerCountUI(true);
        return true;
    }

    private System.Collections.IEnumerator FlyOut(GameObject runner, Vector3 origin)
    {
        Transform body = runner.transform;
        Vector3 start = body.position;
        Vector3 away = Vector3.ProjectOnPlane(start - origin, Vector3.up).normalized;
        if (away.sqrMagnitude < 0.01f) away = -transform.forward;
        Quaternion pose = body.rotation;
        Vector3 tumbleAxis = Vector3.Cross(Vector3.up, away);
        Animator[] animators = runner.GetComponentsInChildren<Animator>();
        var paused = new List<Animator>();
        foreach (var animator in animators)
            if (animator.enabled) { animator.enabled = false; paused.Add(animator); }
        float elapsed = 0f;
        while (elapsed < 0.8f && runner != null)
        {
            float t = Mathf.Clamp01(elapsed / 0.8f);
            body.position = start + away * (3f * t) + Vector3.up * (8f * t * (1f - t));
            body.rotation = Quaternion.AngleAxis(210f * t, tumbleAxis) * pose;
            yield return null;
            elapsed += gameOver ? Time.unscaledDeltaTime : Time.deltaTime;
        }
        if (runner == null) yield break;
        ReturnHitRunner(runner);
        foreach (var animator in paused) animator.enabled = true;
    }

    private void ReturnHitRunner(GameObject runner)
    {
        runner.SetActive(false);
        runner.transform.SetParent(poolRoot, false);

        if (!runnerAnimators.ContainsKey(runner))
            runnerAnimators[runner] = runner.GetComponentsInChildren<Animator>(true);

        inactiveRunners.Push(runner);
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
                player.SetActive(false);
                player.transform.SetParent(poolRoot, false);
                if (!runnerAnimators.ContainsKey(player))
                    runnerAnimators[player] = player.GetComponentsInChildren<Animator>(true);
                inactiveRunners.Push(player);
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
    private void UpdatePlayerCountUI(bool kicked = false)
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

        if (handlesGameOver && displayedCount == 0) EndGame(kicked);
    }

    internal void EndGame(bool kicked = false)
    {
        if (gameOver) return;
        gameOver = true;
        if (TryGetComponent(out PlayerControl movement)) movement.enabled = false;
        Time.timeScale = 0f;
        if (kicked)
            StartCoroutine(ShowAfterImpact());
        else
            ShowGameOver();
    }

    private System.Collections.IEnumerator ShowAfterImpact()
    {
        yield return new WaitForSecondsRealtime(0.8f);
        ShowGameOver();
    }

    private bool showFallback;

    private void ShowGameOver()
    {
        showFallback = true;
        if (gameOverRoot != null) gameOverRoot.gameObject.SetActive(true);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    private void OnGUI()
    {
        if (!showFallback || (gameOverPanel != null && gameOverPanel.activeInHierarchy)) return;
        var box = new Rect((Screen.width - 220) / 2f, (Screen.height - 100) / 2f, 220, 100);
        GUI.Box(box, "Game Over");
        if (GUI.Button(new Rect(box.x + 40, box.y + 45, 140, 35), "Restart"))
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        }
    }
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            gameObject.scene.name
        );
    }
    private void OnDestroy()
    {
        if (gameOver) Time.timeScale = 1f;
    }

    // ARRANGE CROWD FORMATION
    public void ArrangeFormation()
    {
        formationDirty = false;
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
                if ((candidate - used).sqrMagnitude < spacing * spacing)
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
            if (player == null || !targets.TryGetValue(player, out Vector3 target))
                continue;

            Transform playerTransform = player.transform;

            if (roadMovement && roadMovement.IsRoadAligned)
            {
                if (!roadSamples.TryGetValue(player, out var sample) || Time.time >= sample.nextSample)
                {
                    target = NewSceneRoad.FormationTarget(transform, target, roadMovement.SpawnX,
                        roadMovement.RoadHeight, out float delta);
                    sample = (Time.time + 0.15f + (Time.frameCount & 7) * 0.01f, delta);
                    roadSamples[player] = sample;
                }
                else
                {
                    Vector3 world = transform.TransformPoint(target);
                    world.x = Mathf.Clamp(world.x, roadMovement.SpawnX - 4.25f, roadMovement.SpawnX + 4.25f);
                    target = transform.InverseTransformPoint(world);
                }
                target.y += sample.height / Mathf.Max(0.001f, transform.lossyScale.y);
            }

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

