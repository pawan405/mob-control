using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SpikeRowDamage : MonoBehaviour
{
    private SpikeRowDamage row;
    private bool spent;

    internal static void Install(Scene scene)
    {
        var rows = new Dictionary<(Transform, int), SpikeRowDamage>();
        foreach (var root in scene.GetRootGameObjects())
        foreach (var anim in root.GetComponentsInChildren<Animator>(true))
        {
            var spikes = anim.transform;
            var tile = spikes.parent;
            if (spikes.name != "Props_2a" || !tile || !tile.name.StartsWith("Props_2")) continue;
            if (!spikes.TryGetComponent<MeshFilter>(out var mesh) || !mesh.sharedMesh) continue;
            if (!spikes.TryGetComponent<SpikeRowDamage>(out var damage))
            {
                var box = spikes.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = mesh.sharedMesh.bounds.center;
                box.size = mesh.sharedMesh.bounds.size;
                damage = spikes.gameObject.AddComponent<SpikeRowDamage>();
            }
            // Adjacent tiles have the same track Z in the obstacle prefab.
            var key = (tile.parent, Mathf.RoundToInt(tile.localPosition.z * 10f));
            if (!rows.TryGetValue(key, out var first)) rows.Add(key, first = damage);
            damage.row = first;
        }
    }

    private void OnTriggerEnter(Collider other) => Hit(other);
    private void OnTriggerStay(Collider other) => Hit(other);

    private void Hit(Collider other)
    {
        // The spike clip moves from -0.533 (hidden) to +0.095 (raised).
        if (!row || row.spent || transform.localPosition.y < -0.22f) return;
        var crowd = other.GetComponentInParent<CrowdManager>();
        if (!crowd || other.transform == crowd.transform) return;
        var runner = other.transform;
        while (runner.parent != crowd.transform) runner = runner.parent;
        if (!crowd.IsActiveRunner(runner.gameObject)) return;
        row.spent = true;
        Vector3 impact = runner.position;
        var fx = EnemyBunchCollision.CreateBurstSystem(24);
        for (int i = 0; i < 2 && runner; i++)
        {
            Vector3 feet = runner.position;
            Vector3 side = crowd.transform.right * (i == 0 ? 1f : -1f);
            Vector3 origin = feet + crowd.transform.forward + side * 0.75f;
            if (!crowd.KickRunner(runner.gameObject, origin)) break;
            if (i == 0) GameplayAudio.Play(GameplayAudio.Cue.Spike);
            for (int j = 0; j < 12; j++)
            {
                fx.Emit(new ParticleSystem.EmitParams
                {
                    position = feet + Vector3.up * 0.25f,
                    velocity = Random.insideUnitSphere * 2.4f + Vector3.up * 3.2f,
                    startColor = Color.Lerp(new Color(1f, 0.28f, 0.02f), Color.yellow, Random.value),
                    startSize = Random.Range(0.07f, 0.16f),
                    startLifetime = Random.Range(0.2f, 0.45f)
                }, 1);
            }
            if (i == 0) runner = crowd.ClosestActiveRunner(impact)?.transform;
        }
    }
}
