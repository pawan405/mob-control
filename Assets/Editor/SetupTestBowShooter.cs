using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupTestBowShooter
{
    [MenuItem("Tools/Setup Test Bow Shooter")]
    public static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Test")
        {
            Debug.LogError("Open the Test scene before running bow setup.");
            return;
        }
        var roots = scene.GetRootGameObjects();
        var enemy = roots.FirstOrDefault(x => x.name == "CH_Emeny_01");
        var bow = roots.FirstOrDefault(x => x.name == "Mercenary_Bow");
        var arrow = roots.FirstOrDefault(x => x.name == "Mercenary_Arrow");
        if (!enemy || !bow || !arrow)
        {
            Debug.LogError("Test setup needs the CH_Emeny_01, Mercenary_Bow and Mercenary_Arrow roots.");
            return;
        }
        Transform Bone(string name) => enemy.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(x => x.name == name);
        var lu = Bone("upper_arm.L"); var lf = Bone("forearm.L"); var lh = Bone("hand.L");
        var ru = Bone("upper_arm.R"); var rf = Bone("forearm.R"); var rh = Bone("hand.R");
        if (!lu || !lf || !lh || !ru || !rf || !rh)
        {
            Debug.LogError("Could not locate the enemy arm bones. No changes made.", enemy);
            return;
        }
        Undo.RegisterFullObjectHierarchyUndo(enemy, "Set up test bow shooter");
        Undo.RegisterFullObjectHierarchyUndo(bow, "Attach bow");
        Undo.RegisterFullObjectHierarchyUndo(arrow, "Nock arrow");
        var shooter = Undo.AddComponent<TestBowShooter>(enemy);
        shooter.leftUpper = lu; shooter.leftForearm = lf; shooter.leftHand = lh;
        shooter.rightUpper = ru; shooter.rightForearm = rf; shooter.rightHand = rh;
        shooter.bow = bow.transform; shooter.nockedArrow = arrow.transform;
        Undo.SetTransformParent(bow.transform, lh, "Attach bow to left hand");
        bow.transform.position = lh.position;
        bow.transform.rotation = enemy.transform.rotation;
        Undo.SetTransformParent(arrow.transform, bow.transform, "Nock arrow");
        arrow.transform.position = bow.transform.position;
        arrow.transform.rotation = enemy.transform.rotation;
        foreach (var col in arrow.GetComponentsInChildren<Collider>(true))
        {
            Undo.RecordObject(col, "Disable arrow collider");
            col.enabled = false;
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(bow.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(arrow.transform);
        EditorUtility.SetDirty(shooter);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = enemy;
        Debug.Log("Test bow shooter attached. Press Play to preview.", enemy);
    }
}
