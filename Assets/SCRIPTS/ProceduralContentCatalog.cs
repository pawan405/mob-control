using System;
using UnityEngine;

public sealed class ProceduralContentCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Boss
    {
        public GameObject prefab;
        public AnimationClip idle;
        public AnimationClip attack;
        public AnimationClip death;
        public Texture2D baseTexture;
        public string theme;
    }

    [Serializable]
    public sealed class Scenery
    {
        public GameObject prefab;
        public string theme;
        public string kind;
    }

    public GameObject arrowEnemyBunch;

    public Boss[] bosses = Array.Empty<Boss>();
    public Scenery[] scenery = Array.Empty<Scenery>();

    internal static string Theme(string scene)
    {
        string name = scene.ToLowerInvariant();
        if (name.Contains("desert")) return "desert";
        if (name.Contains("dungeon")) return "dungeon";
        if (name.Contains("snow")) return "snow";
        if (name == "road") return "island";
        if (name == "new scene") return "nature";
        return "bridge";
    }
}
