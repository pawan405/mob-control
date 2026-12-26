using UnityEngine;

// Ground queries for the authored New Scene road only.
internal static class NewSceneRoad
{
    private static readonly RaycastHit[] hits = new RaycastHit[64];

    internal static bool Applies(Component component) =>
        component.gameObject.scene.name == "New Scene";

    internal static bool TryGround(Vector3 position, float expectedY, out float height)
    {
        height = expectedY;
        int count = Physics.RaycastNonAlloc(
            new Vector3(position.x, expectedY + 3f, position.z),
            Vector3.down, hits, 7f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            string name = hit.collider.name;
            if (name != "SM_Rock_008" && name != "SM_Stone_slab") continue;
            if (hit.normal.y < 0.65f) continue;
            float difference = Mathf.Abs(hit.point.y - expectedY);
            if (difference >= best) continue;
            best = difference;
            height = hit.point.y;
        }
        return best < float.PositiveInfinity;
    }
    internal static Vector3 FormationTarget(Transform crowd, Vector3 localTarget,
        float spawnX, float rootGround, out float groundDelta)
    {
        Vector3 world = crowd.TransformPoint(localTarget);
        world.x = Mathf.Clamp(world.x, spawnX - 4.25f, spawnX + 4.25f);
        if (!TryGround(world, rootGround, out float ground))
        {
            world.x = crowd.position.x;
            world.z = Mathf.Clamp(world.z, crowd.position.z - 3f, crowd.position.z + 3f);
            if (!TryGround(world, rootGround, out ground)) ground = rootGround;
        }
        groundDelta = ground - rootGround;
        return crowd.InverseTransformPoint(world);
    }

    internal static void AlignLowPunchTraps(CrowdManager crowd)
    {
        if (!Applies(crowd)) return;
        var scene = crowd.gameObject.scene;
        var seen = new System.Collections.Generic.HashSet<Transform>();
        float centerX = crowd.transform.position.x;
        float expected = crowd.transform.position.y - 1.5f;
        foreach (var root in scene.GetRootGameObjects())
        foreach (var trap in root.GetComponentsInChildren<TrapDamage>(true))
        {
            if (trap.trapType != TrapDamage.TrapType.Punchtrap) continue;
            Transform node = trap.transform;
            while (node && !node.name.StartsWith("Punch Trap", System.StringComparison.OrdinalIgnoreCase))
                node = node.parent;
            if (!node || !seen.Add(node)) continue;
            Vector3 position = node.position;
            if (Mathf.Abs(position.x - centerX) <= 4.5f) continue;
            position.x = centerX + Mathf.Sign(position.x - centerX) * 3f;
            if (!TryGround(position, expected, out float ground)) continue;
            bool hasBounds = false;
            Bounds bounds = new Bounds();
            foreach (var renderer in node.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!renderer.enabled) continue;
                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (!hasBounds) continue;
            float bottom = bounds.min.y;
            position.y += ground + 0.03f - bottom;
            node.position = position;
        }
    }
}