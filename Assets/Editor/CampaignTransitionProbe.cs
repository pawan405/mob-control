using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CampaignTransitionProbe
{
    private const string Active = "CampaignTransitionProbeActive";
    private const string Previous = "CampaignTransitionProbePrevious";
    private static readonly string[] Expected = { "New Scene", "level1", "level2", "LEVEL 3", "Bonus", "Level4" };
    private static readonly int[] Levels = { 12, 13, 14, 15, 15, 16 };
    private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.NonPublic;
    private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static string Report => @"C:\Users\pawan kumar\Documents\Codex\2026-11-28\ho\Unity-QA-Snow\campaign-12-16.txt";
    private static int step = -1;
    private static double loadedAt;
    private static bool finishSent;
    private static bool buttonSent;
    private static bool reported;

    static CampaignTransitionProbe()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += Changed;
        SceneManager.sceneLoaded += Loaded;
    }

    [MenuItem("Mob QA/Test Level 12 to 16")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty) return;
        SessionState.SetString(Previous, EditorSceneManager.GetActiveScene().path);
        SessionState.SetBool(Active, true);
        step = -1;
        File.WriteAllText(Report, "Live Unity Play Mode campaign transition test\n");
        EditorSceneManager.OpenScene("Assets/Scenes/New Scene.unity");
        EditorApplication.isPlaying = true;
    }

    private static void Write(string line) => File.AppendAllText(Report, line + "\n");

    private static void Changed(PlayModeStateChange change)
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (change == PlayModeStateChange.EnteredPlayMode && step < 0)
            Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        if (change != PlayModeStateChange.EnteredEditMode) return;
        SessionState.SetBool(Active, false);
        string scene = SessionState.GetString(Previous, "");
        if (!string.IsNullOrEmpty(scene))
            EditorApplication.delayCall += () => EditorSceneManager.OpenScene(scene);
    }

    private static void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || mode != LoadSceneMode.Single) return;
        step++;
        loadedAt = EditorApplication.timeSinceStartup;
        finishSent = false;
        buttonSent = false;
        reported = false;
        Write("Loaded scene: " + scene.name);
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Active, false) || step < 0) return;
        try { TickTest(); }
        catch (Exception error) { Stop("FAIL: " + error); }
    }

    private static void TickTest()
    {
        double elapsed = EditorApplication.timeSinceStartup - loadedAt;
        if (elapsed < 0.5) return;
        var name = SceneManager.GetActiveScene().name;
        if (step >= Expected.Length || name != Expected[step])
        {
            Stop("FAIL: unexpected scene " + name);
            return;
        }
        int level = (int)typeof(LevelCampaign).GetField("regularLevel", StaticFlags).GetValue(null);
        bool generated = (bool)typeof(LevelCampaign).GetProperty("IsGenerated", StaticFlags).GetValue(null);
        var campaign = UnityEngine.Object.FindFirstObjectByType<LevelCampaign>();
        var crowd = UnityEngine.Object.FindFirstObjectByType<CrowdManager>();
        if (!campaign || !crowd || level != Levels[step])
        {
            Stop("FAIL: campaign or player missing / wrong regular level " + level);
            return;
        }
        if (!reported)
        {
            reported = true;
            var gates = UnityEngine.Object.FindObjectsByType<GateController>(FindObjectsInactive.Exclude);
            var sample = string.Join(", ", gates.Take(6).Select(g => g.gateType + "=" + g.value));
            Write($"Confirmed {name} at regular level {level}; procedural counter={generated}; gates={gates.Length}; sample=[{sample}]");
            if (name != "Bonus" && level > 12 && (!generated || gates.Length == 0 ||
                gates.Any(g => g.gateType != GateController.GateType.Add || g.value < 5 || g.value > 13)))
            {
                Stop("FAIL: expected generated gate layout missing");
                return;
            }
            if (step == Expected.Length - 1)
            {
                Stop("PASS: 12 -> generated 13 -> 14 -> 15 -> Bonus -> generated 16");
                return;
            }
        }
        if (!finishSent)
        {
            finishSent = true;
            var method = typeof(LevelCampaign).GetMethod("TryComplete", StaticFlags);
            if (!(bool)method.Invoke(null, new object[] { crowd }))
                Stop("FAIL: finish trigger rejected in " + name);
            return;
        }
        if (buttonSent)
        {
            if (elapsed > 100) Stop("FAIL: no Next Level transition in " + name);
            return;
        }
        var button = (Button)typeof(LevelCampaign).GetField("nextButton", InstanceFlags).GetValue(campaign);
        if (button && button.isActiveAndEnabled && button.IsInteractable())
        {
            buttonSent = true;
            Write("Invoked authored Next Level button on " + name);
            button.onClick.Invoke();
        }
        else if ((bool)typeof(LevelCampaign).GetField("showFallback", InstanceFlags).GetValue(campaign))
        {
            buttonSent = true;
            Write("WAITING FOR GAME VIEW NEXT LEVEL CLICK on " + name);
        }
        else if (elapsed > 10)
        {
            Stop("FAIL: Next Level button did not appear on " + name);
        }
    }

    private static void Stop(string message)
    {
        Write(message);
        Debug.Log("Mob QA campaign: " + message);
        EditorApplication.isPlaying = false;
    }
}
