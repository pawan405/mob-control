using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal static class DungeonShadowComparison
{
    static readonly Dictionary<Renderer, ShadowCastingMode> original = new Dictionary<Renderer, ShadowCastingMode>();
    static float timeScale;
    static int firstFrame;
    static double start, baseline;
    static bool measuringOff;

    [MenuItem("Tools/Dungeon/Compare Runner Shadows")]
    static void Compare()
    {
        if (!Application.isPlaying || original.Count > 0) return;
        var crowd = Object.FindFirstObjectByType<CrowdManager>();
        if (!crowd || crowd.gameObject.scene.name != "dungeon")
        {
            Debug.LogWarning("Open dungeon in Play Mode first.");
            return;
        }
        foreach (Transform runner in crowd.transform)
        {
            if (!runner.gameObject.activeInHierarchy || !runner.CompareTag("Player")) continue;
            foreach (var renderer in runner.GetComponentsInChildren<Renderer>())
                original[renderer] = renderer.shadowCastingMode;
        }
        if (original.Count == 0) return;
        timeScale = Time.timeScale;
        Time.timeScale = 0;
        measuringOff = false;
        BeginPhase();
        EditorApplication.update += Sample;
        EditorApplication.playModeStateChanged += ModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += Restore;
    }

    static void BeginPhase()
    {
        firstFrame = Time.frameCount;
        start = -1;
    }

    static void Sample()
    {
        int elapsed = Time.frameCount - firstFrame;
        if (start < 0)
        {
            if (elapsed < 30) return;
            firstFrame = Time.frameCount;
            start = EditorApplication.timeSinceStartup;
            return;
        }
        if (elapsed < 120) return;
        double ms = 1000 * (EditorApplication.timeSinceStartup - start) / elapsed;
        if (measuringOff)
        {
            Debug.Log($"Dungeon runner shadows: original {baseline:F2} ms/frame, off {ms:F2} ms/frame (Editor).");
            Restore();
            return;
        }
        baseline = ms;
        foreach (var entry in original)
            if (entry.Key) entry.Key.shadowCastingMode = ShadowCastingMode.Off;
        measuringOff = true;
        BeginPhase();
    }

    static void ModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) Restore();
    }

    static void Restore()
    {
        EditorApplication.update -= Sample;
        EditorApplication.playModeStateChanged -= ModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload -= Restore;
        foreach (var entry in original)
            if (entry.Key) entry.Key.shadowCastingMode = entry.Value;
        original.Clear();
        Time.timeScale = timeScale;
    }
}
