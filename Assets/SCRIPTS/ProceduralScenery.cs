using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal static class ProceduralScenery
{
    internal static void Apply(GameObject[] roots, ProceduralContentCatalog catalog, string theme, int level)
    {
        if (!catalog || catalog.scenery == null) return;
        if (theme == "bridge") theme = "island";
        var random = new System.Random(unchecked(level * 3571 + 49));
        if (theme == "dungeon") DressDungeonWalls(roots, catalog, random);
        var anchors = roots.SelectMany(r => r.GetComponentsInChildren<Transform>())
            .Select(t => (node: t, kind: Kind(t.name, theme)))
            .Where(x => x.kind != null && !x.node.GetComponentInChildren<GateController>(true)
                && !x.node.GetComponentInChildren<TrapDamage>(true)
                && !x.node.GetComponentInChildren<BossCollision>(true)
                && !x.node.GetComponentInChildren<EnemyBunchCollision>(true))
            .OrderBy(_ => random.Next()).ToArray();
        var replaced = new HashSet<Transform>();
        int count = 0;
        foreach (var anchor in anchors)
        {
            if (count >= 18) break;
            if (random.NextDouble() > 0.6) continue;
            bool nested = false;
            for (var p = anchor.node.parent; p; p = p.parent)
                if (replaced.Contains(p)) { nested = true; break; }
            if (nested) continue;
            var choices = catalog.scenery.Where(s => s != null && s.prefab &&
                s.theme == theme && s.kind == anchor.kind &&
                !anchor.node.name.StartsWith(s.prefab.name, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (choices.Length == 0) continue;
            var renderers = anchor.node.GetComponentsInChildren<Renderer>()
                .Where(r => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)).ToArray();
            if (renderers.Length == 0 || !BoundsOf(renderers, out Bounds target) ||
                target.size.y < 0.5f || target.size.magnitude > 35f) continue;
            var holder = new GameObject("Procedural scenery");
            holder.SetActive(false);
            holder.transform.SetParent(anchor.node.parent, false);
            var model = CopyVisual(choices[random.Next(choices.Length)].prefab, holder.transform);
            if (!model) { UnityEngine.Object.Destroy(holder); continue; }
            holder.transform.SetPositionAndRotation(Vector3.zero,
                Quaternion.Euler(0f, anchor.node.eulerAngles.y, 0f));
            holder.transform.localScale = Vector3.one;
            holder.SetActive(true);
            var visuals = model.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            if (!BoundsOf(visuals, out Bounds source) || source.size.y < 0.01f)
            { UnityEngine.Object.Destroy(holder); continue; }
            float scale = Mathf.Min(target.size.y / source.size.y,
                Mathf.Min(target.size.x / Mathf.Max(0.01f, source.size.x),
                          target.size.z / Mathf.Max(0.01f, source.size.z)));
            if (scale < 0.02f || scale > 100f)
            { UnityEngine.Object.Destroy(holder); continue; }
            holder.transform.localScale *= scale;
            BoundsOf(visuals, out source);
            holder.transform.position += new Vector3(target.center.x - source.center.x,
                target.min.y - source.min.y, target.center.z - source.center.z);
            foreach (var r in renderers) r.enabled = false;
            replaced.Add(anchor.node);
            count++;
        }
        Debug.Log($"Procedural scenery: {count} replacements in {theme}.");
    }

    private static void DressDungeonWalls(GameObject[] roots, ProceduralContentCatalog catalog, System.Random random)
    {
        var crowd = roots.SelectMany(r => r.GetComponentsInChildren<CrowdManager>()).FirstOrDefault();
        var player = crowd ? crowd.GetComponent<PlayerControl>() : null;
        var choices = catalog.scenery.Where(s => s != null && s.prefab &&
            s.theme == "dungeon" && s.kind == "wallDecor").ToArray();
        if (!player || choices.Length == 0) return;
        Vector3 forward = player.followSpawnHeading
            ? Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
        var walls = roots.SelectMany(r => r.GetComponentsInChildren<Transform>())
            .Where(t => t.name.StartsWith("Wall_Chiseled", StringComparison.OrdinalIgnoreCase))
            .OrderBy(_ => random.Next()).ToArray();
        int count = 0;
        foreach (var wall in walls)
        {
            if (count >= 14) break;
            var renderers = wall.GetComponentsInChildren<MeshRenderer>().Cast<Renderer>().ToArray();
            if (!BoundsOf(renderers, out Bounds bounds) || bounds.size.y < 1f || bounds.size.magnitude > 25f) continue;
            float lateral = Vector3.Dot(bounds.center - crowd.transform.position, side);
            float extent = Vector3.Dot(bounds.extents, new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z)));
            if (Mathf.Abs(lateral) - extent < player.horizontalLimit + 0.8f) continue;
            float sign = Mathf.Sign(lateral);
            var holder = new GameObject("Dungeon wall decoration");
            holder.SetActive(false);
            CopyVisual(choices[random.Next(choices.Length)].prefab, holder.transform);
            holder.transform.rotation = Quaternion.LookRotation(-sign * side, Vector3.up);
            holder.SetActive(true);
            var visuals = holder.GetComponentsInChildren<Renderer>();
            if (!BoundsOf(visuals, out Bounds source) || source.size.y < 0.01f)
            { UnityEngine.Object.Destroy(holder); continue; }
            holder.transform.localScale = Vector3.one * (Mathf.Min(2.2f, bounds.size.y * 0.55f) / source.size.y);
            BoundsOf(visuals, out source);
            Vector3 face = bounds.center - sign * side * (extent + 0.06f);
            face.y = bounds.center.y + bounds.size.y * 0.1f;
            holder.transform.position += face - source.center;
            count++;
        }
        Debug.Log($"Dungeon wall decorations: {count}.");
    }

    // Copy only static render data. Roadside dressing must never introduce
    // colliders, gameplay scripts, or animation events into the playable lane.
    private static GameObject CopyVisual(GameObject prefab, Transform parent)
    {
        var excluded = new HashSet<Renderer>();
        foreach (var lod in prefab.GetComponentsInChildren<LODGroup>(true))
        {
            var levels = lod.GetLODs();
            for (int i = 1; i < levels.Length; i++)
                foreach (var renderer in levels[i].renderers) excluded.Add(renderer);
        }
        GameObject Copy(Transform source, Transform destination)
        {
            var go = new GameObject(source.name);
            go.transform.SetParent(destination, false);
            go.transform.localPosition = source.localPosition;
            go.transform.localRotation = source.localRotation;
            go.transform.localScale = source.localScale;
            var filter = source.GetComponent<MeshFilter>();
            var renderer = source.GetComponent<MeshRenderer>();
            if (filter && filter.sharedMesh && renderer && renderer.enabled && !excluded.Contains(renderer))
            {
                go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var copy = go.AddComponent<MeshRenderer>();
                copy.sharedMaterials = renderer.sharedMaterials;
                copy.shadowCastingMode = renderer.shadowCastingMode;
                copy.receiveShadows = renderer.receiveShadows;
            }
            foreach (Transform child in source) if (child.gameObject.activeSelf) Copy(child, go.transform);
            return go;
        }
        return Copy(prefab.transform, parent);
    }

    private static bool BoundsOf(Renderer[] renderers, out Bounds bounds)
    {
        bounds = new Bounds();
        if (renderers.Length == 0) return false;
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds.size.sqrMagnitude > 0.001f;
    }

    private static string Kind(string name, string theme)
    {
        string n = name.ToLowerInvariant();
        if (theme == "desert")
        {
            if (n.StartsWith("desert_village_house_") || n.StartsWith("ea04_bld_")) return "building";
            if (n.StartsWith("desert_village_palm_")) return "tree";
        }
        if (theme == "snow")
        {
            if (n.StartsWith("winter pine tree") || n.StartsWith("winter round tree")) return "tree";
            if (n.StartsWith("building 1")) return "building";
        }
        if (theme == "dungeon")
        {
            if (n.StartsWith("pillar01") || n.StartsWith("pillar02")) return "pillar";
        }
        if (theme == "island")
        {
            if (n.StartsWith("house_big") || n.StartsWith("house_small")) return "building";
            if (n.StartsWith("oval_tree") || n.StartsWith("pine_tree") || n.StartsWith("tree01lod")) return "tree";
        }
        if (theme == "nature")
        {
            if (n.StartsWith("tree_0") || n.StartsWith("big tree")) return "tree";
            if (n.StartsWith("rock_0") || n.StartsWith("rock_1")) return "rock";
        }
        return null;
    }
}
