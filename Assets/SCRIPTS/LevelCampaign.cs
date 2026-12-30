using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public sealed class LevelCampaign : MonoBehaviour
{
    private static readonly string[] Levels =
    {
        "desert", "dungeon", "Desert 1", "dungeon2", "desert 2", "snow",
        "level1", "road", "level2", "New Scene", "LEVEL 3", "Level4"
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
    private GameObject runtimeOverlay;
    private ProceduralBossEncounter proceduralBoss;
    private Sprite roundedSprite;
    private Sprite artworkSprite;


    internal static bool Includes(string scene) =>
        scene == Bonus || Array.IndexOf(Levels, scene) >= 0;

    internal static string FirstLevel => Levels[0];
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

    private static string SceneFor(int number)
    {
        if (number <= Levels.Length) return Levels[(number - 1) % Levels.Length];

        // Start generated levels in the desert and rotate whole themes.
        // A coprime step visits every theme before the rotation repeats.
        int generatedIndex = number - Levels.Length - 1;
        int block = generatedIndex / Levels.Length;
        int index = (generatedIndex * 5 + block) % Levels.Length;
        return Levels[index];
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) RemoveDuplicateEventSystems(scene);
        if (!Includes(scene.name) || mode != LoadSceneMode.Single) return;
        var manager = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<CrowdManager>())
            .FirstOrDefault(item => item.GetComponent<PlayerControl>());
        if (manager) EnsureConfigured(manager);
    }

    private static void RemoveDuplicateEventSystems(Scene scene)
    {
        var systems = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<EventSystem>(true))
            .Where(system => system.isActiveAndEnabled).ToArray();
        if (systems.Length < 2) return;
#if ENABLE_INPUT_SYSTEM
        var keep = systems.FirstOrDefault(system =>
            system.TryGetComponent(out InputSystemUIInputModule input) && input.isActiveAndEnabled);
#else
        var keep = systems.FirstOrDefault(system => system.GetComponent<BaseInputModule>());
