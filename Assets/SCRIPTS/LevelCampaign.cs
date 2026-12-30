using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class LevelCampaign : MonoBehaviour
{
    private static readonly string[] Levels =
    {
        "level1", "level2", "LEVEL 3", "Level4", "desert", "Desert 1",
        "desert 2", "dungeon", "dungeon2", "snow", "road", "New Scene"
    };

    private const string Bonus = "Bonus";
    /// 
    public static int TotalLevels => Levels.Length;

    public static int UnlockedLevel =>
        PlayerPrefs.GetInt("UnlockedLevel", 1);

    public static void LoadSelectedLevel(int level)
    {
        if (level < 1 || level > Levels.Length)
            return;

        if (level > UnlockedLevel)
            return;

        string sceneName = Levels[level - 1];

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Scene not added: " + sceneName);
            return;
        }

        regularLevel = level;

        PlayerPrefs.SetInt("CurrentLevel", level);
        PlayerPrefs.Save();

        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }

    ///

    private static int regularLevel;
    private const string UnlockedLevelKey = "UnlockedLevel";
    private const string CurrentLevelKey = "CurrentLevel";
    private static LevelCampaign current;
    private PlayerControl player;
    private CrowdManager crowd;
    private GameObject victoryPanel;
    private Button nextButton;
    private Vector3 forward;
    private float finish;
    private bool stopAtBonusArch;
    private bool completed;
    private bool loading;
    private bool showFallback;


    internal static bool Includes(string scene) =>
        scene == Bonus || Array.IndexOf(Levels, scene) >= 0;

    internal static bool IsGenerated => regularLevel > Levels.Length;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCampaign()
    {
        current = null;
        regularLevel = 0;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => SceneManager.sceneLoaded += OnSceneLoaded;

    private static string SceneFor(int number) => Levels[(number - 1) % Levels.Length];

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Includes(scene.name) || mode != LoadSceneMode.Single) return;
        var manager = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<CrowdManager>())
            .FirstOrDefault(item => item.GetComponent<PlayerControl>());
        if (manager) EnsureConfigured(manager);
    }

    internal static void EnsureConfigured(CrowdManager manager)
    {
        var scene = manager.gameObject.scene;
        if (!Includes(scene.name) || (current && current.gameObject.scene == scene)) return;
        if (!manager.TryGetComponent(out PlayerControl movement)) return;
        if (scene.name == Bonus)
        {
            if (regularLevel == 0) regularLevel = 5;
        }
        else if (regularLevel == 0 || SceneFor(regularLevel) != scene.name)
        {
            regularLevel = Array.IndexOf(Levels, scene.name) + 1;
        }

        current = movement.gameObject.AddComponent<LevelCampaign>();
        current.player = movement;
        current.crowd = manager;
        current.Configure(scene.GetRootGameObjects());
    }

    private void Configure(GameObject[] roots)
    {
        // Register the knight and boxer before deciding where this level ends.
        SnowZombieAttack.Install(crowd);
        RightHookContact.Install(crowd);
        GolemStoneThrow.Install(crowd);
        NewSceneRoad.AlignLowPunchTraps(crowd);
        victoryPanel = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(item => item.name == "NextLevel")?.gameObject;
        if (victoryPanel)
        {
            victoryPanel.SetActive(false);
            nextButton = victoryPanel.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(item => string.Equals(item.name, "next", StringComparison.OrdinalIgnoreCase));
            if (nextButton) nextButton.onClick.AddListener(Advance);
        }

        forward = player.followSpawnHeading
            ? Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized : Vector3.forward;
        var gates = roots.SelectMany(root => root.GetComponentsInChildren<GateController>()).ToArray();
        var traps = roots.SelectMany(root => root.GetComponentsInChildren<TrapDamage>()).ToArray();
        if (IsGenerated && gameObject.scene.name != Bonus)
            ProceduralDungeon.Generate(gates, traps, forward, regularLevel);

        if (gameObject.scene.name == Bonus)
        {
            var arch = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(item => item.name == "Props_14");
            if (arch)
            {
                finish = Vector3.Dot(arch.position, forward) - 0.75f;
                stopAtBonusArch = true;
                return;
            }
        }
        var marker = roots.FirstOrDefault(root => root.name == "Finish");
        if (marker)
        {
            finish = Vector3.Dot(marker.transform.position, forward);
            return;
        }
        var bosses = roots.SelectMany(root => root.GetComponentsInChildren<BossCollision>()).ToArray();
        var bunches = roots.SelectMany(root => root.GetComponentsInChildren<EnemyBunchCollision>()).ToArray();
        var lastBunch = bunches.FirstOrDefault(bunch => bunch.IsFinalEncounter);
        if (!lastBunch && bunches.Length > 0)
        {
            float lastGate = gates.Select(gate => Progress(gate)).DefaultIfEmpty(float.NegativeInfinity).Max();
            lastBunch = bunches.OrderByDescending(bunch => Progress(bunch)).First();
            if (Progress(lastBunch) <= lastGate ||
                bosses.Any(boss => Progress(boss) >= Progress(lastBunch)))
                lastBunch = null;
        }
        if (lastBunch) lastBunch.MarkFinalEncounter();
        if (lastBunch)
            foreach (var boss in bosses)
                if (boss.GetComponent<RightHookContact>() && Progress(boss) < Progress(lastBunch))
                    boss.ConfigureAsRoadEncounter();
        if (lastBunch || bosses.Length > 0)
        {
            finish = float.PositiveInfinity;
            return;
        }

        finish = gates.Cast<Component>().Concat(traps).Concat(bunches)
            .Select(Progress).DefaultIfEmpty(float.PositiveInfinity).Max() + 4f;
    }

    private float Progress(Component item) => Vector3.Dot(
        item.TryGetComponent(out Collider box) ? box.bounds.center : item.transform.position, forward);

    private void Update()
    {
        if (completed || !player.enabled || crowd.CurrentCount <= 0) return;

        if (stopAtBonusArch)
        {
            float leading = crowd.LeadingProgress(forward);
            if (leading < finish) return;
            // Correct the last physics step so the front runner stays before the arch.
            if (player.TryGetComponent(out Rigidbody body))
            {
                body.position -= forward * (leading - finish);
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            TryComplete(crowd);
            return;
        }

        if (Vector3.Dot(player.transform.position, forward) >= finish)
            TryComplete(crowd);
    }

    internal static bool TryComplete(CrowdManager winner)
    {
        EnsureConfigured(winner);
        if (!current || current.crowd != winner || winner.CurrentCount <= 0) return false;
        if (current.completed) return true;
        //current.completed = true;
        //current.player.enabled = false;
        //Time.timeScale = 0f;
        //current.StartCoroutine(current.ShowVictory());

        current.completed = true;

        //

        if (current.gameObject.scene.name != Bonus)
        {
            int unlocked = PlayerPrefs.GetInt(
                "UnlockedLevel", 1);

            PlayerPrefs.SetInt(
                "UnlockedLevel",
                Mathf.Max(unlocked, regularLevel + 1));

            PlayerPrefs.Save();
        }

        //
        int completedLevel = regularLevel;

        // Unlock the next regular level.
        // Bonus stages do not independently unlock a level.
        if (gameObjectSceneIsNotBonus(current))
        {
            int unlocked = PlayerPrefs.GetInt(
                UnlockedLevelKey, 1
            );

            PlayerPrefs.SetInt(
                UnlockedLevelKey,
                Mathf.Max(unlocked, completedLevel + 1)
            );

            PlayerPrefs.Save();
        }

        current.player.enabled = false;
        Time.timeScale = 0f;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.WinSound();
        }

        current.StartCoroutine(current.ShowVictory());
        return true;
    }

    private IEnumerator ShowVictory()
    {
        yield return new WaitForSecondsRealtime(0.55f);
        if (victoryPanel && nextButton)
        {
            // The artwork and button can sit inside an inactive child of NextLevel.
            for (Transform node = nextButton.transform; node != victoryPanel.transform; node = node.parent)
                node.gameObject.SetActive(true);
            victoryPanel.SetActive(true);
        }
        else
        {
            showFallback = true;
        }
    }

    private void OnGUI()
    {
        if (!showFallback) return;
        var panel = new Rect((Screen.width - 240f) * 0.5f, (Screen.height - 110f) * 0.5f, 240f, 110f);
        string title = gameObject.scene.name == Bonus ? "Bonus Complete" : $"Level {regularLevel} Complete";
        GUI.Box(panel, title);
        if (GUI.Button(new Rect(panel.x + 25f, panel.y + 48f, 190f, 42f), "Next Level"))
            Advance();
    }

    //private void Advance()
    //{
    //    if (!completed || loading) return;
    //    bool enterBonus = gameObject.scene.name != Bonus && regularLevel % 5 == 0;
    //    int nextLevel = regularLevel + (enterBonus ? 0 : 1);
    //    string destination = enterBonus ? Bonus : SceneFor(nextLevel);
    //    if (!Application.CanStreamedLevelBeLoaded(destination))
    //    {
    //        Debug.LogError($"Add {destination} to the active build profile scene list.", this);
    //        return;
    //    }
    //    loading = true;
    //    regularLevel = nextLevel;
    //    Time.timeScale = 1f;
    //    //
    //    PlayerPrefs.SetInt(
    //    CurrentLevelKey,
    //    regularLevel
    //    );

    //    PlayerPrefs.Save();
    //    //
    //    SceneManager.LoadScene(destination);
    //}

    private void Advance()
    {
        if (!completed || loading) return;

        bool enterBonus =
            gameObject.scene.name != Bonus
            && regularLevel % 5 == 0;

        int nextLevel =
            regularLevel + (enterBonus ? 0 : 1);

        string destination =
            enterBonus ? Bonus : SceneFor(nextLevel);

        if (!Application.CanStreamedLevelBeLoaded(destination))
        {
            Debug.LogError(
                $"Add {destination} to the active build profile scene list.",
                this
            );

            return;
        }

        loading = true;

        // Stop victory audio
        AudioManager.Instance?.StopSFX();

        // Play button click sound
        AudioManager.Instance?.ButtonClick();

        regularLevel = nextLevel;

        Time.timeScale = 1f;

        SceneManager.LoadScene(destination);
    }

    private void OnDestroy()
    {
        if (current != this) return;
        current = null;
        if (completed) Time.timeScale = 1f;
    }

    private static bool gameObjectSceneIsNotBonus(
    LevelCampaign campaign)
    {
        return campaign.gameObject.scene.name != Bonus;
    }
}
