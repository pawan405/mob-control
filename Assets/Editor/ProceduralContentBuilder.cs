using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public sealed class ProceduralContentBuilder : IPreprocessBuildWithReport
{
    private const string CatalogPath = "Assets/Resources/ProceduralContent.asset";
    private const string Monsters = "Assets/boss/Stylized3DMonster/";
    private const string Frog = "Assets/boss/AngeloMaN87/Inca Pack (Pixelated Texture)/";
    public int callbackOrder => 0;

    static ProceduralContentBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                !AssetDatabase.LoadAssetAtPath<ProceduralContentCatalog>(CatalogPath)) Build();
        };
    }

    public void OnPreprocessBuild(BuildReport report) => Build();

    [MenuItem("Tools/Procedural/Refresh Content Catalog")]
    public static void Build()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ProceduralContentCatalog>(CatalogPath);
        bool create = !catalog;
        if (create) catalog = ScriptableObject.CreateInstance<ProceduralContentCatalog>();
        var shared = AssetDatabase.FindAssets("t:AnimationClip", new[] { Monsters + "Anim" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).Distinct().ToArray();
        var bosses = new List<ProceduralContentCatalog.Boss>();
        AddBoss(bosses, Monsters + "Monster37/Prefab/Monster37_01.prefab", Monsters + "Monster37/Monster37.fbx", "dungeon", shared, "Assets/Resources/ProceduralBossTextures/Monster37_converted.png");
        AddBoss(bosses, Monsters + "Monster40/Prefab/Monster40_01.prefab", Monsters + "Monster40/Monster40.fbx", "desert", shared, "Assets/Resources/ProceduralBossTextures/Monster40_converted.png");
        AddBoss(bosses, Monsters + "Monster41/Prefab/Monster41_01.prefab", Monsters + "Monster41/Monster41.fbx", "snow", shared, Monsters + "Monster41/ShaderTexture/Monster41_01.png");
        AddBoss(bosses, Monsters + "Monster42/Prefab/Monster42_01.prefab", Monsters + "Monster42/Monster42.fbx", "island", shared, Monsters + "Monster42/ShaderTexture/Monster42_01.png");
        AddBoss(bosses, Frog + "Prefabs/FrogMarauder.prefab", Frog + "Models/FrogMarauder.fbx", "nature", Array.Empty<AnimationClip>(), "0184d1df8dfeb574e86d7b12c0e1cd99");
        catalog.bosses = bosses.ToArray();
        catalog.arrowEnemyBunch = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PREFABS/Arrow_enemy_bunch.prefab");
        var scenery = new List<ProceduralContentCatalog.Scenery>();
        void Add(string path, string theme, string kind)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Resolve(path, "t:Prefab"));
            if (prefab) scenery.Add(new ProceduralContentCatalog.Scenery { prefab = prefab, theme = theme, kind = kind });
            else Debug.LogWarning("Procedural scenery missing: " + path);
        }
        const string desert = "Assets/environment/Desert_Village_LowPoly_HDRP/Prefabs/";
        for (int i = 1; i <= 4; i++) Add(desert + "Desert_Village_House_" + i + ".prefab", "desert", "building");
        for (int i = 1; i <= 2; i++) Add(desert + "Desert_Village_Palm_" + i + ".prefab", "desert", "tree");
        const string dungeon = "Assets/environment/AurynSky/Dungeon Pack/Prefabs/Blue/";
        Add(dungeon + "CastleBlueD.prefab", "dungeon", "building");
        Add(dungeon + "Pillar01Blue.prefab", "dungeon", "pillar");
        Add(dungeon + "Pillar02Blue.prefab", "dungeon", "pillar");
        const string stone = "Assets/environment/Gridness Studios/Elementary Dungeon Pack Lite/Prefabs/";
        Add(stone + "Flag.004.prefab", "dungeon", "wallDecor");
        Add(stone + "Torch.001.prefab", "dungeon", "wallDecor");
        const string winter = "Assets/environment/Lowpoly Forest Pack Winter/Prefabs/";
        Add(winter + "Building 1.prefab", "snow", "building");
        for (int i = 1; i <= 4; i++) Add(winter + "Winter Pine Tree " + i + ".prefab", "snow", "tree");
        const string island = "Assets/environment/Palmov Island/Low Poly Cartoon Mini Pack Free/Prefabs/";
        Add(island + "Houses/house_big.prefab", "island", "building");
        Add(island + "Houses/house_small.prefab", "island", "building");
        Add(island + "Trees/oval_tree.prefab", "island", "tree");
        Add(island + "Trees/pine_tree.prefab", "island", "tree");
        const string nature = "Assets/player/3D set of stylized nature - GHIBLI style/Art/Prefabs/";
        for (int i = 1; i <= 5; i++) Add(nature + "Tree_0" + i + ".prefab", "nature", "tree");
        for (int i = 1; i <= 6; i++) Add(nature + "Rock_0" + i + ".prefab", "nature", "rock");
        catalog.scenery = scenery.ToArray();
        if (create) AssetDatabase.CreateAsset(catalog, CatalogPath);
        else EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log($"Procedural catalog ready with {catalog.bosses.Length} bosses and {catalog.scenery.Length} scenery prefabs.");
    }

    private static void AddBoss(List<ProceduralContentCatalog.Boss> entries, string prefabPath,
        string modelPath, string theme, AnimationClip[] shared, string texturePath)
    {
        prefabPath = Resolve(prefabPath, "t:Prefab");
        modelPath = Resolve(modelPath, "t:Model");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (!prefab) { Debug.LogWarning("Procedural boss missing: " + prefabPath); return; }
        var animator = prefab.GetComponentInChildren<Animator>(true);
        Transform rig = animator ? animator.transform : prefab.transform;
        var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
            .Concat(shared).Where(c => c && !c.legacy && !c.name.StartsWith("__preview__")).ToArray();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath) ?? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(texturePath));
        if (!texture) Debug.LogWarning("Boss texture missing: " + texturePath);
        AnimationClip Pick(params string[] keywords) => clips
            .Where(c => keywords.Any(k => c.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
            .Select(c => new { clip = c, score = Compatibility(c, animator, rig) })
            .Where(x => x.score >= 0.8f).OrderByDescending(x => x.score)
            .ThenBy(x => x.clip.name, StringComparer.Ordinal).Select(x => x.clip).FirstOrDefault();
        entries.Add(new ProceduralContentCatalog.Boss
        {
            prefab = prefab, theme = theme, idle = Pick("idle"),
            attack = Pick("attack", "slash", "strike", "punch", "kick"), baseTexture = texture,
            death = Pick("die", "death", "dead")
        });
    }

    private static string Resolve(string path, string filter)
    {
        if (AssetDatabase.LoadMainAssetAtPath(path)) return path;
        string name = Path.GetFileNameWithoutExtension(path);
        return AssetDatabase.FindAssets(name + " " + filter).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => string.Equals(Path.GetFileNameWithoutExtension(p), name, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p, StringComparer.Ordinal).FirstOrDefault() ?? path;
    }

    private static float Compatibility(AnimationClip clip, Animator animator, Transform rig)
    {
        if (clip.isHumanMotion) return animator && animator.avatar && animator.avatar.isHuman && animator.avatar.isValid ? 1f : 0f;
        var paths = AnimationUtility.GetCurveBindings(clip).Select(b => b.path)
            .Where(p => !string.IsNullOrEmpty(p)).Distinct().ToArray();
        if (paths.Length == 0) return 0f;
        return (float)paths.Count(p => rig.Find(p)) / paths.Length;
    }
}
