using System.Linq;
using UnityEngine;

// Install one archer formation in each generated level. Keep the authored finale
// available for the procedural boss encounter.
internal static class ProceduralArrowBunch
{
    internal static void Install(CrowdManager crowd, ProceduralContentCatalog catalog, Vector3 forward)
    {
        if (!crowd || !catalog || !catalog.arrowEnemyBunch) return;
        var roots = crowd.gameObject.scene.GetRootGameObjects();
        var bunches = roots.SelectMany(r => r.GetComponentsInChildren<EnemyBunchCollision>())
            .Where(b => b && b.isActiveAndEnabled).ToArray();
        float Progress(EnemyBunchCollision b) => Vector3.Dot(
            b.TryGetComponent(out Collider c) ? c.bounds.center : b.transform.position, forward);

        // An unmarked last bunch may be the finish encounter. Never replace it.
        var last = bunches.OrderByDescending(Progress).FirstOrDefault();
        var source = bunches.Where(b => !b.IsFinalEncounter && b != last)
            .OrderBy(Progress).FirstOrDefault();
        Bounds target;
        Quaternion rotation;
        float runnerHeight = 1.6f;
        if (source)
        {
            var skins = source.GetComponentsInChildren<SkinnedMeshRenderer>();
            var col = source.GetComponent<Collider>();
            if (skins.Length > 0)
            {
                target = skins[0].bounds;
                runnerHeight = Mathf.Max(0.5f, target.size.y);
                foreach (var skin in skins) target.Encapsulate(skin.bounds);
            }
            else if (col) target = col.bounds;
            else return;
            rotation = source.transform.rotation;
        }
        else
        {
            // With no spare bunch, add a formation before the finale.
            Vector3 point = last
                ? (last.TryGetComponent(out Collider finalCol) ? finalCol.bounds.center : last.transform.position) - forward * 10f
                : crowd.transform.position + forward * 18f;
            float ground = crowd.transform.position.y;
            if (last && last.TryGetComponent(out Collider groundCol)) ground = groundCol.bounds.min.y;
            point.y = ground + 0.8f;
            target = new Bounds(point, new Vector3(5f, 1.6f, 4f));
            rotation = Quaternion.LookRotation(-forward);
        }

        var instance = Object.Instantiate(catalog.arrowEnemyBunch, target.center, rotation);
        instance.name = "Procedural Arrow Enemy Bunch";
        var skinsNew = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (skinsNew.Length == 0)
        {
            Debug.LogWarning("Arrow enemy bunch has no skinned characters.");
            Object.Destroy(instance);
            return;
        }
        float scale = runnerHeight / Mathf.Max(0.01f, skinsNew[0].bounds.size.y);
        instance.transform.localScale *= scale;
        Bounds bounds = skinsNew[0].bounds;
        foreach (var skin in skinsNew) bounds.Encapsulate(skin.bounds);
        instance.transform.position += new Vector3(target.center.x - bounds.center.x,
            target.min.y - bounds.min.y, target.center.z - bounds.center.z);
        bounds.center += new Vector3(target.center.x - bounds.center.x,
            target.min.y - bounds.min.y, target.center.z - bounds.center.z);

        var box = instance.AddComponent<BoxCollider>();
        box.isTrigger = true;
        // Convert the world-aligned visual bounds into local space.
        Vector3 min = Vector3.one * float.PositiveInfinity;
        Vector3 max = Vector3.one * float.NegativeInfinity;
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
            Vector3 local = instance.transform.InverseTransformPoint(corner);
            min = Vector3.Min(min, local);
            max = Vector3.Max(max, local);
        }
        box.center = (min + max) * 0.5f;
        box.size = max - min;
        var body = instance.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        instance.AddComponent<EnemyBunchCollision>();
        if (source) source.gameObject.SetActive(false);
        Physics.SyncTransforms();
        Debug.Log("Procedural archer bunch installed in " + crowd.gameObject.scene.name);
    }
}