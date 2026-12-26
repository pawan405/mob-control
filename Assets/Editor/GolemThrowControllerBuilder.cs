using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
public static class GolemThrowControllerBuilder
{
    private const string Model = "Assets/Animation/Throw.fbx";
    private const string Controller = "Assets/Resources/GolemThrow.controller";

    static GolemThrowControllerBuilder()
    {
        EditorApplication.delayCall += EnsureController;
    }

    [MenuItem("Tools/Golem Throw/Build Controller")]
    public static void BuildController()
    {
        CreateController(true);
    }

    private static void EnsureController()
    {
        if (!AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller))
            CreateController(false);
    }

    private static void CreateController(bool rebuild)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        AnimationClip clip = null;
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Model))
        {
            if (!(asset is AnimationClip candidate) || candidate.name.StartsWith("__preview__")) continue;
            if (!clip || candidate.length > clip.length) clip = candidate;
        }
        if (!clip)
        {
            Debug.LogWarning("Golem throw: no animation clip found in " + Model);
            return;
        }
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
        if (controller && !rebuild) return;
        if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(Controller);
        var machine = controller.layers[0].stateMachine;
        AnimatorState state = null;
        foreach (var child in machine.states)
            if (child.state.name == "Throw") state = child.state;
        if (!state) state = machine.AddState("Throw");
        state.motion = clip;
        machine.defaultState = state;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }
}