#endif
        if (!keep) keep = systems[0];
        foreach (var system in systems)
            if (system != keep) system.enabled = false;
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
            var buttons = victoryPanel.GetComponentsInChildren<Button>(true);
            nextButton = buttons.FirstOrDefault(item =>
                string.Equals(item.name, "next", StringComparison.OrdinalIgnoreCase)) ?? buttons.FirstOrDefault();
            if (nextButton) nextButton.onClick.AddListener(Advance);
        }

        forward = player.followSpawnHeading
            ? Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized : Vector3.forward;
        var gates = roots.SelectMany(root => root.GetComponentsInChildren<GateController>()).ToArray();
        var traps = roots.SelectMany(root => root.GetComponentsInChildren<TrapDamage>()).ToArray();
        if (IsGenerated && gameObject.scene.name != Bonus)
        {
            ProceduralDungeon.Generate(gates, traps, forward, regularLevel);
            var catalog = Resources.Load<ProceduralContentCatalog>("ProceduralContent");
            ProceduralScenery.Apply(roots, catalog, ProceduralContentCatalog.Theme(gameObject.scene.name), regularLevel);
            ProceduralArrowBunch.Install(crowd, catalog, forward);
            proceduralBoss = ProceduralBossEncounter.Install(crowd, forward, gates, traps, regularLevel);
            if (proceduralBoss)
            {
                finish = float.PositiveInfinity;
                return;
            }
        }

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
        var bosses = roots.SelectMany(root => root.GetComponentsInChildren<BossCollision>())
            .Where(boss => boss.isActiveAndEnabled).ToArray();
        var bunches = roots.SelectMany(root => root.GetComponentsInChildren<EnemyBunchCollision>())
            .Where(bunch => bunch.isActiveAndEnabled).ToArray();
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
        if (proceduralBoss && !proceduralBoss.Defeated) return;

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
        if (victoryPanel && nextButton && victoryPanel.GetComponentInParent<Canvas>(true))
        {
            // Restore the entire path to the Canvas, including inactive artwork.
            for (Transform node = nextButton.transform; node != victoryPanel.transform; node = node.parent)
                node.gameObject.SetActive(true);
            victoryPanel.SetActive(true);
            Canvas canvas = victoryPanel.GetComponentInParent<Canvas>(true);
            for (Transform node = victoryPanel.transform.parent; node != null; node = node.parent)
            {
                node.gameObject.SetActive(true);
                if (node == canvas.transform) break;
            }
            canvas.enabled = true;
            nextButton.interactable = true;
            if (!nextButton.gameObject.activeInHierarchy)
                CreateVictoryOverlay();
        }
        else
        {
            CreateVictoryOverlay();
        }
        EnsureEventSystem();
    }

    private static void EnsureEventSystem()
    {
        var events = EventSystem.current;
        if (!events)
        {
            var go = new GameObject("Victory EventSystem", typeof(EventSystem));
            events = go.GetComponent<EventSystem>();
        }
#if ENABLE_INPUT_SYSTEM
        var input = events.GetComponent<InputSystemUIInputModule>();
        if (!input)
        {
            var legacy = events.GetComponent<StandaloneInputModule>();
            if (legacy) legacy.enabled = false;
            input = events.gameObject.AddComponent<InputSystemUIInputModule>();
        }
        input.enabled = true;
#else
        if (!events.GetComponent<BaseInputModule>())
            events.gameObject.AddComponent<StandaloneInputModule>();
#endif
    }

    private void CreateVictoryOverlay()
    {
        if (runtimeOverlay) return;
        runtimeOverlay = new GameObject("Level Complete UI", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(runtimeOverlay, gameObject.scene);
        var canvas = runtimeOverlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = runtimeOverlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        Image shade = MakeImage("Backdrop", runtimeOverlay.transform, new Color(0.02f, 0.05f, 0.14f, 0.65f));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        Image panel = MakeImage("Panel", shade.transform, new Color(0.025f, 0.25f, 0.65f, 1f));
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var artwork = Resources.Load<Texture2D>("NextLevelPanel");
        if (artwork)
        {
            artworkSprite = Sprite.Create(artwork, new Rect(0, 0, artwork.width, artwork.height),
                new Vector2(0.5f, 0.5f));
            panel.sprite = artworkSprite;
            panel.color = Color.white;
            float height = 780f * artwork.height / artwork.width;
            Center(panel.rectTransform, new Vector2(780, height), Vector2.zero);
        }
        else
        {
            Center(panel.rectTransform, new Vector2(800, 490), Vector2.zero);
            Round(panel);
            string title = gameObject.scene.name == Bonus ? "BONUS COMPLETE!" : "LEVEL COMPLETE!";
            MakeLabel("Title", panel.transform, title, font, 64, new Vector2(760, 130), new Vector2(0, 110));
        }
        Image buttonImage = MakeImage("Next Level", panel.transform, new Color(0.18f, 0.72f, 0.05f, 1f));
        Center(buttonImage.rectTransform, new Vector2(570, 112),
            new Vector2(0, artwork ? -panel.rectTransform.sizeDelta.y * 0.385f : -115));
        Round(buttonImage);
        var button = buttonImage.gameObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(Advance);
        MakeLabel("Label", buttonImage.transform, "NEXT LEVEL", font, 44, new Vector2(550, 100), Vector2.zero);
    }

    private static Image MakeImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static void Center(RectTransform rect, Vector2 size, Vector2 offset)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
    }

    private static void MakeLabel(string name, Transform parent, string value, Font font,
        int size, Vector2 dimensions, Vector2 offset)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<Text>();
        Center(label.rectTransform, dimensions, offset);
        label.font = font;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = value;
    }

    private void Round(Image image)
    {
        if (!roundedSprite)
        {
            const int size = 48;
            const float radius = 12f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                byte alpha = (byte)(255f * Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy)));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            roundedSprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
        }
        image.sprite = roundedSprite;
        image.type = Image.Type.Sliced;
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
        if (runtimeOverlay) Destroy(runtimeOverlay);
        if (artworkSprite) Destroy(artworkSprite);
        if (roundedSprite)
        {
            var texture = roundedSprite.texture;
            Destroy(roundedSprite);
            if (texture) Destroy(texture);
        }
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
